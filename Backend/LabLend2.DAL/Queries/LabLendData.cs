using System.Data;
using LabLend2.DAL.Data;
using LabLend2.DAL.Interfaces;
using LabLend2.DAL.Entities;
using LabLend2.DAL.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace LabLend2.DAL.Queries;

// Fachlicher DAL-Vertrag; EF Core bleibt die einzige Unit of Work.
public sealed class LabLendData(LabLendContext db) : ILabLendData
{
    public Task<List<DeviceAvailability>> ListDevices(int? categoryId, bool? available, CancellationToken ct)
    {
        var query = db.DeviceAvailabilityView.AsNoTracking();
        if (categoryId is int category) query = query.Where(d => d.CategoryId == category);
        if (available is bool free) query = query.Where(d => d.IsAvailable == free);
        return Execute(() => query.OrderBy(d => d.Id).ToListAsync(ct));
    }
    public Task<DeviceAvailability?> GetDevice(int id, CancellationToken ct) =>
        Execute(() => db.DeviceAvailabilityView.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct));
    public Task<List<DeviceAvailability>> GetDevices(int[] ids, CancellationToken ct) =>
        Execute(() => db.DeviceAvailabilityView.AsNoTracking().Where(d => ids.Contains(d.Id)).ToListAsync(ct));
    public Task<List<Category>> ListCategories(CancellationToken ct) => Execute(() => db.Categories.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct));
    public Task<Category?> GetCategory(int id, CancellationToken ct) => Execute(() => db.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct));
    public Task<bool> CategoryExists(int id, CancellationToken ct) => Execute(() => db.Categories.AnyAsync(c => c.Id == id, ct));
    public Task<StudentLoanStatus?> GetStudentLoanStatus(int id, CancellationToken ct) =>
        Execute(() => db.StudentLoanStatusView.AsNoTracking().SingleOrDefaultAsync(s => s.StudentId == id, ct));
    public Task<bool> StaffExists(int id, CancellationToken ct) => Execute(() => db.Staff.AnyAsync(s => s.Id == id, ct));
    public Task<Device?> FindDevice(int id, CancellationToken ct) => Execute(() => db.Devices.FindAsync([id], ct).AsTask());
    public Task<LoanItem?> FindLoanItem(int loanId, int deviceId, CancellationToken ct) => Execute(() => db.LoanItems.FindAsync([loanId, deviceId], ct).AsTask());
    public Task<Loan?> GetLoan(int id, CancellationToken ct) => Execute(() => db.Loans.AsNoTracking().Include(l => l.Items).AsSingleQuery().SingleOrDefaultAsync(l => l.Id == id, ct));
    public Task<List<OverdueDevice>> Overdue(CancellationToken ct) => Execute(() => db.OverdueDeviceView.AsNoTracking()
        .OrderBy(i => i.DueDate).ThenBy(i => i.LoanId).ThenBy(i => i.DeviceId).ToListAsync(ct));
    public void AddCategory(Category category) => db.Categories.Add(category);
    public void AddDevice(Device device) => db.Devices.Add(device);
    public void DeleteDevice(Device device) => db.Devices.Remove(device);
    public void AddLoan(Loan loan) => db.Loans.Add(loan);
    public Task<bool> TeacherExists(int id, CancellationToken ct) => Execute(() => db.Teachers.AnyAsync(t => t.Id == id, ct));
    public Task<bool> HasReservationOverlap(int deviceId, DateOnly start, DateOnly end, CancellationToken ct) =>
        Execute(() => db.Reservations.AnyAsync(r => r.DeviceId == deviceId && r.StartDate <= end && r.EndDate >= start, ct));
    public Task<List<Reservation>> ListReservations(int? deviceId, CancellationToken ct) => Execute(() => db.Reservations.AsNoTracking()
        .Where(r => deviceId == null || r.DeviceId == deviceId).OrderBy(r => r.StartDate).ThenBy(r => r.Id).ToListAsync(ct));
    public Task<Reservation?> GetReservation(int id, CancellationToken ct) => Execute(() => db.Reservations.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct));
    public void AddReservation(Reservation reservation) => db.Reservations.Add(reservation);
    public Task<List<LoanCubeRow>> GetLoanCube(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        Execute(() => db.LoanCubeView.AsNoTracking()
            .Where(x => x.LoanedAtUtc >= fromUtc && x.LoanedAtUtc < toUtc && x.GroupingId != 0)
            .GroupBy(x => new { x.GroupingId, x.CategoryId, x.CategoryName, x.DeviceId, x.DeviceName })
            .Select(g => new LoanCubeRow
            {
                GroupingId = g.Key.GroupingId,
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                DeviceId = g.Key.DeviceId,
                DeviceName = g.Key.DeviceName,
                LoanCount = g.Sum(x => x.LoanCount)
            })
            .OrderBy(x => x.GroupingId).ThenByDescending(x => x.LoanCount)
            .ThenBy(x => x.CategoryId).ThenBy(x => x.DeviceId)
            .ToListAsync(ct));

    public Task<int> SaveChanges(CancellationToken ct) => Execute(() => db.SaveChangesAsync(ct));

    public Task<T> InTransaction<T>(Func<Task<T>> action, CancellationToken ct) => Execute(async () =>
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await action();
        await tx.CommitAsync(ct);
        return result;
    });
    public Task InTransaction(Func<Task> action, CancellationToken ct) => InTransaction(async () => { await action(); return true; }, ct);

    private static async Task<T> Execute<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (Exception error) when (error is not DataConflictException && IsConflict(error))
        {
            throw new DataConflictException(error, ConflictMessage(error));
        }
    }

    private static string ConflictMessage(Exception error)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            if (current is SqlException sql)
                foreach (SqlError e in sql.Errors)
                {
                    var message = e.Number switch
                    {
                        2601 or 2627 => "Eindeutiger Wert oder offene Ausleihe existiert bereits.",
                        547 => "Änderung verletzt eine Referenz oder Datenbankregel.",
                        1205 or 51014 => "Gleichzeitige Änderung; bitte erneut versuchen.",
                        51001 or 51003 or 51005 => "Historische Daten dürfen nicht verändert werden.",
                        51002 => "Anschaffungsdatum liegt in der Zukunft.",
                        51004 => "Kategorie oder Defektstatus kann bei offener Ausleihe nicht geändert werden.",
                        51006 or 51007 => "Ungültige Rückgabe.",
                        51008 => "Defektes Gerät oder ungültige Ausleihdauer.",
                        51009 => "Schüler hat überfällige Geräte.",
                        51010 or 51012 or 51013 => "Ausleihe oder Reservierung überschneidet einen bestehenden Zeitraum.",
                        51011 => "Reservierung liegt nicht in der Zukunft oder Gerät ist defekt.",
                        _ => null
                    };
                    if (message is not null) return message;
                }
        return "Datenbankkonflikt: Geschäftsregel, Referenz oder parallele Änderung.";
    }
    private static bool IsConflict(Exception? error)
    {
        for (var current = error; current is not null; current = current.InnerException)
            if (current is SqlException sql && sql.Errors.Cast<SqlError>().Any(e => e.Number is 2601 or 2627 or 547 or 1205 or >= 51001 and <= 51014))
                return true;
        return false;
    }
}
