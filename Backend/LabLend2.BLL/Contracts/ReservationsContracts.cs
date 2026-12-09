using System.ComponentModel.DataAnnotations;

namespace LabLend2.BLL.Contracts;

public sealed record ReservationRequest([Range(1, int.MaxValue)] int TeacherId, [Range(1, int.MaxValue)] int DeviceId, DateOnly StartDate, DateOnly EndDate, [MaxLength(200)] string? Purpose);

public sealed record ReservationResponse(int Id, int TeacherId, int DeviceId, DateOnly StartDate, DateOnly EndDate, string? Purpose);
