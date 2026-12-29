using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Core.Models;

public sealed class SessionProcess
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameSessionId { get; set; }
    public int ProcessId { get; set; }
    public DateTimeOffset ProcessStartTimeUtc { get; set; }
    public string ExecutablePath { get; set; } = string.Empty;
    public ExecutableRole ExecutableRole { get; set; } = ExecutableRole.Unknown;
    public DateTimeOffset ObservedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExitedAtUtc { get; set; }

    public GameSession? Session { get; set; }
}
