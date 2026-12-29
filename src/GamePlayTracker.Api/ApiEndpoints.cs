using GamePlayTracker.Core.Enums;
using GamePlayTracker.Core.Models;
using GamePlayTracker.Data.Database;
using GamePlayTracker.Tracker.GameDetection;
using GamePlayTracker.Tracker.ProcessMonitor;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GamePlayTracker.Api;

public sealed record CreateGameRequest(string Title, int? ReleaseYear = null, string? Genre = null, string? ExecutablePath = null);
public sealed record UpdateGameRequest(string Title, int? ReleaseYear = null, string? Genre = null, CompletionStatus? CompletionStatus = null);
public sealed record UpdateCompletionRequest(CompletionStatus Status);
public sealed record ScanRequest(string[] Roots, int MaxDepth = 3);

public static class ApiEndpoints
{
    private static readonly string[] IgnoredPathTokens =
    [
        "_redist", "redist", "artbook", "ost", "advguide", "bonus", "soundtrack",
        "directx", "vcredist", "support", "crash", "unins", "setup", "install", "bugreport"
    ];

    public static void MapGamePlayTrackerApi(this WebApplication app, Func<string?>? browseExe = null)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok", utcNow = DateTimeOffset.UtcNow }));

        api.MapGet("/browse-exe", () => Results.Ok(new { path = browseExe?.Invoke() }));

        api.MapGet("/games", async (GameDbContext db) =>
        {
            var games = await db.Games
                .AsNoTracking()
                .OrderBy(g => g.Title)
                .Select(g => new
                {
                    g.Id,
                    g.Title,
                    g.ReleaseYear,
                    g.Genre,
                    g.CompletionStatus,
                    TotalSeconds = g.Sessions.Sum(s => s.DurationSeconds),
                    SessionCount = g.Sessions.Count
                })
                .ToListAsync();
            return Results.Ok(games);
        });

        api.MapPost("/games", async (CreateGameRequest req, GameDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Title))
                return Results.BadRequest(new { error = "Title is required." });

            var game = new Game
            {
                Title = req.Title.Trim(),
                NormalizedTitle = req.Title.Trim().ToLowerInvariant(),
                ReleaseYear = req.ReleaseYear,
                Genre = req.Genre?.Trim()
            };
            db.Games.Add(game);

            if (!string.IsNullOrWhiteSpace(req.ExecutablePath) && File.Exists(req.ExecutablePath))
            {
                var install = new GameInstallation
                {
                    GameId = game.Id,
                    InstallPath = Path.GetDirectoryName(req.ExecutablePath) ?? "",
                    InstallationStatus = InstallationStatus.Installed,
                    LastVerifiedAtUtc = DateTimeOffset.UtcNow
                };
                db.Installations.Add(install);
                db.Executables.Add(new GameExecutable
                {
                    GameId = game.Id,
                    GameInstallationId = install.Id,
                    ExecutablePath = Path.GetFullPath(req.ExecutablePath),
                    ExecutableName = Path.GetFileName(req.ExecutablePath),
                    ExecutableRole = ExecutableRole.Gameplay,
                    IsEnabled = true,
                    UserConfirmedMapping = true
                });
            }

