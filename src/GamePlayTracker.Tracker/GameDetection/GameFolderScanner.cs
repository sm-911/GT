using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Tracker.GameDetection;

public sealed record DiscoveryCandidate(
    string FolderPath,
    string ExecutablePath,
    string ExecutableName,
    ExecutableRole SuggestedRole
);

public static class GameFolderScanner
{
    public static IReadOnlyList<DiscoveryCandidate> Scan(
        IEnumerable<string> rootDirectories,
        int maxDepth = 3)
    {
        var candidates = new List<DiscoveryCandidate>();

        foreach (var root in rootDirectories.Where(Directory.Exists))
        {
            ScanDirectory(root, currentDepth: 0, maxDepth, candidates);
        }

        return candidates;
    }

    private static void ScanDirectory(
        string directory,
        int currentDepth,
        int maxDepth,
        List<DiscoveryCandidate> candidates)
    {
        try
        {
            foreach (var exe in Directory.EnumerateFiles(directory, "*.exe"))
            {
                var name = Path.GetFileName(exe);
                var role = ProcessGroupingService.SuggestRole(name);
                candidates.Add(new DiscoveryCandidate(directory, exe, name, role));
            }

            if (currentDepth >= maxDepth) return;

            foreach (var subDir in Directory.EnumerateDirectories(directory))
            {
                ScanDirectory(subDir, currentDepth + 1, maxDepth, candidates);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Skip inaccessible directories cleanly without crashing scans.
        }
    }
}
