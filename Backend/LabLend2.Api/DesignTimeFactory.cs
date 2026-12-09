using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using LabLend2.DAL.Data;
namespace LabLend2.Api;
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<LabLendContext>
{
    public LabLendContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder().AddUserSecrets<DesignTimeFactory>(optional: true).AddEnvironmentVariables().Build();
        return new LabLendContext(new DbContextOptionsBuilder<LabLendContext>()
            .UseSqlServer(config.GetConnectionString("LabLend") ?? throw new InvalidOperationException("Set ConnectionStrings__LabLend or configure the LabLend user secret first.")).Options);
    }
}
