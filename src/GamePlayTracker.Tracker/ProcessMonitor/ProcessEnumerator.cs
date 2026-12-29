using System.ComponentModel;
using System.Diagnostics;

namespace GamePlayTracker.Tracker.ProcessMonitor;

public sealed record ObservedProcess(
    int ProcessId,
    DateTimeOffset? StartTimeUtc,
    string ProcessName,
    string? ExecutablePath
);

public static class ProcessEnumerator
{
    public static IReadOnlyList<ObservedProcess> Snapshot()
    {
        var results = new List<ObservedProcess>();

        foreach (var proc in Process.GetProcesses())
        {
            using (proc)
            {
                DateTimeOffset? startUtc = null;
                string? exePath = null;

                try { startUtc = proc.StartTime.ToUniversalTime(); }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException) { }

                try { exePath = proc.MainModule?.FileName; }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException) { }

                results.Add(new ObservedProcess(proc.Id, startUtc, proc.ProcessName, exePath));
            }
        }

        return results;
    }
}
