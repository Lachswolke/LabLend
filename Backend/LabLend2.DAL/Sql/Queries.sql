-- A1/A6: Geräte und Verfügbarkeit, mit optionalen Filtern.
DECLARE @CategoryId int = NULL, @Available bit = NULL;
SELECT * FROM dbo.vw_DeviceAvailability
WHERE (@CategoryId IS NULL OR CategoryId=@CategoryId)
  AND (@Available IS NULL OR IsAvailable=@Available)
ORDER BY Id;
-- A2/A6/A9: alle für die Ausleihprüfung benötigten Gerätedaten in einer Abfrage.
SELECT Id, IsAvailable, MaxLoanDays, OpenLoanDueDate, NextReservationStartDate
FROM dbo.vw_DeviceAvailability WHERE Id IN (1, 2, 3);
-- A2: Kategorien und maximale Ausleihdauer.
SELECT Id, Name, MaxLoanDays FROM dbo.Categories ORDER BY Id;
-- A5: Einzelpositionen eines Ausleihvorgangs.
SELECT li.LoanId, li.DeviceId, d.Name, li.DueDate, li.ReturnedAt, li.ReturnCondition, li.Remark
FROM dbo.LoanItems li JOIN dbo.Devices d ON d.Id=li.DeviceId WHERE li.LoanId=1;
-- A7: Überfällige Geräte mit Kontaktdaten.
SELECT * FROM dbo.vw_OverdueDevice ORDER BY DueDate, LoanId, DeviceId;
-- A8: Gesperrte Schüler.
SELECT * FROM dbo.vw_BlockedStudent;
-- Existenz und Sperre in einer Abfrage.
SELECT StudentId, IsBlocked FROM dbo.vw_StudentLoanStatus WHERE StudentId=1;
-- Offene Ausleihen und nächste Reservierungen (wiederverwendbare SQL-Sichten).
SELECT * FROM dbo.vw_OpenLoan;
SELECT * FROM dbo.vw_NextDeviceReservation;
-- A9: Reservierungsüberschneidung, Grenzen inklusive.
DECLARE @DeviceId int = 2, @Start date = '2027-01-15', @End date = '2027-01-17';
SELECT Id, TeacherId, DeviceId, StartDate, EndDate, Purpose FROM dbo.Reservations
WHERE DeviceId=@DeviceId AND StartDate<=@End AND EndDate>=@Start;
-- A10: alle vier Cube-Ebenen; lokale Kalendertage in UTC-Grenzen umrechnen.
DECLARE @FromUtc datetime2 = CONVERT(datetime2, CONVERT(datetime2, '2026-09-01') AT TIME ZONE 'W. Europe Standard Time' AT TIME ZONE 'UTC');
DECLARE @ToUtc datetime2 = CONVERT(datetime2, CONVERT(datetime2, '2027-07-01') AT TIME ZONE 'W. Europe Standard Time' AT TIME ZONE 'UTC');
SELECT GroupingId, CategoryId, CategoryName, DeviceId, DeviceName, SUM(LoanCount) AS LoanCount
FROM dbo.vw_LoanCube
WHERE LoanedAtUtc >= @FromUtc AND LoanedAtUtc < @ToUtc
GROUP BY GroupingId, CategoryId, CategoryName, DeviceId, DeviceName
ORDER BY GroupingId, LoanCount DESC, CategoryId, DeviceId;
