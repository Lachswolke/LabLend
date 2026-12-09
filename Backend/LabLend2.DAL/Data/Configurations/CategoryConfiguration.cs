using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> e)
    {
        e.ToTable("Categories", t =>
        {
            t.HasCheckConstraint("CK_Categories_MaxLoanDays", "[MaxLoanDays] > 0");
            t.HasCheckConstraint("CK_Categories_Name_NotBlank", "LEN(LTRIM(RTRIM([Name]))) > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.Name).HasColumnType("nvarchar(50)").IsRequired().HasMaxLength(50);
        e.Property(x => x.MaxLoanDays).HasColumnType("int");
        e.HasIndex(x => x.Name).IsUnique();
        e.HasData(new Category { Id = 1, Name = "Messtechnik", MaxLoanDays = 7 },
            new Category { Id = 2, Name = "Notebook", MaxLoanDays = 14 });
    }
}
