import type { EmuiDocument } from './types';

function escapeStr(s: string): string {
  let out = '"';
  for (let i = 0; i < s.length; i++) {
    const ch = s[i];
    if (ch === '\\') out += '\\\\';
    else if (ch === '"') out += '\\"';
    else if (ch === '\n') out += '\\n';
    else if (ch === '\t') out += '\\t';
    else if (ch === '\r') continue;
    else out += ch;
  }
  return out + '"';
}

function formatVal(v: unknown, preferFloat = false): string {
  if (typeof v === 'string') return escapeStr(v);
  if (typeof v === 'boolean') return v ? 'true' : 'false';
  if (typeof v === 'number') {
    if (!Number.isFinite(v)) return '0';
    if (preferFloat && Number.isInteger(v)) return `${v}.0`;
    return String(v);
  }
  if (Array.isArray(v)) {
    return `[${v.map((item) => formatVal(item)).join(', ')}]`;
  }
  return '""';
}

const FLOAT_KEYS = new Set(['min', 'max', 'step']);

/**
 * Serializes an EmuiDocument back into canonical TOML 1.0 subset (.emui),
 * strictly preserving the source order of [layout.*] and [widget.*] sections.
 */
export function serializeEmuiDocument(doc: EmuiDocument): string {
  const lines: string[] = [];

  // [meta]
  lines.push('[meta]');
  lines.push(`format = ${doc.format || 1}`);
  lines.push(`id = ${escapeStr(doc.docId || 'com.example.mod.settings')}`);
  if (doc.defaultLang) lines.push(`default_lang = ${escapeStr(doc.defaultLang)}`);
  if (doc.i18nDir) lines.push(`i18n_dir = ${escapeStr(doc.i18nDir)}`);

  // [window]
  lines.push('');
  lines.push('[window]');
  const windowKeyOrder = [
    'title',
    'size',
    'min_size',
    'max_size',
    'resizable',
    'scroll',
    'padding',
    'spacing',
    'bg',
  ];
  const emittedWin = new Set<string>();
  for (const k of windowKeyOrder) {
    if (k in doc.window && doc.window[k] !== undefined && doc.window[k] !== null) {
      lines.push(`${k} = ${formatVal(doc.window[k])}`);
      emittedWin.add(k);
    }
  }
  for (const [k, v] of Object.entries(doc.window)) {
    if (!emittedWin.has(k) && v !== undefined && v !== null) {
      lines.push(`${k} = ${formatVal(v)}`);
    }
  }

  // [layout.*] & [widget.*] in exact source order
  for (const node of doc.nodes) {
    lines.push('');
    lines.push(`[${node.kind}.${node.id}]`);
    const prefOrder = ['parent', 'type', 'order'];
    const emitted = new Set<string>();
    const isFloatSlider = node.type === 'slider' && !node.isIntegerValue;

    for (const k of prefOrder) {
      if (k in node.props && node.props[k] !== undefined && node.props[k] !== null) {
        if (k === 'order' && node.props[k] === 0) continue;
        lines.push(`${k} = ${formatVal(node.props[k])}`);
        emitted.add(k);
      }
    }
    for (const [k, v] of Object.entries(node.props)) {
      if (emitted.has(k) || v === undefined || v === null) continue;
      if (k === 'order' && v === 0) continue;
      const preferFloat = isFloatSlider && (FLOAT_KEYS.has(k) || k === 'default');
      lines.push(`${k} = ${formatVal(v, preferFloat)}`);
    }
  }

  // [i18n.<lang>]
  for (const lang of doc.i18n.languages) {
    const table = doc.i18n.tables[lang] ?? {};
    lines.push('');
    lines.push(`[i18n.${lang}]`);
    for (const [k, v] of Object.entries(table)) {
      lines.push(`${k} = ${escapeStr(v)}`);
    }
  }

  return lines.join('\n') + '\n';
}
