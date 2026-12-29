using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Core.Models;

public sealed class GameSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameId { get; set; }
    public Guid? GameInstallationId { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset? EndedAtUtc { get; set; }
    public long DurationSeconds { get; set; }
    public SessionStatus SessionStatus { get; set; } = SessionStatus.Active;
    public SessionEndReason EndReason { get; set; } = SessionEndReason.Unknown;
    public bool IsEndTimeEstimated { get; set; }
    public DateTimeOffset LastHeartbeatAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Game? Game { get; set; }
    public GameInstallation? Installation { get; set; }
    public ICollection<SessionProcess> Processes { get; set; } = [];
}
