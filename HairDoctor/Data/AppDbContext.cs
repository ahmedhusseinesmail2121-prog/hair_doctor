using HairDoctor.Models;
using HairDoctor.Services;
using Microsoft.EntityFrameworkCore;

namespace HairDoctor.Data;

public class AppDbContext : DbContext
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<TreatmentSession> Sessions => Set<TreatmentSession>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={AppPaths.Database}");

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Patient>().HasIndex(p => p.FullName);
        b.Entity<Patient>().HasIndex(p => p.Phone);

        b.Entity<Patient>().HasMany(p => p.Sessions).WithOne(s => s.Patient)
            .HasForeignKey(s => s.PatientId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Patient>().HasMany(p => p.Medications).WithOne(m => m.Patient)
            .HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Patient>().HasMany(p => p.Media).WithOne(m => m.Patient)
            .HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Cascade);
    }
}
