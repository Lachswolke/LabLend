using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> e)
    {
        e.ToTable("Teachers");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.StaffId).HasColumnType("int");
        e.HasIndex(x => x.StaffId).IsUnique();
        e.HasOne<Staff>().WithOne().HasForeignKey<Teacher>(x => x.StaffId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new Teacher { Id = 1, StaffId = 1 });
    }
}
