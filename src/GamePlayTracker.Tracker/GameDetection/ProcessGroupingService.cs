using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Tracker.GameDetection;

public static class ProcessGroupingService
{
    public static ExecutableRole SuggestRole(string executableName)
    {
        var lower = executableName.ToLowerInvariant();
        if (lower.Contains("launcher")) return ExecutableRole.Launcher;
        if (lower.Contains("updater") || lower.Contains("patcher")) return ExecutableRole.Updater;
        if (lower.Contains("crash") || lower.Contains("bugreport")) return ExecutableRole.CrashReporter;
        if (lower.Contains("anticheat") || lower.Contains("battleye")) return ExecutableRole.AntiCheat;
        if (lower.Contains("unins") || lower.Contains("setup") || lower.Contains("install") || lower.Contains("redist") || lower.Contains("directx"))
            return ExecutableRole.Installer;
        return ExecutableRole.Unknown;
    }

    public static bool IsQualifyingGameplay(ExecutableRole role) => role == ExecutableRole.Gameplay;
}
