using System.ComponentModel.DataAnnotations;

namespace LabLend2.BLL.Contracts;

public sealed record CategoryRequest([Required, MaxLength(50)] string Name, [Range(1,int.MaxValue)] int MaxLoanDays);

public sealed record CategoryResponse(int Id, string Name, int MaxLoanDays);
