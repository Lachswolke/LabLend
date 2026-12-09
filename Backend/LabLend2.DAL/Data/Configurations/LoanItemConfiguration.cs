using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class LoanItemConfiguration : IEntityTypeConfiguration<LoanItem>
{
    public void Configure(EntityTypeBuilder<LoanItem> e)
    {
        e.ToTable("LoanItems", t =>
        {
            t.HasTrigger("TR_LoanItems_Rules");
            t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_LoanItems_Return", "([ReturnedAt] IS NULL AND [ReturnCondition] IS NULL AND [Remark] IS NULL) OR ([ReturnedAt] IS NOT NULL AND [ReturnCondition] IS NOT NULL AND [ReturnCondition] IN (N'Good', N'Damaged', N'Defective'))");
        });
        e.HasKey(x => new { x.LoanId, x.DeviceId });
        e.Property(x => x.LoanId).HasColumnType("int");
        e.Property(x => x.DeviceId).HasColumnType("int");
        e.Property(x => x.DueDate).HasColumnType("date");
        e.Property(x => x.ReturnedAt).HasColumnType("datetime2");
        e.Property(x => x.ReturnCondition).HasColumnType("nvarchar(20)").HasMaxLength(20).HasConversion<string>();
        e.Property(x => x.Remark).HasColumnType("nvarchar(200)").HasMaxLength(200);
        e.HasIndex(x => x.DeviceId);
        e.HasIndex(x => x.DeviceId, "IX_LoanItems_OpenDevice").IsUnique().HasFilter("[ReturnedAt] IS NULL");
        e.HasIndex(x => x.DueDate, "IX_LoanItems_OpenDueDate").HasFilter("[ReturnedAt] IS NULL");
        e.HasOne<Loan>().WithMany(l => l.Items).HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Device>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new LoanItem { LoanId = 1, DeviceId = 1, DueDate = new DateOnly(2026, 11, 8) },
            new LoanItem { LoanId = 2, DeviceId = 3, DueDate = new DateOnly(2026, 11, 8), ReturnedAt = new DateTime(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc), ReturnCondition = Condition.Defective, Remark = "Display defekt" });
    }
}
