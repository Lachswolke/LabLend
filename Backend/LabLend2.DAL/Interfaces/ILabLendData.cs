using LabLend2.DAL.Entities;
using LabLend2.DAL.Views;

namespace LabLend2.DAL.Interfaces;

/// <summary>Fachlicher Datenzugriff ohne EF-Core-Typen in der Schnittstelle.</summary>
/// <remarks>
/// Eine Instanz pro Request. FindDevice/FindLoanItem liefern änderbare Entitäten;
/// SaveChanges persistiert deren Änderungen und vorgemerkte Inserts/Deletes,
/// einschließlich generierter IDs. Read-Model-Abfragen sehen bereits gespeicherte
/// Änderungen derselben Transaktion. InTransaction führt die gesamte Aktion atomar
/// und mit Serializable-Semantik aus; bei Fehlern wird zurückgerollt.
/// Implementierungen müssen dieselben Integritätsregeln (inklusive Defektstatus
/// nach Rückgabe) sicherstellen und Datenkonflikte als DataConflictException melden.
/// </remarks>
public interface ILabLendData
{
    Task<List<DeviceAvailability>> ListDevices(int? categoryId, bool? available, CancellationToken ct);
    Task<DeviceAvailability?> GetDevice(int id, CancellationToken ct);
    Task<List<DeviceAvailability>> GetDevices(int[] ids, CancellationToken ct);
    Task<List<Category>> ListCategories(CancellationToken ct);
    Task<Category?> GetCategory(int id, CancellationToken ct);
    Task<bool> CategoryExists(int id, CancellationToken ct);
    Task<StudentLoanStatus?> GetStudentLoanStatus(int id, CancellationToken ct);
    Task<bool> StaffExists(int id, CancellationToken ct);
    Task<Device?> FindDevice(int id, CancellationToken ct);
    Task<LoanItem?> FindLoanItem(int loanId, int deviceId, CancellationToken ct);
    // Includes all loan items; AddLoan persists the whole aggregate.
    Task<Loan?> GetLoan(int id, CancellationToken ct);
    Task<List<OverdueDevice>> Overdue(CancellationToken ct);
    void AddCategory(Category category);
    void AddDevice(Device device);
    void DeleteDevice(Device device);
    void AddLoan(Loan loan);
    Task<bool> TeacherExists(int id, CancellationToken ct);
    Task<bool> HasReservationOverlap(int deviceId, DateOnly start, DateOnly end, CancellationToken ct);
    Task<List<Reservation>> ListReservations(int? deviceId, CancellationToken ct);
    Task<Reservation?> GetReservation(int id, CancellationToken ct);
    void AddReservation(Reservation reservation);
    // Levels 1 (category), 2 (device), 3 (total); ranked by count DESC, ID ASC.
    // An empty interval returns no rows; the BLL supplies the zero total.
    Task<List<LoanCubeRow>> GetLoanCube(DateTime fromUtc, DateTime toUtc, CancellationToken ct);
    Task<int> SaveChanges(CancellationToken ct);
    Task<T> InTransaction<T>(Func<Task<T>> action, CancellationToken ct);
    Task InTransaction(Func<Task> action, CancellationToken ct);
}
