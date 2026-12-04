export interface EditableConf {
  mode: 'hub-linked' | 'source-embedded';
  autoDetect: boolean;
  preset: string;
  controls: Record<string, boolean | null>; // null = inherit from preset
  systems: Record<string, boolean | null>;
  optimize: Record<string, boolean | null>;
}

export function serializeConf(conf: EditableConf): string {
  const lines: string[] = [];
  lines.push('[emui]');
  lines.push('format = 1');
  lines.push(`mode = "${conf.mode}"`);
  lines.push(`auto_detect_from_emui = ${conf.autoDetect ? 'true' : 'false'}`);

  lines.push('');
  lines.push('[preset]');
  lines.push(`use = "${conf.preset}"`);

  const controlEntries = Object.entries(conf.controls).filter(([, v]) => v !== null);
  if (controlEntries.length > 0) {
    lines.push('');
    lines.push('[features.controls]');
    for (const [k, v] of controlEntries) {
      lines.push(`${k} = ${v ? 'true' : 'false'}`);
    }
  }

  const systemEntries = Object.entries(conf.systems).filter(([, v]) => v !== null);
  if (systemEntries.length > 0) {
    lines.push('');
    lines.push('[features.systems]');
    for (const [k, v] of systemEntries) {
      lines.push(`${k} = ${v ? 'true' : 'false'}`);
    }
  }

  const optEntries = Object.entries(conf.optimize).filter(([, v]) => v !== null);
  if (optEntries.length > 0) {
    lines.push('');
    lines.push('[optimize]');
    for (const [k, v] of optEntries) {
      lines.push(`${k} = ${v ? 'true' : 'false'}`);
    }
  }

  return lines.join('\n') + '\n';
}
