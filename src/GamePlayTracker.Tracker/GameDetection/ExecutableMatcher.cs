using GamePlayTracker.Core.Enums;
using GamePlayTracker.Core.Models;
using GamePlayTracker.Tracker.ProcessMonitor;

namespace GamePlayTracker.Tracker.GameDetection;

public sealed record ExecutableMatchResult(
    ObservedProcess Process,
    GameExecutable? MatchedExecutable,
    bool IsQualifyingGameplay
);

public static class ExecutableMatcher
{
    public static ExecutableMatchResult Match(
        ObservedProcess process,
        IReadOnlyList<GameExecutable> knownExecutables)
    {
        if (string.IsNullOrWhiteSpace(process.ExecutablePath))
            return new ExecutableMatchResult(process, null, false);

        var normalizedPath = Path.GetFullPath(process.ExecutablePath);
        var fileName = Path.GetFileName(normalizedPath);

        var match = knownExecutables
            .Where(e => e.IsEnabled && string.Equals(e.ExecutablePath, normalizedPath, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.UserConfirmedMapping)
            .FirstOrDefault();

        if (match is null)
        {
            var nameMatches = knownExecutables
                .Where(e => e.IsEnabled && string.Equals(e.ExecutableName, fileName, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (nameMatches.Count == 1) match = nameMatches[0];
        }

        return new ExecutableMatchResult(process, match, match?.ExecutableRole == ExecutableRole.Gameplay);
    }
}
