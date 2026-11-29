using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProvisionerCore.Models;

namespace ProvisionerCore.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<Node> Nodes => Set<Node>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<RentalJob> RentalJobs => Set<RentalJob>();

    // Session-cookie encryption keys; kept in Postgres so sign-ins survive restarts.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Template>(e =>
        {
            e.Property(t => t.Name).HasMaxLength(120).IsRequired();
            e.Property(t => t.Game).HasMaxLength(80).IsRequired();
            e.Property(t => t.DockerImage).HasMaxLength(255);
            e.Property(t => t.Startup).HasMaxLength(1024);
        });

        b.Entity<Node>(e =>
        {
            e.Property(n => n.Name).HasMaxLength(120).IsRequired();
            e.Property(n => n.Pool).HasMaxLength(80).IsRequired();
            e.Property(n => n.State).HasMaxLength(40).IsRequired();
        });

        b.Entity<Rental>(e =>
        {
            e.Property(r => r.Tenant).HasMaxLength(120).IsRequired();
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Address).HasMaxLength(255);
            e.Property(r => r.Error).HasMaxLength(1024);
            // Restrict: deleting a template or node must never silently delete the rentals on it.
            e.HasOne(r => r.Template).WithMany().HasForeignKey(r => r.TemplateId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Node).WithMany().HasForeignKey(r => r.NodeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => r.Tenant);
        });

        b.Entity<RentalJob>(e =>
        {
            e.Property(j => j.Action).HasConversion<string>().HasMaxLength(20);
            e.HasOne(j => j.Rental).WithMany().HasForeignKey(j => j.RentalId);
            e.HasIndex(j => j.Id).HasFilter("\"CompletedAt\" IS NULL").HasDatabaseName("IX_RentalJobs_Pending");
        });
    }
}
