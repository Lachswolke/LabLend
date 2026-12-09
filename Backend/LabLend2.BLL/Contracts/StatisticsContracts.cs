namespace LabLend2.BLL.Contracts;

public sealed record LoanCountResponse(int Id, string Name, long LoanCount);

public sealed record LoanStatisticsResponse(DateOnly From, DateOnly To, List<LoanCountResponse> Devices, List<LoanCountResponse> Categories, long TotalLoanCount);
