-- Shared read models. The unique filtered index guarantees one open loan per device.
CREATE VIEW dbo.vw_OpenLoan AS
SELECT li.LoanId, li.DeviceId, l.StudentId, li.DueDate
FROM dbo.LoanItems li
JOIN dbo.Loans l ON l.Id = li.LoanId
WHERE li.ReturnedAt IS NULL;
GO
-- Keep active reservations as well as future ones; dates are inclusive.
CREATE VIEW dbo.vw_NextDeviceReservation AS
SELECT r.DeviceId, MIN(r.StartDate) AS NextReservationStartDate
FROM dbo.Reservations r
WHERE r.EndDate >= CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time')
GROUP BY r.DeviceId;
GO
CREATE VIEW dbo.vw_DeviceAvailability AS
SELECT d.Id, d.InventoryNumber, d.Name, d.PurchaseDate, d.CategoryId,
       c.Name AS CategoryName, c.MaxLoanDays, d.IsDefective,
       ol.DueDate AS OpenLoanDueDate, nr.NextReservationStartDate,
       CAST(CASE WHEN d.IsDefective = 0 AND ol.DeviceId IS NULL
           AND (nr.NextReservationStartDate IS NULL OR nr.NextReservationStartDate >
               CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'))
           THEN 1 ELSE 0 END AS bit) AS IsAvailable
FROM dbo.Devices d
JOIN dbo.Categories c ON c.Id = d.CategoryId
LEFT JOIN dbo.vw_OpenLoan ol ON ol.DeviceId = d.Id
LEFT JOIN dbo.vw_NextDeviceReservation nr ON nr.DeviceId = d.Id;
GO
CREATE VIEW dbo.vw_OverdueDevice AS
SELECT ol.LoanId, ol.DeviceId, d.InventoryNumber, d.Name AS DeviceName,
       s.Id AS StudentId, p.FirstName, p.LastName, s.SchoolClass, s.Email, ol.DueDate
FROM dbo.vw_OpenLoan ol
JOIN dbo.Devices d ON d.Id = ol.DeviceId
JOIN dbo.Students s ON s.Id = ol.StudentId
JOIN dbo.Persons p ON p.Id = s.PersonId
WHERE ol.DueDate < CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time');
GO
CREATE VIEW dbo.vw_BlockedStudent AS
SELECT DISTINCT StudentId FROM dbo.vw_OverdueDevice;
GO
CREATE VIEW dbo.vw_StudentLoanStatus AS
SELECT s.Id AS StudentId,
       CAST(CASE WHEN b.StudentId IS NULL THEN 0 ELSE 1 END AS bit) AS IsBlocked
FROM dbo.Students s
LEFT JOIN dbo.vw_BlockedStudent b ON b.StudentId = s.Id;
GO

-- A10: read precomputed cube rows; names are resolved at read time.
CREATE VIEW dbo.vw_LoanCube AS
SELECT x.LoanedAtUtc, x.GroupingId, x.CategoryId, c.Name AS CategoryName,
       x.DeviceId, d.Name AS DeviceName, x.LoanCount
FROM dbo.LoanCube x
LEFT JOIN dbo.Categories c ON c.Id = x.CategoryId
LEFT JOIN dbo.Devices d ON d.Id = x.DeviceId;
GO
