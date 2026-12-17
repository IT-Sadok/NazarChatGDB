using Microsoft.EntityFrameworkCore;
using ChatGDB.Models;

namespace ChatGDB.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<DataSource> DataSources => Set<DataSource>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");
            entity.HasKey(project => project.Id);
            entity.Property(project => project.Name).HasMaxLength(120).IsRequired();
            entity.Property(project => project.CreatedAtUtc).IsRequired();
        });

        modelBuilder.Entity<DataSource>(entity =>
        {
            entity.ToTable("DataSources");
            entity.HasKey(dataSource => dataSource.Id);
            entity.Property(dataSource => dataSource.Name).HasMaxLength(120).IsRequired();
            entity.Property(dataSource => dataSource.Provider).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(dataSource => dataSource.ProtectedConnectionString).IsRequired();
            entity.Property(dataSource => dataSource.CreatedAtUtc).IsRequired();
            entity.HasOne(dataSource => dataSource.Project)
                .WithMany(project => project.DataSources)
                .HasForeignKey(dataSource => dataSource.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(dataSource => dataSource.ProjectId);
        });
    }
}
