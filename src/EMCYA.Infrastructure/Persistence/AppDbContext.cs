using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<ArcaAccess> ArcaAccesses => Set<ArcaAccess>();
    public DbSet<ClientEmail> ClientEmails => Set<ClientEmail>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportFile> ReportFiles => Set<ReportFile>();
    public DbSet<VoucherReport> VoucherReports => Set<VoucherReport>();
    public DbSet<VoucherImage> VoucherImages => Set<VoucherImage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
