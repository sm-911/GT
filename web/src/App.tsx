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

const inputStyle = {
  height: 'var(--control-height)',
  padding: '0 var(--space-3)',
  borderRadius: 'var(--radius-control)',
  border: '1px solid var(--border-strong)',
  background: 'var(--surface-2)',
  color: 'var(--text-primary)',
};

export default function App() {
  const [theme, setTheme] = useState<'amber' | 'cobalt'>('amber');
  const [games, setGames] = useState<GameItem[]>([]);
  const [stats, setStats] = useState<Stats | null>(null);
  const [title, setTitle] = useState('');
  const [exePath, setExePath] = useState('');
  const [apiOk, setApiOk] = useState<boolean | null>(null);
  const [scanMsg, setScanMsg] = useState('');
  const [editing, setEditing] = useState<GameItem | null>(null);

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

  const browseExe = async () => {
    try {
      const res = await fetch('/api/browse-exe');
      const data = await res.json();
      if (data.path) {
        setExePath(data.path);
        if (!title.trim()) {
          const name = data.path.split(/[\\/]/).pop()?.replace(/\.exe$/i, '') ?? '';
          setTitle(name);
        }
      }
    } catch {
      // ignore if dialog cancelled or unsupported
    }
  };

  const addGame = async (e: FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;
    await fetch('/api/games', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title: title.trim(), executablePath: exePath || null }),
    });
    setTitle('');
    setExePath('');
    await load();
  };

  const autoDetect = async () => {
    setScanMsg('Scanning drives...');
    try {
      const res = await fetch('/api/scan/auto', { method: 'POST' });
      const data = await res.json();
      setScanMsg(`Scanned ${data.scannedRoots} folders · Added ${data.added} new games`);
      await load();
    } catch {
      setScanMsg('Scan failed');
    }
  };

  const saveEdit = async (e: FormEvent) => {
    e.preventDefault();
    if (!editing || !editing.title.trim()) return;
    await fetch(`/api/games/${editing.id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        title: editing.title,
        genre: editing.genre,
        releaseYear: editing.releaseYear,
        completionStatus: editing.completionStatus,
      }),
    });
    setEditing(null);
    await load();
  };

  const deleteGame = async (id: string) => {
    await fetch(`/api/games/${id}`, { method: 'DELETE' });
    setEditing(null);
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
            {apiOk === null ? 'Connecting...' : apiOk ? 'Tracker active' : 'Tracker offline'}
          </p>
        </div>
        <button onClick={toggleTheme} style={{ ...inputStyle, cursor: 'pointer', fontSize: 13 }}>
          Theme: {theme === 'amber' ? 'Dark (Amber)' : 'Dark (Cobalt)'}
        </button>
      </aside>

      <main style={{ flex: 1, padding: 'var(--page-margin)' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-4)' }}>
          <div>
            <h1 style={{ margin: '0 0 var(--space-1)', fontSize: 28, fontWeight: 600 }}>Library</h1>
            <p style={{ margin: 0, color: 'var(--text-secondary)', fontSize: 13 }}>
              {games.length} {games.length === 1 ? 'game' : 'games'} tracked locally
              {scanMsg ? ` · ${scanMsg}` : ''}
            </p>
          </div>
          <button
            onClick={autoDetect}
            style={{
              ...inputStyle,
              background: 'var(--surface-2)',
              cursor: 'pointer',
              fontWeight: 500,
              fontSize: 13,
            }}
          >
            Auto-Detect Games
          </button>
        </div>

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

        <form onSubmit={addGame} style={{ display: 'flex', flexWrap: 'wrap', gap: 'var(--space-3)', marginBottom: 'var(--space-6)', maxWidth: 680 }}>
          <input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="Add game title manually..."
            style={{ ...inputStyle, flex: 1, minWidth: 220, background: 'var(--surface-1)' }}
          />
          <button
            type="button"
            onClick={browseExe}
            style={{ ...inputStyle, cursor: 'pointer', fontSize: 13 }}
            title={exePath || 'Browse for game .exe'}
          >
            {exePath ? 'EXE Selected' : 'Browse .exe'}
          </button>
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

        {editing && (
          <form
            onSubmit={saveEdit}
            style={{
              background: 'var(--surface-2)',
              border: '1px solid var(--border-strong)',
              borderRadius: 'var(--radius-panel)',
              padding: 'var(--space-4)',
              marginBottom: 'var(--space-6)',
              display: 'flex',
              flexWrap: 'wrap',
              gap: 'var(--space-3)',
              alignItems: 'center',
            }}
          >
            <input value={editing.title} onChange={(e) => setEditing({ ...editing, title: e.target.value })} placeholder="Title" style={inputStyle} />
            <input value={editing.genre ?? ''} onChange={(e) => setEditing({ ...editing, genre: e.target.value })} placeholder="Genre" style={inputStyle} />
            <input
              type="number"
              value={editing.releaseYear ?? ''}
              onChange={(e) => setEditing({ ...editing, releaseYear: e.target.value ? Number(e.target.value) : null })}
              placeholder="Year"
              style={{ ...inputStyle, width: 96 }}
            />
            <select
              value={editing.completionStatus}
              onChange={(e) => setEditing({ ...editing, completionStatus: Number(e.target.value) })}
              style={inputStyle}
            >
              {COMPLETION_LABELS.map((l, i) => <option key={l} value={i}>{l}</option>)}
            </select>
            <button type="submit" style={{ ...inputStyle, border: 'none', background: 'var(--accent-primary)', color: '#0D0F12', fontWeight: 600, cursor: 'pointer' }}>Save</button>
            <button type="button" onClick={() => setEditing(null)} style={{ ...inputStyle, cursor: 'pointer' }}>Cancel</button>
            <button type="button" onClick={() => deleteGame(editing.id)} style={{ ...inputStyle, borderColor: 'var(--status-danger)', color: 'var(--status-danger)', cursor: 'pointer' }}>Delete</button>
          </form>
        )}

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
              No games yet. Click <strong>Auto-Detect Games</strong> or add one above.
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
                  <div style={{ fontWeight: 500 }}>
                    {g.title} {g.releaseYear ? <span style={{ color: 'var(--text-muted)', fontWeight: 400 }}>({g.releaseYear})</span> : null}
                  </div>
                  <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>
                    {g.genre ? `${g.genre} · ` : ''}{fmt(g.totalSeconds)} · {g.sessionCount} sessions
                  </div>
                </div>
                <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
                  <button
                    onClick={() => setEditing(g)}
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
                    Edit
                  </button>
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
              </div>
            ))
          )}
        </section>
      </main>
    </div>
  );
}
