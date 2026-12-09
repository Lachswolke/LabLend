using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> e)
    {
        e.ToTable("Reservations", t =>
        {
            t.HasTrigger("TR_Reservations_Rules");
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_Reservations_Dates", "[EndDate] >= [StartDate]");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.TeacherId).HasColumnType("int");
        e.Property(x => x.DeviceId).HasColumnType("int");
        e.Property(x => x.StartDate).HasColumnType("date");
        e.Property(x => x.EndDate).HasColumnType("date");
        e.Property(x => x.Purpose).HasColumnType("nvarchar(200)").HasMaxLength(200);
        e.HasIndex(x => x.TeacherId);
        e.HasIndex(x => x.DeviceId);
        e.HasIndex(x => new { x.DeviceId, x.StartDate, x.EndDate });
        e.HasOne<Teacher>().WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Device>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
    }
}
