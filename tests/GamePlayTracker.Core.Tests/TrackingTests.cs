using GamePlayTracker.Core.Enums;
using GamePlayTracker.Core.Models;
using GamePlayTracker.Tracker.GameDetection;
using GamePlayTracker.Tracker.ProcessMonitor;
using GamePlayTracker.Tracker.SessionManager;

namespace GamePlayTracker.Core.Tests;

public class TrackingTests
{
    [Fact]
    public void SessionLifecycle_TracksAndRecoversCleanly()
    {
        var gameId = Guid.NewGuid();
        var known = new List<GameExecutable>
        {
            new() { GameId = gameId, ExecutablePath = @"C:\Games\Test\game.exe", ExecutableName = "game.exe", ExecutableRole = ExecutableRole.Gameplay, UserConfirmedMapping = true },
            new() { GameId = gameId, ExecutablePath = @"C:\Games\Test\launcher.exe", ExecutableName = "launcher.exe", ExecutableRole = ExecutableRole.Launcher }
        };

        var t0 = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
        var mgr = new SessionManager();

        // Launcher does not start a session
        mgr.Observe([new ObservedProcess(100, t0, "launcher", @"C:\Games\Test\launcher.exe")], known, t0);
        Assert.Empty(mgr.ActiveSessions);

        // Gameplay starts a session
        mgr.Observe([new ObservedProcess(200, t0, "game", @"C:\Games\Test\game.exe")], known, t0.AddSeconds(5));
        Assert.Single(mgr.ActiveSessions);

        // Repeat scan is idempotent
        mgr.Observe([new ObservedProcess(200, t0, "game", @"C:\Games\Test\game.exe")], known, t0.AddSeconds(60));
        Assert.Single(mgr.ActiveSessions.First().Processes);

        // Exit completes session with exact duration
        var completed = mgr.Observe([], known, t0.AddSeconds(120));
        Assert.Single(completed);
        Assert.Equal(120, completed[0].DurationSeconds);
        Assert.Equal(SessionStatus.Completed, completed[0].SessionStatus);

        // Recovery closes stale session at LastHeartbeatAtUtc (never adds downtime)
        var stale = new GameSession { GameId = gameId, StartedAtUtc = t0, LastHeartbeatAtUtc = t0.AddMinutes(10), SessionStatus = SessionStatus.Active };
        Assert.Equal(1, SessionManager.RecoverStaleSessions([stale]));
        Assert.Equal(SessionStatus.Recovered, stale.SessionStatus);
        Assert.Equal(600, stale.DurationSeconds);
        Assert.True(stale.IsEndTimeEstimated);

        // Role heuristic smoke check
        Assert.Equal(ExecutableRole.Launcher, ProcessGroupingService.SuggestRole("GameLauncher.exe"));
        Assert.Equal(ExecutableRole.CrashReporter, ProcessGroupingService.SuggestRole("UnityCrashHandler64.exe"));
    }
}
