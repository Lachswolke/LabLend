-- Run against an untouched demo database AFTER migration. Test writes are rolled back.
-- The assertions use the fixed November 2026 seed; run after 2026-11-08 (Vienna).
IF NOT EXISTS (SELECT 1 FROM dbo.vw_OverdueDevice WHERE LoanId=1 AND DeviceId=1)
    THROW 52000, 'Seed overdue item missing.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.vw_BlockedStudent WHERE StudentId=1)
    THROW 52000, 'Seed student should be blocked.', 1;
IF EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id IN (1,3) AND IsAvailable=1)
    THROW 52000, 'Seed device availability is invalid.', 1;
-- Read-model consistency: one row per device, open loan due dates and category limits.
IF (SELECT COUNT(*) FROM dbo.vw_DeviceAvailability) <> (SELECT COUNT(*) FROM dbo.Devices)
   OR EXISTS (SELECT Id FROM dbo.vw_DeviceAvailability GROUP BY Id HAVING COUNT(*) <> 1)
    THROW 52000, 'Availability view must have one row per device.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id=1 AND OpenLoanDueDate='2026-11-08' AND MaxLoanDays=7 AND IsAvailable=0)
    THROW 52000, 'Open loan or category limit missing.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id=2 AND OpenLoanDueDate IS NULL AND NextReservationStartDate IS NULL AND MaxLoanDays=14 AND IsAvailable=1)
    THROW 52000, 'Free device read model invalid.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.vw_StudentLoanStatus WHERE StudentId=1 AND IsBlocked=1)
   OR NOT EXISTS (SELECT 1 FROM dbo.vw_StudentLoanStatus WHERE StudentId=2 AND IsBlocked=0)
   OR (SELECT COUNT(*) FROM dbo.vw_StudentLoanStatus) <> (SELECT COUNT(*) FROM dbo.Students)
    THROW 52000, 'Student status view inconsistent.', 1;
