<script lang="ts">
  import type { CompatResult, EmuiDiagnostic } from '../types';

  interface Props {
    diagnostics: EmuiDiagnostic[];
    compat: CompatResult | null;
    gamePath: string;
    hotReloadModId: string;
    autoPushOnSave: boolean;
    hotReloadStatus: string;
    onPickGamePath: () => void;
    onUpdateHotReload: (patch: { gamePath?: string; modId?: string; autoPush?: boolean }) => void;
    onPushNow: () => void;
    onResetBaseline: () => void;
    onJumpDiagnostic: (d: EmuiDiagnostic) => void;
  }

  let {
    diagnostics,
    compat,
    gamePath,
    hotReloadModId,
    autoPushOnSave,
    hotReloadStatus,
    onPickGamePath,
    onUpdateHotReload,
    onPushNow,
    onResetBaseline,
    onJumpDiagnostic,
  }: Props = $props();

  let activeTab = $state<'diag' | 'hotreload'>('diag');

  let errCount = $derived(diagnostics.filter((d) => d.severity === 'error').length);
  let warnCount = $derived(diagnostics.filter((d) => d.severity === 'warning').length);
  let infoCount = $derived(diagnostics.filter((d) => d.severity === 'info').length);
</script>

<div class="bottom-bar">
  <div class="bottom-tabs">
    <button type="button" class:active={activeTab === 'diag'} onclick={() => (activeTab = 'diag')}>
      진단 (EMUI.Format)
      {#if errCount > 0}<span class="pill err">{errCount}</span>{/if}
      {#if warnCount > 0}<span class="pill warn">{warnCount}</span>{/if}
      {#if infoCount > 0}<span class="pill info">{infoCount}</span>{/if}
    </button>
    <button type="button" class:active={activeTab === 'hotreload'} onclick={() => (activeTab = 'hotreload')}>
      인게임 핫리로드 브리지
      {#if compat}
        <span class="pill" class:ok={compat.compatible} class:warn={!compat.compatible}>
          {compat.compatible ? '호환' : '리빌드 필요'}
        </span>
      {/if}
    </button>
    <span class="spacer"></span>
    {#if hotReloadStatus}
      <span class="status-msg">{hotReloadStatus}</span>
    {/if}
  </div>

  <div class="bottom-body">
    {#if activeTab === 'diag'}
      {#if diagnostics.length === 0}
        <div class="clean">진단 없음 — EMUI.Format 검증을 완벽히 통과했습니다.</div>
      {:else}
        <div class="diag-list">
          {#each diagnostics as d, idx (idx)}
            <button type="button" class="diag-row" onclick={() => onJumpDiagnostic(d)}>
              <span class="sev" class:err={d.severity === 'error'} class:warn={d.severity === 'warning'} class:info={d.severity === 'info'}>
                {d.code}
              </span>
              <span class="msg">{d.message}</span>
              <span class="loc">{d.file ? d.file.split(/[\\/]/).pop() : ''}{d.line > 0 ? `:${d.line}:${d.column}` : ''}</span>
            </button>
          {/each}
        </div>
      {/if}
    {:else}
      <div class="hr-grid">
        <div class="hr-field">
          <span>ADOFAI 게임 경로</span>
          <div class="hr-row">
            <input
              type="text"
              placeholder="A Dance of Fire and Ice 설치 폴더"
              value={gamePath}
              onchange={(e) => onUpdateHotReload({ gamePath: (e.currentTarget as HTMLInputElement).value.trim() })}
            />
            <button type="button" onclick={onPickGamePath}>찾아보기</button>
          </div>
        </div>
        <div class="hr-field">
          <span>대상 ModId (`UserData/EMUI/HotReload/&lt;ModId&gt;.emui`)</span>
          <div class="hr-row">
            <input
              type="text"
              value={hotReloadModId}
              onchange={(e) => onUpdateHotReload({ modId: (e.currentTarget as HTMLInputElement).value.trim() })}
            />
            <button type="button" class="primary" onclick={onPushNow}>지금 전송</button>
            <button type="button" title="현재 문서를 핫리로드 기준선으로 재설정" onclick={onResetBaseline}>기준선 갱신</button>
          </div>
        </div>
        <div class="hr-footer">
          <label class="chk">
            <input
              type="checkbox"
              checked={autoPushOnSave}
              onchange={(e) => onUpdateHotReload({ autoPush: (e.currentTarget as HTMLInputElement).checked })}
            />
            <span>저장(Ctrl+S) 시 자동으로 ADOFAI HotReload 폴더에 전송</span>
          </label>
          {#if compat && !compat.compatible}
            <span class="compat-warn">⚠ {compat.reason} → 리빌드 필요</span>
          {/if}
        </div>
      </div>
    {/if}
  </div>
</div>

<style>
  .bottom-bar {
    height: 155px;
    display: flex;
    flex-direction: column;
    border-top: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    flex-shrink: 0;
  }
  .bottom-tabs {
    display: flex;
    align-items: center;
    gap: 2px;
    padding: 0 8px;
    height: 30px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
  }
  .bottom-tabs button {
    display: flex;
    align-items: center;
    gap: 6px;
    height: 100%;
    padding: 0 10px;
    border: none;
    border-bottom: 2px solid transparent;
    background: transparent;
    color: var(--studio-muted);
    font-size: 11.5px;
    font-weight: 600;
    cursor: pointer;
  }
  .bottom-tabs button.active {
    color: var(--studio-text);
    border-bottom-color: var(--studio-accent);
  }
  .pill {
    font-size: 10px;
    padding: 0 5px;
    border-radius: 999px;
    font-weight: 700;
  }
  .pill.err { background: rgba(229, 83, 101, 0.25); color: #ff8a98; }
  .pill.warn { background: rgba(240, 180, 41, 0.22); color: #f6c453; }
  .pill.info { background: rgba(91, 140, 255, 0.22); color: #9ec0ff; }
  .pill.ok { background: rgba(56, 201, 122, 0.22); color: #6ee7b7; }
  .spacer { flex: 1; }
  .status-msg {
    font-size: 11px;
    color: #6ee7b7;
    padding-right: 6px;
  }
  .bottom-body {
    flex: 1;
    overflow-y: auto;
    padding: 6px 10px;
  }
  .clean {
    color: #6ee7b7;
    font-size: 12px;
    padding: 10px 4px;
  }
  .diag-list {
    display: flex;
    flex-direction: column;
    gap: 2px;
  }
  .diag-row {
    display: flex;
    align-items: center;
    gap: 8px;
    width: 100%;
    padding: 4px 6px;
    border: none;
    border-radius: 4px;
    background: transparent;
    color: var(--studio-text);
    font-size: 12px;
    text-align: left;
    cursor: pointer;
  }
  .diag-row:hover {
    background: var(--studio-hover);
  }
  .sev {
    font-family: var(--font-mono);
    font-size: 11px;
    font-weight: 700;
    padding: 1px 5px;
    border-radius: 3px;
  }
  .sev.err { background: rgba(229, 83, 101, 0.25); color: #ff8a98; }
  .sev.warn { background: rgba(240, 180, 41, 0.2); color: #f6c453; }
  .sev.info { background: rgba(91, 140, 255, 0.2); color: #9ec0ff; }
  .msg { flex: 1; }
  .loc {
    font-family: var(--font-mono);
    font-size: 11px;
    color: var(--studio-muted);
  }
  .hr-grid {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 8px 14px;
    padding: 4px 2px;
  }
  .hr-field {
    display: flex;
    flex-direction: column;
    gap: 4px;
    font-size: 11px;
    color: var(--studio-muted);
  }
  .hr-row {
    display: flex;
    gap: 6px;
  }
  .hr-row input {
    flex: 1;
    padding: 4px 8px;
    border-radius: 4px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-2);
    color: var(--studio-text);
    font-size: 12px;
    font-family: var(--font-mono);
  }
  .hr-row button {
    padding: 4px 9px;
    border-radius: 4px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-3);
    color: var(--studio-text);
    font-size: 11.5px;
    cursor: pointer;
  }
  .hr-row button.primary {
    border: none;
    background: var(--studio-accent);
    color: #fff;
    font-weight: 600;
  }
  .hr-footer {
    grid-column: 1 / -1;
    display: flex;
    align-items: center;
    justify-content: space-between;
    font-size: 11.5px;
  }
  .chk {
    display: flex;
    align-items: center;
    gap: 6px;
    color: var(--studio-text);
    cursor: pointer;
  }
  .compat-warn {
    color: #f6c453;
    font-weight: 600;
  }
</style>
