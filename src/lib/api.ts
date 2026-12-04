import { invoke } from '@tauri-apps/api/core';
import { open, save } from '@tauri-apps/plugin-dialog';
import type {
  EmuiSchema,
  FormatResponse,
  LintResponse,
  ProjectFiles,
  ResolvedConfig,
  SnippetResponse,
  StartupInfo,
} from './types';

export function isTauriRuntime(): boolean {
  return typeof window !== 'undefined' && '__TAURI_INTERNALS__' in window;
}

async function callCli<T>(command: string, payload?: Record<string, unknown>): Promise<T> {
  const payloadJson = payload ? JSON.stringify(payload) : '';
  const raw = await invoke<string>('cli_call', { command, payloadJson });
  const parsed = JSON.parse(raw);
  if (parsed && typeof parsed.error === 'string') {
    throw new Error(parsed.error);
  }
  return parsed as T;
}

export async function fetchSchema(): Promise<EmuiSchema> {
  return callCli<EmuiSchema>('schema');
}

export async function lintEmui(params: {
  emuiText: string;
  emuiPath?: string | null;
  confText?: string | null;
  confPath?: string | null;
  baselineText?: string | null;
}): Promise<LintResponse> {
  return callCli<LintResponse>('lint', params);
}

export async function formatEmui(emuiText: string, emuiPath?: string | null): Promise<FormatResponse> {
  return callCli<FormatResponse>('format', { emuiText, emuiPath: emuiPath ?? undefined });
}

export async function generateSnippet(params: {
  emuiText: string;
  emuiPath?: string | null;
  relativePath?: string;
  namespace?: string;
  className?: string;
  modId?: string;
}): Promise<SnippetResponse> {
  return callCli<SnippetResponse>('snippet', params);
}

export async function resolveConfig(params: {
  confText: string | null;
  confPath?: string | null;
  emuiText?: string;
  emuiPath?: string | null;
}): Promise<{ config: ResolvedConfig; diagnostics: LintResponse['diagnostics']; hasErrors: boolean }> {
  return callCli('resolve-config', params);
}

export async function readTextFile(path: string): Promise<string> {
  return invoke<string>('read_text_file', { path });
}

export async function writeTextFile(path: string, content: string): Promise<void> {
  return invoke<void>('write_text_file', { path, content });
}

export async function scanProjectDir(dir: string): Promise<ProjectFiles> {
  return invoke<ProjectFiles>('scan_project_dir', { dir });
}

export async function detectGamePath(): Promise<string | null> {
  return invoke<string | null>('detect_game_path');
}

export async function pushHotReload(gamePath: string, modId: string, content: string): Promise<string> {
  return invoke<string>('push_hot_reload', { gamePath, modId, content });
}

export async function getStartupInfo(): Promise<StartupInfo> {
  return invoke<StartupInfo>('get_startup_info');
}

export async function pickEmuiFile(): Promise<string | null> {
  const res = await open({
    multiple: false,
    filters: [{ name: 'EMUI Layout', extensions: ['emui'] }],
  });
  return typeof res === 'string' ? res : null;
}

export async function pickConfFile(): Promise<string | null> {
  const res = await open({
    multiple: false,
    filters: [{ name: 'EMUI Config', extensions: ['conf'] }],
  });
  return typeof res === 'string' ? res : null;
}

export async function pickDirectory(title: string): Promise<string | null> {
  const res = await open({
    directory: true,
    multiple: false,
    title,
  });
  return typeof res === 'string' ? res : null;
}

export async function saveEmuiDialog(defaultPath?: string | null): Promise<string | null> {
  const res = await save({
    defaultPath: defaultPath ?? 'settings.emui',
    filters: [{ name: 'EMUI Layout', extensions: ['emui'] }],
  });
  return typeof res === 'string' ? res : null;
}
