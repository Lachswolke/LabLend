using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LabLend2.DAL.Data;

// Only the Initial migration calls this class. Never edit its SQL after deployment;
// subsequent database changes belong in a new migration with new SQL resources.
public static class DatabaseObjects
{
    public static void Up(MigrationBuilder migration)
    {
        foreach (var file in new[] { "Cube", "Views", "Triggers" })
        {
            var resource = $"LabLend2.DAL.Migrations.Sql.Initial.{file}.sql";
            using var stream = typeof(DatabaseObjects).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing SQL resource: {resource}");
            using var reader = new StreamReader(stream);
            foreach (var batch in Regex.Split(reader.ReadToEnd(), @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(batch))
                    migration.Sql("EXEC(N'" + batch.Replace("'", "''") + "');");
        }
    }

    public static void Down(MigrationBuilder migration)
    {
        migration.Sql("DROP TRIGGER IF EXISTS dbo.TR_Reservations_Rules, dbo.TR_LoanItems_Rules, dbo.TR_Devices_Rules, dbo.TR_Loans_Immutable;");
        migration.Sql("DROP VIEW IF EXISTS dbo.vw_LoanCube;");
        migration.Sql("DROP PROCEDURE IF EXISTS dbo.RefreshLoanCube;");
        migration.Sql("DROP TYPE IF EXISTS dbo.LoanCubeTimes;");
        migration.Sql("DROP TABLE IF EXISTS dbo.LoanCube;");
        migration.Sql("DROP VIEW IF EXISTS dbo.vw_StudentLoanStatus;");
        migration.Sql("DROP VIEW IF EXISTS dbo.vw_BlockedStudent;");
        migration.Sql("DROP VIEW IF EXISTS dbo.vw_OverdueDevice, dbo.vw_DeviceAvailability;");
        migration.Sql("DROP VIEW IF EXISTS dbo.vw_NextDeviceReservation, dbo.vw_OpenLoan;");
    }
}
