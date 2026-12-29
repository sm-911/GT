import { useEffect, useState, FormEvent } from 'react';

type GameItem = {
  id: string;
  title: string;
  releaseYear: number | null;
  genre: string | null;
  completionStatus: number;
  totalSeconds: number;
  sessionCount: number;
};

type Stats = {
  totalSeconds: number;
  totalGames: number;
  totalSessions: number;
  avgSeconds: number;
};

const COMPLETION_LABELS = ['Not Started', 'In Progress', 'Completed', '100% Completed'];

const fmt = (sec: number) => {
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  return h > 0 ? `${h}h ${m}m` : `${m}m`;
};

export default function App() {
  const [theme, setTheme] = useState<'amber' | 'cobalt'>('amber');
  const [games, setGames] = useState<GameItem[]>([]);
  const [stats, setStats] = useState<Stats | null>(null);
  const [title, setTitle] = useState('');
  const [apiOk, setApiOk] = useState<boolean | null>(null);

  const load = async () => {
    try {
      const [h, g, s] = await Promise.all([fetch('/api/health'), fetch('/api/games'), fetch('/api/stats')]);
      setApiOk(h.ok);
      if (g.ok) setGames(await g.json());
      if (s.ok) setStats(await s.json());
    } catch {
      setApiOk(false);
    }
  };

  useEffect(() => { load(); }, []);

  const addGame = async (e: FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    await fetch('/api/games', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title: title.trim() }),
    });
    setTitle('');
    await load();
  };

  const cycleCompletion = async (g: GameItem) => {
    const next = (g.completionStatus + 1) % 4;
    await fetch(`/api/games/${g.id}/completion`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ status: next }),
    });
    await load();
  };

  const toggleTheme = () => {
    const next = theme === 'amber' ? 'cobalt' : 'amber';
    setTheme(next);
    document.documentElement.setAttribute('data-theme', next);
  };

  return (
    <div style={{ display: 'flex', minHeight: '100vh' }}>
      <aside
        style={{
          width: 'var(--sidebar-width)',
          background: 'var(--bg-sidebar)',
          borderRight: '1px solid var(--border-subtle)',
          padding: 'var(--space-6) var(--space-4)',
          display: 'flex',
          flexDirection: 'column',
          justifyContent: 'space-between',
        }}
      >
        <div>
          <h2 style={{ margin: 0, fontSize: 16, fontWeight: 600 }}>
            GamePlay<span style={{ color: 'var(--accent-primary)' }}>Tracker</span>
          </h2>
          <p style={{ margin: 'var(--space-2) 0 0', fontSize: 12, color: 'var(--text-muted)' }}>
            API: {apiOk === null ? 'checking...' : apiOk ? 'online (loopback)' : 'offline'}
          </p>
        </div>
        <button
          onClick={toggleTheme}
          style={{
            height: 'var(--control-height)',
            borderRadius: 'var(--radius-control)',
            border: '1px solid var(--border-strong)',
            background: 'var(--surface-2)',
            color: 'var(--text-primary)',
            cursor: 'pointer',
            fontSize: 13,
          }}
        >
          Theme: {theme === 'amber' ? 'Dark (Amber)' : 'Dark (Cobalt)'}
        </button>
      </aside>

      <main style={{ flex: 1, padding: 'var(--page-margin)' }}>
        <h1 style={{ margin: '0 0 var(--space-2)', fontSize: 28, fontWeight: 600 }}>Library</h1>
        <p style={{ margin: '0 0 var(--space-6)', color: 'var(--text-secondary)' }}>
          {games.length} {games.length === 1 ? 'game' : 'games'} tracked locally
        </p>

        {stats && (
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(4, minmax(120px, 1fr))', gap: 'var(--grid-gutter)', marginBottom: 'var(--space-6)', maxWidth: 680 }}>
            {[
              ['Total Playtime', fmt(stats.totalSeconds)],
              ['Games', String(stats.totalGames)],
              ['Sessions', String(stats.totalSessions)],
              ['Avg Session', fmt(stats.avgSeconds)],
            ].map(([label, value]) => (
              <div key={label} style={{ background: 'var(--surface-1)', border: '1px solid var(--border-subtle)', borderRadius: 'var(--radius-panel)', padding: 'var(--space-4)' }}>
                <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>{label}</div>
                <div style={{ fontSize: 20, fontWeight: 600, marginTop: 'var(--space-1)' }}>{value}</div>
              </div>
            ))}
          </div>
        )}

        <form onSubmit={addGame} style={{ display: 'flex', gap: 'var(--space-3)', marginBottom: 'var(--space-6)', maxWidth: 480 }}>
          <input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="Add game title..."
            style={{
              flex: 1,
              height: 'var(--control-height)',
              padding: '0 var(--space-3)',
              borderRadius: 'var(--radius-control)',
              border: '1px solid var(--border-strong)',
              background: 'var(--surface-1)',
              color: 'var(--text-primary)',
            }}
          />
          <button
            type="submit"
            style={{
              height: 'var(--control-height)',
              padding: '0 var(--space-4)',
              borderRadius: 'var(--radius-control)',
              border: 'none',
              background: 'var(--accent-primary)',
              color: '#0D0F12',
              fontWeight: 600,
              cursor: 'pointer',
            }}
          >
            Add
          </button>
        </form>

        <section
          style={{
            background: 'var(--surface-1)',
            border: '1px solid var(--border-subtle)',
            borderRadius: 'var(--radius-panel)',
            overflow: 'hidden',
          }}
        >
          {games.length === 0 ? (
            <p style={{ margin: 0, padding: 'var(--space-6)', color: 'var(--text-muted)', fontSize: 13 }}>
              No games yet. Add one above once the loopback API is running.
            </p>
          ) : (
            games.map((g) => (
              <div
                key={g.id}
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  padding: 'var(--space-4) var(--space-5)',
                  borderBottom: '1px solid var(--border-subtle)',
                }}
              >
                <div>
                  <div style={{ fontWeight: 500 }}>{g.title}</div>
                  <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>
                    {fmt(g.totalSeconds)} · {g.sessionCount} sessions
                  </div>
                </div>
                <button
                  onClick={() => cycleCompletion(g)}
                  style={{
                    height: 28,
                    padding: '0 var(--space-3)',
                    borderRadius: 'var(--radius-tag)',
                    border: '1px solid var(--border-strong)',
                    background: 'var(--surface-2)',
                    color: 'var(--text-secondary)',
                    fontSize: 12,
                    cursor: 'pointer',
                  }}
                >
                  {COMPLETION_LABELS[g.completionStatus] ?? 'Not Started'}
                </button>
              </div>
            ))
          )}
        </section>
      </main>
    </div>
  );
}
