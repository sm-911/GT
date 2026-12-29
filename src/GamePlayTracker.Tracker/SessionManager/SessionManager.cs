using GamePlayTracker.Core.Enums;
using GamePlayTracker.Core.Models;
using GamePlayTracker.Tracker.GameDetection;
using GamePlayTracker.Tracker.ProcessMonitor;

namespace GamePlayTracker.Tracker.SessionManager;

public sealed class SessionManager
{
    private readonly Dictionary<Guid, GameSession> _active = [];

    public IReadOnlyCollection<GameSession> ActiveSessions => _active.Values;

    public IReadOnlyList<GameSession> Observe(
        IReadOnlyList<ObservedProcess> processes,
        IReadOnlyList<GameExecutable> knownExecutables,
        DateTimeOffset nowUtc)
    {
        var seenGames = new HashSet<Guid>();
        var completed = new List<GameSession>();

        foreach (var proc in processes)
        {
            var match = ExecutableMatcher.Match(proc, knownExecutables);
            if (!match.IsQualifyingGameplay || match.MatchedExecutable is null) continue;

            var exe = match.MatchedExecutable;
            var startUtc = proc.StartTimeUtc ?? nowUtc;
            seenGames.Add(exe.GameId);

            if (!_active.TryGetValue(exe.GameId, out var session))
            {
                session = new GameSession
                {
                    GameId = exe.GameId,
                    GameInstallationId = exe.GameInstallationId,
                    StartedAtUtc = startUtc,
                    LastHeartbeatAtUtc = nowUtc,
                    SessionStatus = SessionStatus.Active
                };
                _active[exe.GameId] = session;
            }
            else
            {
                session.LastHeartbeatAtUtc = nowUtc;
                session.UpdatedAtUtc = nowUtc;
            }

            // Idempotent by (ProcessId, ProcessStartTimeUtc) to handle repeated scans & PID reuse.
            var alreadyTracked = session.Processes.Any(p =>
                p.ProcessId == proc.ProcessId && p.ProcessStartTimeUtc == startUtc);
            if (!alreadyTracked)
            {
                session.Processes.Add(new SessionProcess
                {
                    GameSessionId = session.Id,
                    ProcessId = proc.ProcessId,
                    ProcessStartTimeUtc = startUtc,
                    ExecutablePath = proc.ExecutablePath ?? exe.ExecutablePath,
                    ExecutableRole = exe.ExecutableRole,
                    ObservedAtUtc = nowUtc
                });
            }
        }

        // Finalize active sessions whose qualifying processes are no longer running.
        foreach (var gameId in _active.Keys.Where(id => !seenGames.Contains(id)).ToList())
        {
            var session = _active[gameId];
            _active.Remove(gameId);
            session.EndedAtUtc = nowUtc;
            session.DurationSeconds = Math.Max(0, (long)(nowUtc - session.StartedAtUtc).TotalSeconds);
            session.SessionStatus = SessionStatus.Completed;
            session.EndReason = SessionEndReason.NoQualifyingProcesses;
            session.UpdatedAtUtc = nowUtc;
            foreach (var p in session.Processes.Where(p => p.ExitedAtUtc is null))
                p.ExitedAtUtc = nowUtc;
            completed.Add(session);
        }

        return completed;
    }

    public static int RecoverStaleSessions(IEnumerable<GameSession> openSessions)
    {
        var count = 0;
        foreach (var session in openSessions.Where(s => s.SessionStatus == SessionStatus.Active))
        {
            var boundary = session.LastHeartbeatAtUtc > session.StartedAtUtc
                ? session.LastHeartbeatAtUtc
                : session.StartedAtUtc;

            session.EndedAtUtc = boundary;
            session.DurationSeconds = Math.Max(0, (long)(boundary - session.StartedAtUtc).TotalSeconds);
            session.SessionStatus = SessionStatus.Recovered;
            session.EndReason = SessionEndReason.Recovery;
            session.IsEndTimeEstimated = true;
            session.UpdatedAtUtc = DateTimeOffset.UtcNow;
            count++;
        }
        return count;
    }
}
