using AKÇALMASİS.Models;
using Microsoft.EntityFrameworkCore;

namespace AKÇALMASİS.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Desk> Desks => Set<Desk>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<TelemetryLog> TelemetryLogs => Set<TelemetryLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.CardUid)
            .IsUnique();

        // Sunum/test için örnek kullanıcılar (kendi kart UID'lerinle güncelleyebilirsin)
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                FullName = "Burak Kahveci",
                StudentNumber = "b241210374",
                CardUid = "A3F9120B",
                PersonalWifiPassword = "masa2026"
            },
            new User
            {
                Id = 2,
                FullName = "Zeynep Kaya",
                StudentNumber = "b241210999",
                CardUid = "B4E8231C",
                PersonalWifiPassword = "masa2026"
            }
        );

        var seedTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Desk>().HasData(
            new Desk { DeskId = "MASA-01", DeskName = "Çalışma Masası 1", Status = "AVAILABLE", PendingLockCommand = null, LastSeen = seedTime },
            new Desk { DeskId = "MASA-02", DeskName = "Çalışma Masası 2", Status = "AVAILABLE", PendingLockCommand = null, LastSeen = seedTime }
        );
    }
}