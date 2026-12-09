using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class StaffConfiguration : IEntityTypeConfiguration<Staff>
{
    public void Configure(EntityTypeBuilder<Staff> e)
    {
        e.ToTable("Staff", t =>
        {
            t.HasCheckConstraint("CK_Staff_Shortcode_NotBlank", "LEN(LTRIM(RTRIM([Shortcode]))) > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.PersonId).HasColumnType("int");
        e.Property(x => x.Shortcode).HasColumnType("nvarchar(10)").IsRequired().HasMaxLength(10);
        e.HasIndex(x => x.PersonId).IsUnique();
        e.HasIndex(x => x.Shortcode).IsUnique();
        e.HasOne<Person>().WithOne().HasForeignKey<Staff>(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new Staff { Id = 1, PersonId = 3, Shortcode = "EW" });
    }
}
