using LabLend2.BLL.Contracts;

namespace LabLend2.BLL.Interfaces;

/// <summary>Fachliche Operationen für die HTTP-Schicht oder andere Clients.</summary>
public interface ILabLendService
{
    Task<List<DeviceResponse>> ListDevices(int? categoryId, bool? available, CancellationToken ct);
    Task<DeviceResponse> GetDevice(int id, CancellationToken ct);
    Task<List<CategoryResponse>> ListCategories(CancellationToken ct);
    Task<CategoryResponse> GetCategory(int id, CancellationToken ct);
    Task<CategoryResponse> CreateCategory(CategoryRequest request, CancellationToken ct);
    Task<DeviceResponse> CreateDevice(DeviceRequest request, CancellationToken ct);
    Task UpdateDevice(int id, DeviceRequest request, CancellationToken ct);
    Task DeleteDevice(int id, CancellationToken ct);
    Task<LoanResponse> GetLoan(int id, CancellationToken ct);
    Task<LoanResponse> CreateLoan(LoanRequest request, CancellationToken ct);
    Task ReturnDevice(int loanId, int deviceId, ReturnRequest request, CancellationToken ct);
    Task Repair(int id, CancellationToken ct);
    Task<List<OverdueResponse>> Overdue(CancellationToken ct);
    Task<List<ReservationResponse>> ListReservations(int? deviceId, CancellationToken ct);
    Task<ReservationResponse> GetReservation(int id, CancellationToken ct);
    Task<ReservationResponse> CreateReservation(ReservationRequest request, CancellationToken ct);
    Task<LoanStatisticsResponse> LoanStatistics(DateOnly from, DateOnly to, CancellationToken ct);
}