PRINT 'Read models: availability, due date, category limit and student status OK.';
GO
-- Direct SQL test: A8, expected trigger error 51009 (no API involved).
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT dbo.Loans(StudentId,StaffId,LoanedAt) VALUES (1,1,SYSUTCDATETIME());
    DECLARE @loanId int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.LoanItems(LoanId,DeviceId,DueDate) VALUES (@loanId,2,CONVERT(date,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'));
    ROLLBACK;
    THROW 52000, 'Expected A8 rejection.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51009 THROW;
    PRINT 'A8: blocked student rejected.';
END CATCH;
GO
-- Direct SQL test: A6, expected trigger error 51008.
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT dbo.Loans(StudentId,StaffId,LoanedAt) VALUES (2,1,SYSUTCDATETIME());
    DECLARE @loanId int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.LoanItems(LoanId,DeviceId,DueDate) VALUES (@loanId,3,CONVERT(date,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'));
    ROLLBACK;
    THROW 52000, 'Expected defective device rejection.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51008 THROW;
    PRINT 'A6: defective device rejected.';
END CATCH;
GO
-- Direct SQL test: A2, duration above category maximum.
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT dbo.Loans(StudentId,StaffId,LoanedAt) VALUES (2,1,SYSUTCDATETIME());
    DECLARE @loanId int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.LoanItems(LoanId,DeviceId,DueDate) VALUES (@loanId,2,DATEADD(day,15,CONVERT(date,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time')));
    ROLLBACK;
    THROW 52000, 'Expected maximum duration rejection.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51008 THROW;
    PRINT 'A2: excessive duration rejected.';
END CATCH;
GO
-- Direct SQL test: A5, A6, A7 and A8 with trigger-driven defect update.
BEGIN TRY
    BEGIN TRANSACTION;
    UPDATE dbo.LoanItems SET ReturnedAt=SYSUTCDATETIME(), ReturnCondition=N'Defective' WHERE LoanId=1 AND DeviceId=1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Devices WHERE Id=1 AND IsDefective=1)
        THROW 52000, 'Defect trigger failed.', 1;
    IF EXISTS (SELECT 1 FROM dbo.vw_BlockedStudent WHERE StudentId=1)
        OR NOT EXISTS (SELECT 1 FROM dbo.vw_StudentLoanStatus WHERE StudentId=1 AND IsBlocked=0)
        OR EXISTS (SELECT 1 FROM dbo.vw_OpenLoan WHERE DeviceId=1)
        THROW 52000, 'Return should lift student block and remove open loan.', 1;
    IF EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id=1 AND IsAvailable=1)
        THROW 52000, 'Returned defective device must not be available.', 1;
    UPDATE dbo.Devices SET IsDefective=0 WHERE Id=1;
    IF NOT EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id=1 AND IsAvailable=1)
        THROW 52000, 'Repaired device should be available.', 1;
    ROLLBACK;
    PRINT 'A5/A6/A7/A8: return, defect flag, block and repair OK.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
-- IDENTITY values are not rolled back; use IDs returned by API after these tests.
-- A9: even without the API, overlapping reservations are rejected.
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @start date = DATEADD(day,2,CONVERT(date,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'));
    INSERT dbo.Reservations(TeacherId,DeviceId,StartDate,EndDate) VALUES (1,2,@start,DATEADD(day,2,@start));
    INSERT dbo.Reservations(TeacherId,DeviceId,StartDate,EndDate) VALUES (1,2,DATEADD(day,2,@start),DATEADD(day,3,@start));
    ROLLBACK;
    THROW 52000, 'Expected overlapping reservation rejection.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51012 THROW;
    PRINT 'A9: overlapping reservation rejected.';
END CATCH;
GO
-- A9: the nearest non-expired reservation is computed once per device.
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @next date = DATEADD(day,2,CONVERT(date,SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'));
    INSERT dbo.Reservations(TeacherId,DeviceId,StartDate,EndDate)
    VALUES (1,2,DATEADD(day,5,@next),DATEADD(day,6,@next)), (1,2,@next,DATEADD(day,1,@next));
    IF NOT EXISTS (SELECT 1 FROM dbo.vw_NextDeviceReservation WHERE DeviceId=2 AND NextReservationStartDate=@next)
       OR NOT EXISTS (SELECT 1 FROM dbo.vw_DeviceAvailability WHERE Id=2 AND NextReservationStartDate=@next AND IsAvailable=1)
       OR (SELECT COUNT(*) FROM dbo.vw_DeviceAvailability WHERE Id=2) <> 1
        THROW 52000, 'Nearest reservation or availability is incorrect.', 1;
    ROLLBACK;
    PRINT 'A9: nearest reservation read model OK.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
-- A10: run on the original seed (the earlier smoke tests rolled back).
DECLARE @from datetime2 = '2026-11-01T00:00:00', @to datetime2 = '2026-11-02T00:00:00';
DECLARE @cube TABLE (GroupingId int, CategoryId int NULL, DeviceId int NULL, LoanCount bigint);
INSERT INTO @cube
SELECT GroupingId, CategoryId, DeviceId, SUM(LoanCount)
FROM dbo.vw_LoanCube
WHERE LoanedAtUtc >= @from AND LoanedAtUtc < @to
GROUP BY GroupingId, CategoryId, DeviceId;
IF (SELECT COUNT(*) FROM @cube) <> 6
    THROW 52000, 'Cube must have two details, two devices, one category and one total.', 1;
IF (SELECT COUNT(*) FROM @cube WHERE GroupingId=0 AND CategoryId=1 AND DeviceId IN (1,3) AND LoanCount=1) <> 2
    THROW 52000, 'Cube detail counts are invalid.', 1;
IF NOT EXISTS (SELECT 1 FROM @cube WHERE GroupingId=3 AND LoanCount=2 AND CategoryId IS NULL AND DeviceId IS NULL)
    THROW 52000, 'Cube grand total is invalid.', 1;
IF NOT EXISTS (SELECT 1 FROM @cube WHERE GroupingId=1 AND CategoryId=1 AND LoanCount=2 AND DeviceId IS NULL)
    THROW 52000, 'Cube category total is invalid.', 1;
IF (SELECT COUNT(*) FROM @cube WHERE GroupingId=2 AND DeviceId IN (1,3) AND LoanCount=1 AND CategoryId IS NULL) <> 2
    THROW 52000, 'Cube device totals are invalid.', 1;
IF COALESCE((SELECT SUM(LoanCount) FROM dbo.vw_LoanCube
    WHERE GroupingId=3 AND LoanedAtUtc >= '2026-11-01T10:00:00' AND LoanedAtUtc < '2026-11-01T11:00:00'), 0) <> 1
    THROW 52000, 'Cube exclusive end bound failed.', 1;
IF EXISTS (SELECT 1 FROM dbo.vw_LoanCube WHERE LoanedAtUtc >= '2025-01-01' AND LoanedAtUtc < '2025-01-02')
    THROW 52000, 'Empty cube interval must have no rows; API maps it to zero.', 1;
PRINT 'A10: cube levels, UTC bounds and empty interval OK.';
GO
-- A10: independent reference, compared in both directions against the stored cube.
-- Test on the untouched demo database. This batch rolls back all modifications.
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @now datetime2=SYSUTCDATETIME();
    DECLARE @today date=CONVERT(date,@now AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time');
    INSERT dbo.Loans(StudentId,StaffId,LoanedAt) VALUES (2,1,@now);
    DECLARE @loanId int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.LoanItems(LoanId,DeviceId,DueDate) VALUES (@loanId,2,@today),(@loanId,4,@today);
    -- A second loan at the same timestamp must update, not duplicate, the total.
    INSERT dbo.Loans(StudentId,StaffId,LoanedAt) VALUES (2,1,@now);
    DECLARE @secondId int=CONVERT(int,SCOPE_IDENTITY());
    INSERT dbo.LoanItems(LoanId,DeviceId,DueDate) VALUES (@secondId,5,@today);
    IF NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc=@now AND GroupingId=3 AND LoanCount=3)
        THROW 52000, 'Materialized cube insert or shared timestamp failed.', 1;
    UPDATE dbo.LoanItems SET ReturnedAt=SYSUTCDATETIME(),ReturnCondition=N'Good'
    WHERE LoanId=@loanId AND DeviceId=2;
    IF NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc=@now AND GroupingId=3 AND LoanCount=3)
        THROW 52000, 'Return must not reduce historical count.', 1;
    UPDATE dbo.Devices SET CategoryId=1 WHERE Id=2;
    IF NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc=@now AND GroupingId=1 AND CategoryId=1 AND LoanCount=2)
       OR NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc=@now AND GroupingId=1 AND CategoryId=2 AND LoanCount=1)
        THROW 52000, 'Reclassification did not move category totals.', 1;
    UPDATE dbo.Devices SET CategoryId=2 WHERE Id=3;
    IF NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc='2026-11-01T11:00:00' AND GroupingId=0 AND CategoryId=2 AND DeviceId=3)
       OR EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc='2026-11-01T11:00:00' AND GroupingId=0 AND CategoryId=1 AND DeviceId=3)
        THROW 52000, 'Historical category slice was not refreshed.', 1;
    SELECT l.LoanedAt AS LoanedAtUtc,GROUPING_ID(d.CategoryId,li.DeviceId) AS GroupingId,
           d.CategoryId,li.DeviceId,COUNT_BIG(*) AS LoanCount
    INTO #ExpectedCube
    FROM dbo.LoanItems li JOIN dbo.Loans l ON l.Id=li.LoanId JOIN dbo.Devices d ON d.Id=li.DeviceId
    GROUP BY l.LoanedAt,CUBE(d.CategoryId,li.DeviceId);
    IF EXISTS (SELECT * FROM #ExpectedCube EXCEPT SELECT LoanedAtUtc,GroupingId,CategoryId,DeviceId,LoanCount FROM dbo.LoanCube)
       OR EXISTS (SELECT LoanedAtUtc,GroupingId,CategoryId,DeviceId,LoanCount FROM dbo.LoanCube EXCEPT SELECT * FROM #ExpectedCube)
        THROW 52000, 'Materialized and reference cube differ.', 1;
    ROLLBACK;
    IF EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc=@now)
        THROW 52000, 'Cube refresh was not rolled back.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.LoanCube WHERE LoanedAtUtc='2026-11-01T11:00:00' AND GroupingId=0 AND CategoryId=1 AND DeviceId=3)
        THROW 52000, 'Original historical category was not restored.', 1;
    PRINT 'A10: stored cube, multi-row insert, shared timestamp, return, reclassification and rollback OK.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
