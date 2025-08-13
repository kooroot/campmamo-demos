"use client";

import { useEffect, useMemo, useState } from "react";

type Theme = "light" | "dark" | "system";

const THEME_KEY = "app-theme";

export default function ThemeToggle() {
  const [theme, setTheme] = useState<Theme>("system");

  useEffect(() => {
    const stored = (typeof window !== 'undefined' && localStorage.getItem(THEME_KEY)) as Theme | null;
    if (stored) setTheme(stored);
  }, []);

  useEffect(() => {
    if (typeof document === 'undefined') return;
    const root = document.documentElement;
    root.removeAttribute('data-theme');
    if (theme !== 'system') {
      root.setAttribute('data-theme', theme);
    }
    // When using system, recompute immediately based on media query to avoid brief mismatch
    if (theme === 'system') {
      const isDark = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
      // Toggle a helper attribute for debugging if needed
      root.setAttribute('data-theme-system', isDark ? 'dark' : 'light');
    } else {
      root.removeAttribute('data-theme-system');
    }
    try { localStorage.setItem(THEME_KEY, theme); } catch {}
  }, [theme]);

  const nextTheme = useMemo<Theme>(() => {
    if (theme === 'system') return 'light';
    if (theme === 'light') return 'dark';
    return 'system';
  }, [theme]);

  const label = useMemo(() => {
    if (theme === 'system') return 'System';
    if (theme === 'light') return 'Light';
    return 'Dark';
  }, [theme]);

  const icon = useMemo(() => {
    if (theme === 'dark') {
      return '🌙';
    }
    if (theme === 'light') {
      return '☀️';
    }
    return '🖥️';
  }, [theme]);

  return (
    <button
      onClick={() => setTheme(nextTheme)}
      aria-label={`Theme: ${label} (click to switch)`}
      title={`Theme: ${label} (click to switch)`}
      style={{
        position: 'fixed',
        top: 12,
        right: 12,
        zIndex: 60,
        width: 36,
        height: 36,
        borderRadius: 9999,
        display: 'inline-flex',
        alignItems: 'center',
        justifyContent: 'center',
        border: '1px solid var(--border, #d1d5db)',
        background: 'var(--table)',
        color: 'var(--foreground)',
        boxShadow: '0 2px 6px rgba(0,0,0,.08)'
      }}
    >
      <span style={{ fontSize: 16, lineHeight: 1 }}>{icon}</span>
    </button>
  );
}


