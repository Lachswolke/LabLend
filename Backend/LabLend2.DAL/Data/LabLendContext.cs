using LabLend2.DAL.Data.Configurations;
using LabLend2.DAL.Entities;
using LabLend2.DAL.Views;
using Microsoft.EntityFrameworkCore;
namespace LabLend2.DAL.Data;

public sealed class LabLendContext(DbContextOptions<LabLendContext> options) : DbContext(options)
{
    public DbSet<Person> Persons => Set<Person>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanItem> LoanItems => Set<LoanItem>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<DeviceAvailability> DeviceAvailabilityView => Set<DeviceAvailability>();
    public DbSet<OverdueDevice> OverdueDeviceView => Set<OverdueDevice>();
    public DbSet<StudentLoanStatus> StudentLoanStatusView => Set<StudentLoanStatus>();

    public DbSet<LoanCubeSlice> LoanCubeView => Set<LoanCubeSlice>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("dbo");
        model.UseCollation("Latin1_General_100_CI_AS");
        model.ApplyConfiguration(new PersonConfiguration());
        model.ApplyConfiguration(new StudentConfiguration());
        model.ApplyConfiguration(new StaffConfiguration());
        model.ApplyConfiguration(new TeacherConfiguration());
        model.ApplyConfiguration(new CategoryConfiguration());
        model.ApplyConfiguration(new DeviceConfiguration());
        model.ApplyConfiguration(new LoanConfiguration());
        model.ApplyConfiguration(new LoanItemConfiguration());
        model.ApplyConfiguration(new ReservationConfiguration());

        model.Entity<DeviceAvailability>(e => { e.HasNoKey(); e.ToView("vw_DeviceAvailability"); });
        model.Entity<OverdueDevice>(e => { e.HasNoKey(); e.ToView("vw_OverdueDevice"); });
        model.Entity<StudentLoanStatus>(e => { e.HasNoKey(); e.ToView("vw_StudentLoanStatus"); });
        model.Entity<LoanCubeSlice>(e => { e.HasNoKey(); e.ToView("vw_LoanCube"); });
    }
}
