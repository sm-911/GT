using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Core.Models;

public sealed class GameInstallation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameId { get; set; }
    public string InstallPath { get; set; } = string.Empty;
    public string? VolumeIdentifier { get; set; }
    public string? VersionLabel { get; set; }
    public InstallationStatus InstallationStatus { get; set; } = InstallationStatus.Unknown;
    public DateTimeOffset? LastVerifiedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Game? Game { get; set; }
    public ICollection<GameExecutable> Executables { get; set; } = [];
    public ICollection<GameSession> Sessions { get; set; } = [];
}
