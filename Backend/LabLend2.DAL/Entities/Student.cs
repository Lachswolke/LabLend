namespace LabLend2.DAL.Entities;

public sealed class Student
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public string SchoolClass { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
