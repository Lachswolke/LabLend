namespace LabLend2.DAL.Views;

// Keyless read model of dbo.vw_LoanCube, one cube per UTC timestamp.
public sealed class LoanCubeSlice
{
    public DateTime LoanedAtUtc { get; set; }
    public int GroupingId { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public int? DeviceId { get; set; }
    public string? DeviceName { get; set; }
    public long LoanCount { get; set; }
}
