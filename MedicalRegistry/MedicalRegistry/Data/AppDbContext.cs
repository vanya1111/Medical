using Microsoft.EntityFrameworkCore;
using MedicalRegistry.Models;

namespace MedicalRegistry.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<MedicalRecord> MedicalRecords { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MedicalRegistry", "medical_registry.db");

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        options.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
        });

        model.Entity<MedicalRecord>(e =>
        {
            e.HasOne(r => r.Patient)
             .WithMany(u => u.MedicalRecordsAsPatient)
             .HasForeignKey(r => r.PatientId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Doctor)
             .WithMany(u => u.MedicalRecordsAsDoctor)
             .HasForeignKey(r => r.DoctorId)
             .OnDelete(DeleteBehavior.Restrict);

            e.Property(r => r.Status).HasConversion<string>();
        });

        model.Entity<AuditLog>(e =>
        {
            e.HasOne(a => a.User)
             .WithMany(u => u.AuditLogs)
             .HasForeignKey(a => a.UserId)
             .OnDelete(DeleteBehavior.SetNull);

            e.Property(a => a.Action).HasConversion<string>();
        });
    }
}
