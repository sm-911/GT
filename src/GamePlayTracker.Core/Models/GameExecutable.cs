using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Core.Models;

public sealed class GameExecutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameId { get; set; }
    public Guid? GameInstallationId { get; set; }
    public string ExecutablePath { get; set; } = string.Empty;
    public string ExecutableName { get; set; } = string.Empty;
    public ExecutableRole ExecutableRole { get; set; } = ExecutableRole.Unknown;
    public bool IsEnabled { get; set; } = true;
    public bool UserConfirmedMapping { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Game? Game { get; set; }
    public GameInstallation? Installation { get; set; }
}
