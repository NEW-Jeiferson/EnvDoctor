using EnvDoctor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnvDoctor.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ScanRecord> Scans => Set<ScanRecord>();
    public DbSet<ScannedFile> ScannedFiles => Set<ScannedFile>();
    public DbSet<FindingRecord> Findings => Set<FindingRecord>();
    public DbSet<ConsentRecord> Consents => Set<ConsentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConsentRecord>(e =>
        {
            e.ToTable("consents");
            e.HasKey(c => c.Id);
            e.Property(c => c.Provider).HasMaxLength(ConsentRecord.ProviderMaxLength).IsRequired();
            e.HasOne(c => c.Project)
                .WithOne(p => p.Consent)
                .HasForeignKey<ConsentRecord>(c => c.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(c => c.ProjectId).IsUnique();
        });

        modelBuilder.Entity<Project>(e =>
        {
            e.ToTable("projects");
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
            e.HasIndex(p => p.Name).IsUnique();
        });

        modelBuilder.Entity<ScanRecord>(e =>
        {
            e.ToTable("scans");
            e.HasKey(s => s.Id);
            e.Property(s => s.SchemaVersion).HasMaxLength(ScanRecord.SchemaVersionMaxLength).IsRequired();
            e.HasOne(s => s.Project)
                .WithMany(p => p.Scans)
                .HasForeignKey(s => s.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => s.ReceivedAt);
            e.HasIndex(s => new { s.ProjectId, s.ReceivedAt });
        });

        modelBuilder.Entity<ScannedFile>(e =>
        {
            e.ToTable("scanned_files");
            e.HasKey(f => f.Id);
            e.Property(f => f.Path).HasMaxLength(ScannedFile.PathMaxLength).IsRequired();
            e.Property(f => f.Type).HasMaxLength(ScannedFile.TypeMaxLength).IsRequired();
            e.HasOne(f => f.ScanRecord)
                .WithMany(s => s.Files)
                .HasForeignKey(f => f.ScanRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FindingRecord>(e =>
        {
            e.ToTable("findings");
            e.HasKey(f => f.Id);
            e.Property(f => f.RuleId).HasMaxLength(FindingRecord.RuleIdMaxLength).IsRequired();
            e.Property(f => f.Severity).HasMaxLength(FindingRecord.SeverityMaxLength).IsRequired();
            e.Property(f => f.Category).HasMaxLength(FindingRecord.CategoryMaxLength).IsRequired();
            e.Property(f => f.Message).HasMaxLength(FindingRecord.MessageMaxLength).IsRequired();
            e.Property(f => f.File).HasMaxLength(FindingRecord.FileMaxLength);
            e.Property(f => f.Recommendation).HasMaxLength(FindingRecord.RecommendationMaxLength);
            e.HasOne(f => f.ScanRecord)
                .WithMany(s => s.Findings)
                .HasForeignKey(f => f.ScanRecordId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(f => new { f.ScanRecordId, f.Severity });
        });
    }
}
