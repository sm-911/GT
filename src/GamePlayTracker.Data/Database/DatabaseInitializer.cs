using Microsoft.EntityFrameworkCore;

namespace GamePlayTracker.Data.Database;

public static class DatabaseInitializer
{
    public static string GetDefaultDatabasePath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "GamePlayTracker", "Database", "gameplay.db");
    }

    public static void EnsureCreated(string? databasePath = null)
    {
        var dbPath = databasePath ?? GetDefaultDatabasePath();
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var options = new DbContextOptionsBuilder<GameDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        using var db = new GameDbContext(options);
        db.Database.EnsureCreated();
    }
}
