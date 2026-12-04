import type { EmuiDocument, PreviewThemeName } from './types';

export interface ThemePalette {
  window_bg: string;
  topbar_bg: string;
  surface: string;
  surface_alt: string;
  control_bg: string;
  control_hover: string;
  text: string;
  text_muted: string;
  text_disabled: string;
  accent: string;
  accent_hover: string;
  border: string;
  success: string;
  warning: string;
  danger: string;
}

export const PREVIEW_THEMES: Record<PreviewThemeName, ThemePalette> = {
  dark: {
    window_bg: '#181a20',
    topbar_bg: '#13151b',
    surface: '#20232c',
    surface_alt: '#262a35',
    control_bg: '#2a2e3a',
    control_hover: '#343948',
    text: '#e8ecf4',
    text_muted: '#9ba3b4',
    text_disabled: '#5e6576',
    accent: '#5b8cff',
    accent_hover: '#739eff',
    border: '#343a49',
    success: '#38c97a',
    warning: '#f0b429',
    danger: '#e55365',
  },
  light: {
    window_bg: '#f4f6fa',
    topbar_bg: '#e8ecf3',
    surface: '#ffffff',
    surface_alt: '#eef1f7',
    control_bg: '#e5e9f2',
    control_hover: '#d8deeb',
    text: '#1b202b',
    text_muted: '#576075',
    text_disabled: '#9aa3b5',
    accent: '#3b6ef5',
    accent_hover: '#2b5ce0',
    border: '#cfd6e4',
    success: '#1f9d5c',
    warning: '#c9880b',
    danger: '#d63a4c',
  },
  overlayer: {
    window_bg: '#13141f',
    topbar_bg: '#0e0f18',
    surface: '#1b1d2e',
    surface_alt: '#22253a',
    control_bg: '#272b44',
    control_hover: '#323757',
    text: '#eef0ff',
    text_muted: '#9ea5c8',
    text_disabled: '#5a6080',
    accent: '#8b7bff',
    accent_hover: '#a295ff',
    border: '#363b5e',
    success: '#46d39a',
    warning: '#f5be41',
    danger: '#f25f73',
  },
};

export function resolveColorToken(
  raw: unknown,
  themeName: PreviewThemeName,
  fallback?: string
): string {
  const palette = PREVIEW_THEMES[themeName];
  if (typeof raw !== 'string' || raw.length === 0) {
    return fallback ?? palette.text;
  }
  if (raw.startsWith('@color.')) {
    const key = raw.slice(7) as keyof ThemePalette;
    return palette[key] ?? fallback ?? palette.accent;
  }
  if (/^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/.test(raw)) {
    return raw;
  }
  return fallback ?? palette.text;
}

export function resolveText(
  doc: EmuiDocument | null,
  raw: unknown,
  lang: string
): string {
  if (typeof raw !== 'string') return '';
  if (raw.startsWith('@@')) return raw.slice(1);
  if (!raw.startsWith('@') || raw.startsWith('@color.')) return raw;
  const key = raw.slice(1);
  if (!doc) return raw;
  const activeLang = lang === 'auto' || !lang ? doc.defaultLang : lang;
  const table = doc.i18n.tables[activeLang];
  if (table && key in table) return table[key];
  const defTable = doc.i18n.tables[doc.defaultLang];
  if (defTable && key in defTable) return defTable[key];
  return raw;
}