            await db.SaveChangesAsync();
            return Results.Created($"/api/games/{game.Id}", new { game.Id, game.Title, game.CompletionStatus });
        });

        api.MapPut("/games/{id:guid}", async (Guid id, UpdateGameRequest req, GameDbContext db) =>
        {
            var game = await db.Games.FindAsync(id);
            if (game is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(req.Title))
                return Results.BadRequest(new { error = "Title is required." });

            game.Title = req.Title.Trim();
            game.NormalizedTitle = game.Title.ToLowerInvariant();
            game.ReleaseYear = req.ReleaseYear;
            game.Genre = string.IsNullOrWhiteSpace(req.Genre) ? null : req.Genre.Trim();
            if (req.CompletionStatus.HasValue) game.CompletionStatus = req.CompletionStatus.Value;
            game.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(new { game.Id, game.Title, game.ReleaseYear, game.Genre, game.CompletionStatus });
        });

        api.MapDelete("/games/{id:guid}", async (Guid id, GameDbContext db) =>
        {
            var game = await db.Games.FindAsync(id);
            if (game is null) return Results.NotFound();
            db.Sessions.RemoveRange(db.Sessions.Where(s => s.GameId == id));
            db.Executables.RemoveRange(db.Executables.Where(e => e.GameId == id));
            db.Installations.RemoveRange(db.Installations.Where(i => i.GameId == id));
            db.Games.Remove(game);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapPatch("/games/{id:guid}/completion", async (Guid id, UpdateCompletionRequest req, GameDbContext db) =>
        {
            var game = await db.Games.FindAsync(id);
            if (game is null) return Results.NotFound();
            game.CompletionStatus = req.Status;
            game.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(new { game.Id, game.CompletionStatus });
        });

        api.MapGet("/games/{id:guid}/sessions", async (Guid id, GameDbContext db) =>
        {
            var sessions = await db.Sessions
                .AsNoTracking()
                .Where(s => s.GameId == id)
                .OrderByDescending(s => s.StartedAtUtc)
                .Select(s => new { s.Id, s.StartedAtUtc, s.EndedAtUtc, s.DurationSeconds, s.SessionStatus, s.EndReason, s.IsEndTimeEstimated })
                .ToListAsync();
            return Results.Ok(sessions);
        });

        api.MapGet("/processes", () =>
        {
            var snap = ProcessEnumerator.Snapshot();
            return Results.Ok(new { count = snap.Count, items = snap.Take(25) });
        });

        api.MapPost("/scan", (ScanRequest req) =>
            Results.Ok(GameFolderScanner.Scan(req.Roots ?? [], Math.Clamp(req.MaxDepth, 1, 5))));

        api.MapPost("/scan/auto", async (GameDbContext db) =>
        {
            var roots = new List<string>();
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
            {
                var r = drive.RootDirectory.FullName;
                string[] subPaths =
                [
                    Path.Combine(r, "Games"),
                    Path.Combine(r, "SteamLibrary", "steamapps", "common"),
                    Path.Combine(r, "Program Files (x86)", "Steam", "steamapps", "common"),
                    Path.Combine(r, "Program Files", "Epic Games"),
                    Path.Combine(r, "GOG Games"),
                    Path.Combine(r, "XboxGames"),
                    Path.Combine(r, "Riot Games"),
                    Path.Combine(r, "Program Files (x86)", "Ubisoft", "Ubisoft Game Launcher", "games")
                ];
                roots.AddRange(subPaths.Where(Directory.Exists));
            }

            var existingTitles = (await db.Games.Select(g => g.NormalizedTitle).ToListAsync()).ToHashSet();
            var added = 0;

            foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string[] gameDirs;
                try { gameDirs = Directory.GetDirectories(root); }
                catch { continue; }

                foreach (var gameDir in gameDirs)
                {
                    var folderName = Path.GetFileName(gameDir.TrimEnd(Path.DirectorySeparatorChar));
                    if (string.IsNullOrWhiteSpace(folderName)) continue;
                    if (IgnoredPathTokens.Any(t => folderName.Contains(t, StringComparison.OrdinalIgnoreCase))) continue;

                    var normalized = folderName.ToLowerInvariant();
                    if (existingTitles.Contains(normalized)) continue;

                    // Pick largest non-ignored .exe inside this top-level game folder (handles Retail\, Game\, Binaries\, etc.)
                    var primary = GameFolderScanner.Scan([gameDir], maxDepth: 4)
                        .Where(c => c.SuggestedRole == ExecutableRole.Unknown)
                        .Where(c => !IgnoredPathTokens.Any(t => c.ExecutablePath.Contains(t, StringComparison.OrdinalIgnoreCase)))
                        .OrderByDescending(c => GetFileSizeSafe(c.ExecutablePath))
                        .FirstOrDefault();

                    if (primary is null) continue;

                    var game = new Game { Title = folderName, NormalizedTitle = normalized };
                    var install = new GameInstallation
                    {
                        GameId = game.Id,
                        InstallPath = gameDir,
                        InstallationStatus = InstallationStatus.Installed,
                        LastVerifiedAtUtc = DateTimeOffset.UtcNow
                    };
                    var exe = new GameExecutable
                    {
                        GameId = game.Id,
                        GameInstallationId = install.Id,
                        ExecutablePath = primary.ExecutablePath,
                        ExecutableName = primary.ExecutableName,
                        ExecutableRole = ExecutableRole.Gameplay,
                        IsEnabled = true
                    };

                    db.Games.Add(game);
                    db.Installations.Add(install);
                    db.Executables.Add(exe);
                    existingTitles.Add(normalized);
                    added++;
                }
            }

            if (added > 0) await db.SaveChangesAsync();
            return Results.Ok(new { scannedRoots = roots.Count, added });
        });

        api.MapGet("/stats", async (GameDbContext db) =>
        {
            var games = await db.Games.AsNoTracking()
                .Select(g => new { g.Id, g.Title, TotalSeconds = g.Sessions.Sum(s => s.DurationSeconds), LastPlayed = g.Sessions.Max(s => (DateTimeOffset?)s.StartedAtUtc) })
                .ToListAsync();

            var sessions = await db.Sessions.AsNoTracking()
                .Select(s => new { s.StartedAtUtc, s.DurationSeconds })
                .ToListAsync();

            var totalSeconds = sessions.Sum(s => s.DurationSeconds);
            var avgSeconds = sessions.Count > 0 ? totalSeconds / sessions.Count : 0;

            var last7Days = Enumerable.Range(0, 7)
                .Select(i => DateOnly.FromDateTime(DateTime.Now.Date.AddDays(-(6 - i))))
                .Select(d => new
                {
                    date = d.ToString("yyyy-MM-dd"),
                    seconds = sessions.Where(s => DateOnly.FromDateTime(s.StartedAtUtc.ToLocalTime().DateTime) == d).Sum(s => s.DurationSeconds)
                })
                .ToList();

            var last12Months = Enumerable.Range(0, 12)
                .Select(i => DateTime.Now.AddMonths(-(11 - i)))
                .Select(m => new
                {
                    month = m.ToString("yyyy-MM"),
                    seconds = sessions.Where(s =>
                    {
                        var l = s.StartedAtUtc.ToLocalTime();
                        return l.Year == m.Year && l.Month == m.Month;
                    }).Sum(s => s.DurationSeconds)
                })
                .ToList();

            return Results.Ok(new
            {
                totalSeconds,
                totalGames = games.Count,
                totalSessions = sessions.Count,
                avgSeconds,
                mostPlayed = games.OrderByDescending(g => g.TotalSeconds).FirstOrDefault(g => g.TotalSeconds > 0),
                leastPlayed = games.OrderBy(g => g.TotalSeconds).FirstOrDefault(g => g.TotalSeconds > 0),
                recentlyPlayed = games.Where(g => g.LastPlayed.HasValue).OrderByDescending(g => g.LastPlayed).Take(5),
                last7Days,
                last12Months
            });
        });
    }

    private static long GetFileSizeSafe(string path)
    {
        try { return new FileInfo(path).Length; }
        catch { return 0; }
    }
}
