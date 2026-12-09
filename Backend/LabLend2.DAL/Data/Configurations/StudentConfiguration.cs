using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> e)
    {
        e.ToTable("Students", t =>
        {
            t.HasCheckConstraint("CK_Students_SchoolClass_NotBlank", "LEN(LTRIM(RTRIM([SchoolClass]))) > 0");
            t.HasCheckConstraint("CK_Students_Email_NotBlank", "LEN(LTRIM(RTRIM([Email]))) > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.PersonId).HasColumnType("int");
        e.Property(x => x.SchoolClass).HasColumnType("nvarchar(10)").IsRequired().HasMaxLength(10);
        e.Property(x => x.Email).HasColumnType("nvarchar(100)").IsRequired().HasMaxLength(100);
        e.HasIndex(x => x.PersonId).IsUnique();
        e.HasIndex(x => x.Email).IsUnique();
        e.HasOne<Person>().WithOne().HasForeignKey<Student>(x => x.PersonId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new Student { Id = 1, PersonId = 1, SchoolClass = "5AHIF", Email = "anna@example.invalid" },
            new Student { Id = 2, PersonId = 2, SchoolClass = "5BHIF", Email = "lukas@example.invalid" });
    }
}
