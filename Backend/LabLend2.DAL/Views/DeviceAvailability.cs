namespace LabLend2.DAL.Views;

public sealed class DeviceAvailability
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly PurchaseDate { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int MaxLoanDays { get; set; }
    public DateOnly? OpenLoanDueDate { get; set; }
    public DateOnly? NextReservationStartDate { get; set; }
    public bool IsDefective { get; set; }
    public bool IsAvailable { get; set; }
}
