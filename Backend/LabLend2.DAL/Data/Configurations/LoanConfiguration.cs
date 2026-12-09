using LabLend2.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LabLend2.DAL.Data.Configurations;

internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> e)
    {
        e.ToTable("Loans", t =>
        {
            t.HasTrigger("TR_Loans_Immutable");
            t.UseSqlOutputClause(false);
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnType("int").UseIdentityColumn();
        e.Property(x => x.StudentId).HasColumnType("int");
        e.Property(x => x.StaffId).HasColumnType("int");
        e.Property(x => x.LoanedAt).HasColumnType("datetime2");
        e.HasIndex(x => x.StudentId);
        e.HasIndex(x => x.StaffId);
        e.HasIndex(x => x.LoanedAt);
        e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Staff>().WithMany().HasForeignKey(x => x.StaffId).OnDelete(DeleteBehavior.Restrict);
        e.HasData(new Loan { Id = 1, StudentId = 1, StaffId = 1, LoanedAt = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc) },
            new Loan { Id = 2, StudentId = 2, StaffId = 1, LoanedAt = new DateTime(2026, 11, 1, 11, 0, 0, DateTimeKind.Utc) });
    }
}
