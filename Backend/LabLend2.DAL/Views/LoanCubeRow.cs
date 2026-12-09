namespace LabLend2.DAL.Views;

// Aggregated result of the SQL cube view for a requested time interval.
public sealed class LoanCubeRow
{
    public int GroupingId { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public int? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public long LoanCount { get; set; }
}
