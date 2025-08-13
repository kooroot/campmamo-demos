"use client";

import { useCallback, useEffect, useMemo, useState } from 'react';

type LeaderboardItem = {
  key: string;
  samples: number;
  avg_download: number;
  avg_upload: number;
  avg_ping: number;
  best_download: number;
  best_upload: number;
  best_ping: number;
};

export default function LeaderboardSection() {
  const [items, setItems] = useState<LeaderboardItem[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [by, setBy] = useState<'location' | 'address'>('location');
  const [metric, setMetric] = useState<'download' | 'upload' | 'ping'>('download');
  const [periodDays, setPeriodDays] = useState(30);
  const [limit, setLimit] = useState(20);
  const [minSamples, setMinSamples] = useState(3);

  const query = useMemo(() => {
    const p = new URLSearchParams();
    p.set('by', by);
    p.set('metric', metric);
    p.set('periodDays', String(periodDays));
    p.set('limit', String(limit));
    p.set('minSamples', String(minSamples));
    return p.toString();
  }, [by, metric, periodDays, limit, minSamples]);

  const fetchLeaderboard = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      setItems([]);
      const res = await fetch(`/api/speed-test/leaderboard?${query}`);
      const text = await res.text();
      const data = text ? JSON.parse(text) : { results: [] };
      if (!res.ok) throw new Error(data.error || 'Failed to load leaderboard');
      setItems(data.results as LeaderboardItem[]);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unknown error');
    } finally {
      setIsLoading(false);
    }
  }, [query]);

  useEffect(() => {
    fetchLeaderboard();
  }, [fetchLeaderboard]);

  return (
    <section className="leaderboard-section" aria-labelledby="leaderboard-title">
      <h2 id="leaderboard-title" className="leaderboard-title">Leaderboard</h2>

      <div className="card leaderboard-controls">
        <div className="leaderboard-controls-row">
          <label className="control">
            <span>Group by</span>
            <select className="select-field" value={by} onChange={e => setBy(e.target.value as 'location' | 'address')}>
              <option value="location">Location</option>
              <option value="address">Address</option>
            </select>
          </label>

          <label className="control">
            <span>Metric</span>
            <select className="select-field" value={metric} onChange={e => setMetric(e.target.value as 'download' | 'upload' | 'ping')}>
              <option value="download">Download</option>
              <option value="upload">Upload</option>
              <option value="ping">Ping</option>
            </select>
          </label>

          <label className="control">
            <span>Period</span>
            <select className="select-field" value={periodDays} onChange={e => setPeriodDays(parseInt(e.target.value))}>
              <option value={7}>7d</option>
              <option value={30}>30d</option>
              <option value={90}>90d</option>
            </select>
          </label>

          <label className="control">
            <span>Min samples</span>
            <select className="select-field" value={minSamples} onChange={e => setMinSamples(parseInt(e.target.value))}>
              <option value={1}>1</option>
              <option value={3}>3</option>
              <option value={5}>5</option>
            </select>
          </label>

          <label className="control">
            <span>Rows</span>
            <select className="select-field" value={limit} onChange={e => setLimit(parseInt(e.target.value))}>
              <option value={10}>10</option>
              <option value={20}>20</option>
              <option value={50}>50</option>
            </select>
          </label>

          <button className="btn btn-primary" onClick={fetchLeaderboard} disabled={isLoading}>
            {isLoading ? 'Loading…' : 'Refresh'}
          </button>
        </div>
      </div>

      {error && (
        <div className="past-results-error">{error}</div>
      )}

      <div className="table-container">
        <table className="results-table">
          <thead>
            <tr>
              <th>#</th>
              <th>{by === 'location' ? 'Location' : 'Address'}</th>
              <th>Avg Download</th>
              <th>Avg Upload</th>
              <th>Avg Ping</th>
              <th>Best Download</th>
              <th>Best Upload</th>
              <th>Best Ping</th>
              <th>Samples</th>
            </tr>
          </thead>
          <tbody>
            {items.map((it, idx) => (
              <tr key={it.key}>
                <td>{idx + 1}</td>
                <td>{it.key}</td>
                <td>{it.avg_download.toFixed(2)}</td>
                <td>{it.avg_upload.toFixed(2)}</td>
                <td>{it.avg_ping.toFixed(1)}</td>
                <td>{it.best_download.toFixed(2)}</td>
                <td>{it.best_upload.toFixed(2)}</td>
                <td>{it.best_ping.toFixed(1)}</td>
                <td>{it.samples}</td>
              </tr>
            ))}
            {items.length === 0 && !isLoading && (
              <tr>
                <td colSpan={9} style={{ textAlign: 'center' }}>No data</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}


