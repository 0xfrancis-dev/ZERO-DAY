/** Dark navy/black foundation, cyan accent, restrained green/amber/red status colours (PROJECT-VISION.md). */
export const colors = {
  bg: '#0A0F1C',
  surface: '#111827',
  surfaceAlt: '#16203A',
  border: '#1F2A44',
  text: '#E6EDF7',
  textMuted: '#93A1BC',
  cyan: '#22D3EE',
  cyanDim: '#0E7490',
  green: '#34D399',
  amber: '#FBBF24',
  red: '#F87171',
  onAccent: '#04121A',
} as const;

export const space = { xs: 4, sm: 8, md: 12, lg: 16, xl: 24, xxl: 32 } as const;

export const radius = { sm: 8, md: 12, lg: 16 } as const;

export const font = {
  mono: 'monospace',
  size: { xs: 12, sm: 14, md: 16, lg: 20, xl: 26 },
} as const;

/** Minimum comfortable touch target. */
export const TOUCH = 48;
