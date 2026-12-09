-- Derived data, managed exclusively by the database. NULL dimensions represent totals.
CREATE TABLE dbo.LoanCube (
    LoanedAtUtc datetime2 NOT NULL,
    GroupingId int NOT NULL,
    CategoryId int NULL,
    DeviceId int NULL,
    LoanCount bigint NOT NULL,
    CONSTRAINT CK_LoanCube_Count CHECK (LoanCount > 0),
    CONSTRAINT CK_LoanCube_Dimensions CHECK (
        (GroupingId = 0 AND CategoryId IS NOT NULL AND DeviceId IS NOT NULL) OR
        (GroupingId = 1 AND CategoryId IS NOT NULL AND DeviceId IS NULL) OR
        (GroupingId = 2 AND CategoryId IS NULL AND DeviceId IS NOT NULL) OR
        (GroupingId = 3 AND CategoryId IS NULL AND DeviceId IS NULL))
);
CREATE UNIQUE CLUSTERED INDEX IX_LoanCube_Slice
ON dbo.LoanCube (LoanedAtUtc, GroupingId, CategoryId, DeviceId);
GO
CREATE TYPE dbo.LoanCubeTimes AS TABLE (LoanedAtUtc datetime2 NOT NULL PRIMARY KEY);
GO
-- Rebuild only affected timestamp slices, not the entire cube. The source facts and
-- their aggregates commit/roll back together. No SQL or EF job is required at read time.
CREATE PROCEDURE dbo.RefreshLoanCube @Times dbo.LoanCubeTimes READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM @Times) RETURN;
    IF @@TRANCOUNT = 0 THROW 51014, 'Cube refresh requires a transaction.', 1;

    -- Keep competing refreshes serialized until the enclosing transaction commits.
    DECLARE @result int;
    EXEC @result = sys.sp_getapplock @Resource = N'LabLend2.LoanCube',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @result < 0 THROW 51014, 'Cube refresh lock unavailable; retry the transaction.', 1;

    DELETE cube FROM dbo.LoanCube cube
    JOIN @Times t ON t.LoanedAtUtc = cube.LoanedAtUtc;

    INSERT dbo.LoanCube (LoanedAtUtc, GroupingId, CategoryId, DeviceId, LoanCount)
    SELECT l.LoanedAt, GROUPING_ID(d.CategoryId, li.DeviceId),
           d.CategoryId, li.DeviceId, COUNT_BIG(*)
    FROM @Times t
    JOIN dbo.Loans l WITH (UPDLOCK, HOLDLOCK) ON l.LoanedAt = t.LoanedAtUtc
    JOIN dbo.LoanItems li WITH (UPDLOCK, HOLDLOCK) ON li.LoanId = l.Id
    JOIN dbo.Devices d WITH (UPDLOCK, HOLDLOCK) ON d.Id = li.DeviceId
    GROUP BY l.LoanedAt, CUBE (d.CategoryId, li.DeviceId);
END;
GO
-- The EF initial migration has already inserted its historical seed rows.
-- Backfill inside the migration transaction before installing maintenance triggers.
DECLARE @Times dbo.LoanCubeTimes;
INSERT @Times SELECT DISTINCT LoanedAt FROM dbo.Loans;
EXEC dbo.RefreshLoanCube @Times;
GO
