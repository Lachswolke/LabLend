namespace LabLend2.DAL.Entities;

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MaxLoanDays { get; set; }
}
