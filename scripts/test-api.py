#!/usr/bin/env python3
"""Run against a fresh, disposable seeded LabLend database. Changes persist."""
import argparse
import json
from datetime import datetime, date, timedelta
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from zoneinfo import ZoneInfo
from uuid import uuid4

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--host', default='http://localhost:5080')
parser.add_argument('--demo-db', action='store_true', required=True,
                    help='Confirm this is a fresh disposable database: the test changes seed data.')
args = parser.parse_args()
count = 0

def call(method, path, status, payload=None):
    global count
    request = Request(args.host.rstrip('/') + path, method=method,
                      data=json.dumps(payload).encode() if payload is not None else None,
                      headers={'Content-Type': 'application/json', 'Accept': 'application/json, application/problem+json, text/html'})
    try:
        response = urlopen(request, timeout=30)
    except HTTPError as exc:
        response = exc
    with response:
        raw = response.read()
        assert response.status == status, (method, path, status, response.status, raw.decode(errors='replace'))
        content_type = response.headers.get('Content-Type', '')
        result = json.loads(raw) if raw and 'json' in content_type else None
        if status >= 400:
            assert 'application/problem+json' in content_type and result['status'] == status, (path, content_type, result)
        if status == 201:
            assert response.headers.get('Location'), (path, 'Missing Location')
        if status == 204:
            assert not raw, (path, 'Unexpected response body')
    count += 1
    print(f'{status} {method} {path}')
    return result

today = datetime.now(ZoneInfo('Europe/Vienna')).date()
assert today > date(2026, 11, 8), 'The fixed overdue seed is not yet overdue.'
# Check the complete generated OpenAPI contract and both documentation UIs.
spec = call('GET', '/openapi/v1.json', 200)
assert sum(len(set(ops) & {'get', 'post', 'put', 'delete', 'patch'}) for ops in spec['paths'].values()) == 17
call('GET', '/swagger/index.html', 200)
call('GET', '/scalar/v1', 200)
# Check seed before mutating data.
assert any(x['studentId'] == 1 and x['deviceId'] == 1 for x in call('GET', '/api/loans/overdue', 200))
assert call('GET', '/api/devices/3', 200)['isDefective']
assert {2,4,5}.issubset({x['id'] for x in call('GET', '/api/devices?available=true', 200)})
assert all(x['categoryId']==2 and x['isAvailable'] for x in call('GET', '/api/devices?categoryId=2&available=true', 200))
call('GET', '/api/devices?available=invalid', 400)
call('GET', '/api/devices/2147483647', 404)
call('GET', '/api/categories', 200)
assert call('GET', '/api/categories/1', 200)['maxLoanDays'] == 7
suffix = uuid4().hex[:8]
category = call('POST', '/api/categories', 201, {'name':'Test '+suffix,'maxLoanDays':5})
call('POST', '/api/categories', 409, {'name':category['name'],'maxLoanDays':5})
call('POST', '/api/categories', 400, {'name':'Invalid','maxLoanDays':0})
body = {'inventoryNumber':'T-'+suffix,'name':'Testgerät','purchaseDate':'2025-01-01','categoryId':category['id']}
device = call('POST','/api/devices',201,body)
id_ = device['id']
call('POST','/api/devices',409,body)
call('POST','/api/devices',400,{**body,'inventoryNumber':''})
call('POST','/api/devices',404,{**body,'categoryId':2147483647})
call('PUT',f'/api/devices/{id_}',204,{**body,'name':'Geändert'})
assert call('GET',f'/api/devices/{id_}',200)['name']=='Geändert'
call('DELETE',f'/api/devices/{id_}',204)
call('GET',f'/api/devices/{id_}',404)
call('DELETE','/api/devices/1',409)

def loan(student, devices, status, staff=1):
    return call('POST','/api/loans',status,{'studentId':student,'staffId':staff,'devices':devices})
