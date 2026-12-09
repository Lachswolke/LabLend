using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> e)
    {
        e.ToTable("Devices", t =>
        {
            t.HasTrigger("TR_Devices_Rules");
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Devices_InventoryNumber_NotBlank", "LEN(LTRIM(RTRIM([InventoryNumber]))) > 0");
            t.HasCheckConstraint("CK_Devices_Name_NotBlank", "LEN(LTRIM(RTRIM([Name]))) > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.InventoryNumber).HasColumnType("nvarchar(20)").IsRequired().HasMaxLength(20);
        e.Property(x => x.Name).HasColumnType("nvarchar(100)").IsRequired().HasMaxLength(100);
        e.Property(x => x.PurchaseDate).HasColumnType("date");
        e.Property(x => x.CategoryId).HasColumnType("int");
        e.Property(x => x.IsDefective).HasColumnType("bit");
        e.HasIndex(x => x.CategoryId);
        e.HasIndex(x => x.InventoryNumber).IsUnique();
        e.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new Device { Id = 1, InventoryNumber = "INV-001", Name = "Oszilloskop", PurchaseDate = new DateOnly(2024, 1, 15), CategoryId = 1, IsDefective = false },
            new Device { Id = 2, InventoryNumber = "INV-002", Name = "Notebook", PurchaseDate = new DateOnly(2024, 2, 1), CategoryId = 2, IsDefective = false },
            new Device { Id = 3, InventoryNumber = "INV-003", Name = "Multimeter", PurchaseDate = new DateOnly(2024, 3, 1), CategoryId = 1, IsDefective = true },
            new Device { Id = 4, InventoryNumber = "INV-004", Name = "Netzgerät", PurchaseDate = new DateOnly(2024, 4, 1), CategoryId = 1, IsDefective = false },
            new Device { Id = 5, InventoryNumber = "INV-005", Name = "Notebook Ersatz", PurchaseDate = new DateOnly(2024, 5, 1), CategoryId = 2, IsDefective = false });
    }
}
