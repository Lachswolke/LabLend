namespace LabLend2.DAL.Entities;

public sealed class Reservation
{
    public int Id { get; set; }
    public int TeacherId { get; set; }
    public int DeviceId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Purpose { get; set; }
}
