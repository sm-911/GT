using GamePlayTracker.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace GamePlayTracker.Data.Database;

public sealed class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
{
    public DbSet<Game> Games => Set<Game>();
    public DbSet<GameInstallation> Installations => Set<GameInstallation>();
    public DbSet<GameExecutable> Executables => Set<GameExecutable>();
    public DbSet<GameSession> Sessions => Set<GameSession>();
    public DbSet<SessionProcess> SessionProcesses => Set<SessionProcess>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Game>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(256);
            e.Property(x => x.NormalizedTitle).IsRequired().HasMaxLength(256);
            e.HasIndex(x => x.NormalizedTitle);
        });

        modelBuilder.Entity<GameInstallation>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.InstallPath).IsRequired().HasMaxLength(1024);
            e.HasOne(x => x.Game)
                .WithMany(g => g.Installations)
                .HasForeignKey(x => x.GameId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.GameId);
        });

        modelBuilder.Entity<GameExecutable>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ExecutablePath).IsRequired().HasMaxLength(1024);
            e.Property(x => x.ExecutableName).IsRequired().HasMaxLength(256);
            e.HasOne(x => x.Game)
                .WithMany(g => g.Executables)
                .HasForeignKey(x => x.GameId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Installation)
                .WithMany(i => i.Executables)
                .HasForeignKey(x => x.GameInstallationId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.ExecutableName);
            e.HasIndex(x => x.GameId);
        });

        modelBuilder.Entity<GameSession>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Game)
                .WithMany(g => g.Sessions)
                .HasForeignKey(x => x.GameId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Installation)
                .WithMany(i => i.Sessions)
                .HasForeignKey(x => x.GameInstallationId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.GameId);
            e.HasIndex(x => x.StartedAtUtc);
            e.HasIndex(x => x.SessionStatus);
        });

        modelBuilder.Entity<SessionProcess>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ExecutablePath).IsRequired().HasMaxLength(1024);
            e.HasOne(x => x.Session)
                .WithMany(s => s.Processes)
                .HasForeignKey(x => x.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ProcessId, x.ProcessStartTimeUtc });
        });
    }
}
