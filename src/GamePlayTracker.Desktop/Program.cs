using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GamePlayTracker.Api;
using GamePlayTracker.Core.Enums;
using GamePlayTracker.Data.Database;
using GamePlayTracker.Tracker.ProcessMonitor;
using GamePlayTracker.Tracker.SessionManager;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GamePlayTracker.Desktop;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var dbPath = DatabaseInitializer.GetDefaultDatabasePath();
        DatabaseInitializer.EnsureCreated(dbPath);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:5088");
        builder.Services.AddDbContext<GameDbContext>(opt => opt.UseSqlite($"Data Source={dbPath}"));

        var app = builder.Build();
        var publishedWebDist = Path.Combine(AppContext.BaseDirectory, "web", "dist");
        var devWebDist = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "web", "dist"));
        var webDist = Directory.Exists(publishedWebDist) ? publishedWebDist : devWebDist;
        if (Directory.Exists(webDist))
        {
            var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webDist);
            app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
            app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        }
        app.MapGamePlayTrackerApi();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            var stale = db.Sessions.Where(s => s.SessionStatus == SessionStatus.Active).ToList();
            if (SessionManager.RecoverStaleSessions(stale) > 0)
                db.SaveChanges();
        }

        _ = app.StartAsync();
        Application.Run(new TrayContext(app));
    }
}

sealed class TrayContext : ApplicationContext
{
    private readonly WebApplication _app;
    private readonly NotifyIcon _notifyIcon;
    private readonly CancellationTokenSource _cts = new();
    private readonly SessionManager _sessions = new();
    private bool _paused;

    public TrayContext(WebApplication app)
    {
        _app = app;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Dashboard", null, (_, _) =>
            Process.Start(new ProcessStartInfo("http://127.0.0.1:5088") { UseShellExecute = true }));
        var pauseItem = new ToolStripMenuItem("Pause Tracking");
        pauseItem.Click += (_, _) =>
        {
            _paused = !_paused;
            pauseItem.Text = _paused ? "Resume Tracking" : "Pause Tracking";
        };
        menu.Items.Add(pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "GamePlayTracker",
            ContextMenuStrip = menu,
            Visible = true
        };

        _ = Task.Run(() => MonitorLoopAsync(_cts.Token));
    }

    private async Task MonitorLoopAsync(CancellationToken ct)
    {
        // ponytail: 5s poll loop; switch to WMI/ETW events if lower latency is needed.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(ct))
        {
            if (_paused) continue;
            using var scope = _app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            var known = await db.Executables.AsNoTracking().Where(e => e.IsEnabled).ToListAsync(ct);
            if (known.Count == 0) continue;

            var completed = _sessions.Observe(ProcessEnumerator.Snapshot(), known, DateTimeOffset.UtcNow);
            if (completed.Count > 0)
            {
                foreach (var s in completed) db.Sessions.Update(s);
                await db.SaveChangesAsync(ct);
            }
        }
    }

    protected override void ExitThreadCore()
    {
        _cts.Cancel();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _app.StopAsync().GetAwaiter().GetResult();
        base.ExitThreadCore();
    }
}
