namespace LabLend2.DAL.Views;

public sealed class OverdueDevice
{
    public int LoanId { get; set; }
    public int DeviceId { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public int StudentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string SchoolClass { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
}
