using System.ComponentModel.DataAnnotations;
using LabLend2.DAL.Entities;

namespace LabLend2.BLL.Contracts;

public sealed record LoanDeviceRequest([Range(1,int.MaxValue)] int DeviceId, DateOnly? DueDate);

public sealed record LoanRequest([Range(1,int.MaxValue)] int StudentId, [Range(1,int.MaxValue)] int StaffId, [Required, MinLength(1)] List<LoanDeviceRequest> Devices);

public sealed record ReturnRequest([Required] Condition? ReturnCondition, [MaxLength(200)] string? Remark);

public sealed record LoanItemResponse(int DeviceId, DateOnly DueDate, DateTime? ReturnedAt, Condition? ReturnCondition, string? Remark);

public sealed record LoanResponse(int Id, int StudentId, int StaffId, DateTime LoanedAt, List<LoanItemResponse> Devices);

public sealed record OverdueResponse(int LoanId, int DeviceId, string InventoryNumber, string DeviceName, int StudentId, string FirstName, string LastName, string SchoolClass, string Email, DateOnly DueDate);