loan(1,[{'deviceId':2}],409)  # A8
loan(2,[],400)
loan(2,[{'deviceId':2},{'deviceId':2}],400)
loan(2147483647,[{'deviceId':2}],404)
loan(2,[{'deviceId':2}],404,2147483647)
loan(2,[{'deviceId':2},{'deviceId':3}],409)  # A6 atomic rejection
assert call('GET','/api/devices/2',200)['isAvailable']
loan(2,[{'deviceId':2,'dueDate':str(today+timedelta(days=15))}],409)
loan(2,[{'deviceId':2,'dueDate':str(today-timedelta(days=1))}],400)
issued = loan(2,[{'deviceId':2},{'deviceId':4}],201)
loan_id=issued['id']
assert issued['studentId']==2 and issued['staffId']==1
assert call('GET',f'/api/loans/{loan_id}',200)==issued
assert {d['deviceId']:d['dueDate'] for d in issued['devices']}=={2:str(today+timedelta(days=14)),4:str(today+timedelta(days=7))}
loan(2,[{'deviceId':2}],409)
path=f'/api/loans/{loan_id}/items/2/return'
call('POST',path,400,{'returnCondition':'Unknown'})
call('POST',path,204,{'returnCondition':'Defective','remark':'Test'})
items=call('GET',f'/api/loans/{loan_id}',200)['devices']
assert next(x for x in items if x['deviceId']==2)['returnCondition']=='Defective'
assert next(x for x in items if x['deviceId']==4)['returnedAt'] is None
call('POST',path,409,{'returnCondition':'Good'})
assert call('GET','/api/devices/2',200)['isDefective']
call('POST','/api/devices/2/repair',204)
assert call('GET','/api/devices/2',200)['isAvailable']
call('POST','/api/devices/2/repair',409)
call('POST','/api/devices/3/repair',204)
call('POST',f'/api/loans/{loan_id}/items/4/return',204,{'returnCondition':'Damaged'})
assert call('GET','/api/devices/4',200)['isAvailable']
call('POST','/api/loans/1/items/1/return',204,{'returnCondition':'Good'})
assert all(x['studentId']!=1 for x in call('GET','/api/loans/overdue',200))
loan(1,[{'deviceId':5}],201)
# A9: reservation collision, inclusive endpoints, and loan conflict.
start=str(today+timedelta(days=2)); end=str(today+timedelta(days=3))
reservation={'teacherId':1,'deviceId':2,'startDate':start,'endDate':end,'purpose':'Test'}
res=call('POST','/api/reservations',201,reservation)
assert call('GET',f'/api/reservations/{res["id"]}',200)['deviceId']==2
assert any(x['id']==res['id'] for x in call('GET','/api/reservations?deviceId=2',200))
call('POST','/api/reservations',409,{**reservation,'startDate':end,'endDate':end})
call('POST','/api/reservations',201,{**reservation,'deviceId':3})
call('POST','/api/reservations',201,{**reservation,'startDate':str(today+timedelta(days=4)),'endDate':str(today+timedelta(days=4))})
call('POST','/api/reservations',400,{**reservation,'startDate':str(today)})
call('POST','/api/reservations',404,{**reservation,'teacherId':2147483647})
call('POST','/api/reservations',409,{**reservation,'deviceId':5})
assert call('GET','/api/devices/2',200)['isAvailable']  # future reservations do not block today
loan(2,[{'deviceId':4,'dueDate':str(today+timedelta(days=1))},{'deviceId':2,'dueDate':start}],409)
assert call('GET','/api/devices/4',200)['isAvailable']  # whole loan rejected
loan(2,[{'deviceId':2,'dueDate':start}],409)
loan(2,[{'deviceId':2,'dueDate':str(today+timedelta(days=1))}],201)
# A10: exactly one count per loan item, including returned devices.
stat=call('GET',f'/api/statistics/loans?from={today}&to={today}',200)
assert {x['id']:x['loanCount'] for x in stat['devices']}=={2:2,4:1,5:1}
assert {x['id']:x['loanCount'] for x in stat['categories']}=={1:1,2:3}
assert stat['totalLoanCount'] == 4
assert [x['id'] for x in stat['devices']] == [2, 4, 5]
assert [x['id'] for x in stat['categories']] == [2, 1]
empty = call('GET','/api/statistics/loans?from=2025-01-01&to=2025-01-02',200)
assert empty['devices'] == [] and empty['categories'] == [] and empty['totalLoanCount'] == 0
call('GET','/api/statistics/loans?from=2026-12-01',400)
call('GET','/api/statistics/loans?from=2026-12-02&to=2026-12-01',400)
print(f'All {count} HTTP checks passed.')
