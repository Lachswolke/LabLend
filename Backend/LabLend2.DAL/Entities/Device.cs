namespace LabLend2.DAL.Entities;

public sealed class Device
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly PurchaseDate { get; set; }
    public int CategoryId { get; set; }
    public bool IsDefective { get; set; }
}
