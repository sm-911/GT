using GamePlayTracker.Core.Enums;
using GamePlayTracker.Core.Models;
using GamePlayTracker.Data.Database;
using GamePlayTracker.Tracker.GameDetection;
using GamePlayTracker.Tracker.ProcessMonitor;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GamePlayTracker.Api;

public sealed record CreateGameRequest(string Title, int? ReleaseYear = null, string? Genre = null);
public sealed record UpdateCompletionRequest(CompletionStatus Status);
public sealed record ScanRequest(string[] Roots, int MaxDepth = 3);

public static class ApiEndpoints
{
    public static void MapGamePlayTrackerApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok", utcNow = DateTimeOffset.UtcNow }));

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
            await db.SaveChangesAsync();
            return Results.Created($"/api/games/{game.Id}", new { game.Id, game.Title, game.CompletionStatus });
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
}
