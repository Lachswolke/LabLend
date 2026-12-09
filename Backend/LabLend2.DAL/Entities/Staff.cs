namespace LabLend2.DAL.Entities;

public sealed class Staff
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public string Shortcode { get; set; } = string.Empty;
}
