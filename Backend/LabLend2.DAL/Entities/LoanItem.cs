namespace LabLend2.DAL.Entities;

public sealed class LoanItem
{
    public int LoanId { get; set; }
    public int DeviceId { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public Condition? ReturnCondition { get; set; }
    public string? Remark { get; set; }
}
