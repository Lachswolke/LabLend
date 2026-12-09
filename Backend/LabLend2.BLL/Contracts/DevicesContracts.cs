using System.ComponentModel.DataAnnotations;

namespace LabLend2.BLL.Contracts;

public sealed record DeviceRequest([Required, MaxLength(20)] string InventoryNumber, [Required, MaxLength(100)] string Name, DateOnly PurchaseDate, [Range(1,int.MaxValue)] int CategoryId);

public sealed record DeviceResponse(int Id, string InventoryNumber, string Name, DateOnly PurchaseDate, int CategoryId, string CategoryName, bool IsDefective, bool IsAvailable);
