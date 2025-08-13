import { NextResponse } from 'next/server';
import { getSpeedTests } from '../../../../lib/database';

// Leaderboard API: GET /api/speed-test/leaderboard
// Query params:
// - by: 'location' | 'address' (default 'location')
// - metric: 'download' | 'upload' | 'ping' (default 'download')
// - periodDays: number (default 30)
// - limit: number (default 20, max 100)
// - minSamples: number (default 3)

export async function GET(request: Request) {
  try {
    const { searchParams } = new URL(request.url);

    const by = searchParams.get('by') === 'address' ? 'address' : 'location';
    const metric = (['download', 'upload', 'ping'].includes(searchParams.get('metric') || '')
      ? (searchParams.get('metric') as 'download' | 'upload' | 'ping')
      : 'download');
    const periodDays = Math.max(1, parseInt(searchParams.get('periodDays') || '30', 10));
    const limit = Math.min(100, Math.max(1, parseInt(searchParams.get('limit') || '20', 10)));
    const minSamples = Math.max(1, parseInt(searchParams.get('minSamples') || '3', 10));

    const sinceDateISO = new Date(Date.now() - periodDays * 24 * 60 * 60 * 1000).toISOString();

    const where = 'WHERE timestamp >= ?';
    const rows = await getSpeedTests(where, [sinceDateISO]);

    type Acc = Record<string, { count: number; sumDown: number; sumUp: number; sumPing: number; maxDown: number; maxUp: number; minPing: number }>;
    const acc: Acc = {};
    for (const r of rows) {
      const key = (by === 'address' ? r.address : r.location) || 'Unknown';
      if (!acc[key]) acc[key] = { count: 0, sumDown: 0, sumUp: 0, sumPing: 0, maxDown: 0, maxUp: 0, minPing: Number.POSITIVE_INFINITY };
      const a = acc[key];
      a.count += 1;
      a.sumDown += r.download_speed;
      a.sumUp += r.upload_speed;
      a.sumPing += r.ping;
      if (r.download_speed > a.maxDown) a.maxDown = r.download_speed;
      if (r.upload_speed > a.maxUp) a.maxUp = r.upload_speed;
      if (r.ping < a.minPing) a.minPing = r.ping;
    }

    const items = Object.entries(acc)
      .map(([key, a]) => ({
        key,
        samples: a.count,
        avg_download: a.sumDown / a.count,
        avg_upload: a.sumUp / a.count,
        avg_ping: a.sumPing / a.count,
        best_download: a.maxDown,
        best_upload: a.maxUp,
        best_ping: a.minPing
      }))
      .filter(i => i.samples >= minSamples)
      .sort((x, y) => {
        if (metric === 'ping') return x.avg_ping - y.avg_ping; // lower is better
        if (metric === 'upload') return y.avg_upload - x.avg_upload;
        return y.avg_download - x.avg_download;
      })
      .slice(0, limit);

    return NextResponse.json({ results: items });
  } catch (error) {
    console.error('Error building leaderboard:', error);
    return NextResponse.json({ error: 'Failed to build leaderboard' }, { status: 500 });
  }
}


