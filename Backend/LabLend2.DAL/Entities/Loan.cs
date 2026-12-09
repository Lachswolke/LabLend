namespace LabLend2.DAL.Entities;

public sealed class Loan
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int StaffId { get; set; }
    public DateTime LoanedAt { get; set; }
    public List<LoanItem> Items { get; set; } = [];
}
