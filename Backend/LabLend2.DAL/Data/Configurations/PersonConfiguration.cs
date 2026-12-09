using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> e)
    {
        e.ToTable("Persons", t =>
        {
            t.HasCheckConstraint("CK_Persons_FirstName_NotBlank", "LEN(LTRIM(RTRIM([FirstName]))) > 0");
            t.HasCheckConstraint("CK_Persons_LastName_NotBlank", "LEN(LTRIM(RTRIM([LastName]))) > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.FirstName).HasColumnType("nvarchar(50)").IsRequired().HasMaxLength(50);
        e.Property(x => x.LastName).HasColumnType("nvarchar(50)").IsRequired().HasMaxLength(50);
        e.HasData(new Person { Id = 1, FirstName = "Anna", LastName = "Muster" },
            new Person { Id = 2, FirstName = "Lukas", LastName = "Beispiel" },
            new Person { Id = 3, FirstName = "Eva", LastName = "Werkstatt" });
    }
}
