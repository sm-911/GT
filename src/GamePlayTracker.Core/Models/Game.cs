using GamePlayTracker.Core.Enums;

namespace GamePlayTracker.Core.Models;

public sealed class Game
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string NormalizedTitle { get; set; } = string.Empty;
    public string? CoverImagePath { get; set; }
    public string? BackgroundImagePath { get; set; }
    public int? ReleaseYear { get; set; }
    public string? Genre { get; set; }
    public string? Developer { get; set; }
    public string? Publisher { get; set; }
    public string? Description { get; set; }
    public CompletionStatus CompletionStatus { get; set; } = CompletionStatus.NotStarted;
    public string? UserNotes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<GameInstallation> Installations { get; set; } = [];
    public ICollection<GameExecutable> Executables { get; set; } = [];
    public ICollection<GameSession> Sessions { get; set; } = [];
}
