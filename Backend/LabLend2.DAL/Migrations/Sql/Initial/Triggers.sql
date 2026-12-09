CREATE TRIGGER dbo.TR_Loans_Immutable ON dbo.Loans AFTER UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51001, 'Loan history cannot be changed or deleted.', 1;
END;
GO
CREATE TRIGGER dbo.TR_Devices_Rules ON dbo.Devices AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE PurchaseDate > CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'))
        THROW 51002, 'Purchase date cannot be in the future.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.Id = i.Id
        WHERE i.InventoryNumber <> d.InventoryNumber AND (
            EXISTS (SELECT 1 FROM dbo.LoanItems li WHERE li.DeviceId = i.Id) OR
            EXISTS (SELECT 1 FROM dbo.Reservations r WHERE r.DeviceId = i.Id)))
        THROW 51003, 'Inventory number has history.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.Id = i.Id
        WHERE (i.CategoryId <> d.CategoryId OR i.IsDefective <> d.IsDefective)
        AND EXISTS (SELECT 1 FROM dbo.LoanItems li WHERE li.DeviceId = i.Id AND li.ReturnedAt IS NULL))
        THROW 51004, 'Cannot change category or defect status while loaned.', 1;
    -- Reclassifying a returned device changes its historical category totals.
    -- Renames and defect changes do not affect the stored dimension IDs/counts.
    DECLARE @Times dbo.LoanCubeTimes;
    INSERT @Times
    SELECT DISTINCT l.LoanedAt
    FROM inserted i JOIN deleted old ON old.Id = i.Id
    JOIN dbo.LoanItems li ON li.DeviceId = i.Id
    JOIN dbo.Loans l ON l.Id = li.LoanId
    WHERE i.CategoryId <> old.CategoryId;
    EXEC dbo.RefreshLoanCube @Times;
END;
GO
CREATE TRIGGER dbo.TR_LoanItems_Rules ON dbo.LoanItems AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @today date = CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time');
    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.LoanId=d.LoanId AND i.DeviceId=d.DeviceId
        WHERE i.LoanId IS NULL OR d.ReturnedAt IS NOT NULL OR i.ReturnedAt IS NULL OR i.DueDate <> d.DueDate)
        THROW 51005, 'Loan items may only be returned once; history is immutable.', 1;
    IF EXISTS (SELECT 1 FROM inserted i LEFT JOIN deleted old ON old.LoanId=i.LoanId AND old.DeviceId=i.DeviceId
        WHERE old.LoanId IS NULL AND i.ReturnedAt IS NOT NULL)
        THROW 51006, 'New loan items must be open.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Loans l ON l.Id=i.LoanId
        WHERE i.ReturnedAt < l.LoanedAt OR i.ReturnedAt > SYSUTCDATETIME())
        THROW 51007, 'Invalid return timestamp.', 1;
    -- Lock the affected students while checking A8. Concurrent writers can deadlock;
    -- SQL Server rolls one transaction back rather than accepting inconsistent data.
    DECLARE @lockCount bigint;
    SELECT @lockCount=COUNT_BIG(*) FROM dbo.Students s WITH (UPDLOCK,HOLDLOCK)
    WHERE EXISTS (SELECT 1 FROM inserted i JOIN dbo.Loans l ON l.Id=i.LoanId WHERE l.StudentId=s.Id);
    SELECT @lockCount=COUNT_BIG(*) FROM dbo.Devices d WITH (UPDLOCK,HOLDLOCK)
    WHERE EXISTS (SELECT 1 FROM inserted i WHERE i.DeviceId=d.Id);
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Loans l ON l.Id=i.LoanId
        JOIN dbo.Devices d WITH (UPDLOCK,HOLDLOCK) ON d.Id=i.DeviceId JOIN dbo.Categories c ON c.Id=d.CategoryId
        LEFT JOIN deleted old ON old.LoanId=i.LoanId AND old.DeviceId=i.DeviceId
        WHERE old.LoanId IS NULL AND (d.IsDefective=1 OR
            i.DueDate < CONVERT(date,l.LoanedAt AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time') OR
            i.DueDate < @today OR
            DATEDIFF(day,CONVERT(date,l.LoanedAt AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time'),i.DueDate)>c.MaxLoanDays))
        THROW 51008, 'Defective device or invalid due date.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Loans l ON l.Id=i.LoanId
        LEFT JOIN deleted old ON old.LoanId=i.LoanId AND old.DeviceId=i.DeviceId
        JOIN dbo.Loans prior ON prior.StudentId=l.StudentId JOIN dbo.LoanItems overdue ON overdue.LoanId=prior.Id
        WHERE old.LoanId IS NULL AND overdue.ReturnedAt IS NULL AND overdue.DueDate < @today)
        THROW 51009, 'Student has overdue devices.', 1;
    -- A9: a planned loan may not reach an existing reservation.
    IF EXISTS (SELECT 1 FROM inserted i
        JOIN dbo.Loans l ON l.Id=i.LoanId
        LEFT JOIN deleted old ON old.LoanId=i.LoanId AND old.DeviceId=i.DeviceId
        JOIN dbo.Reservations r WITH (UPDLOCK,HOLDLOCK) ON r.DeviceId=i.DeviceId
        WHERE old.LoanId IS NULL AND r.StartDate <= i.DueDate AND r.EndDate >= @today)
        THROW 51010, 'Loan overlaps reservation.', 1;
    -- A5/A6: the historical return and the current defect flag change atomically.
    UPDATE d SET IsDefective=1 FROM dbo.Devices d JOIN inserted i ON i.DeviceId=d.Id
    JOIN deleted old ON old.LoanId=i.LoanId AND old.DeviceId=i.DeviceId
    WHERE old.ReturnedAt IS NULL AND i.ReturnedAt IS NOT NULL AND i.ReturnCondition=N'Defective';
    -- Existing positions cannot be deleted or reassigned; a return does not change A10.
    -- Rebuild slices for newly inserted positions, including multi-row statements.
    DECLARE @Times dbo.LoanCubeTimes;
    INSERT @Times
    SELECT DISTINCT l.LoanedAt
    FROM inserted i JOIN dbo.Loans l ON l.Id = i.LoanId
    LEFT JOIN deleted old ON old.LoanId = i.LoanId AND old.DeviceId = i.DeviceId
    WHERE old.LoanId IS NULL;
    EXEC dbo.RefreshLoanCube @Times;
END;
GO
CREATE TRIGGER dbo.TR_Reservations_Rules ON dbo.Reservations AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @today date = CONVERT(date, SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'W. Europe Standard Time');
    DECLARE @lockCount bigint;
    -- Serialize competing reservations and loans on their physical device rows.
    SELECT @lockCount=COUNT_BIG(*) FROM dbo.Devices d WITH (UPDLOCK,HOLDLOCK)
    WHERE EXISTS (SELECT 1 FROM inserted i WHERE i.DeviceId=d.Id);
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Devices d ON d.Id=i.DeviceId
        WHERE i.StartDate <= @today OR d.IsDefective=1)
        THROW 51011, 'Reservation must be future and device must not be defective.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Reservations r WITH (UPDLOCK,HOLDLOCK)
        ON r.DeviceId=i.DeviceId AND r.Id<>i.Id AND r.StartDate<=i.EndDate AND r.EndDate>=i.StartDate)
        THROW 51012, 'Reservations overlap.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.LoanItems li WITH (UPDLOCK,HOLDLOCK)
        ON li.DeviceId=i.DeviceId AND li.ReturnedAt IS NULL AND li.DueDate>=i.StartDate)
        THROW 51013, 'Open loan overlaps reservation.', 1;
END;
GO
