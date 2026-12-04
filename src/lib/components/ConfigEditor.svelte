<script lang="ts">
  import type { EditableConf } from '../confSerializer';
  import type { EmuiSchema, ResolvedConfig } from '../types';

  interface Props {
    schema: EmuiSchema | null;
    conf: EditableConf;
    resolved: ResolvedConfig | null;
    confPath: string | null;
    onChangeConf: (next: EditableConf) => void;
    onSaveConf: () => void;
  }

  let { schema, conf, resolved, confPath, onChangeConf, onSaveConf }: Props = $props();

  const OPT_SCOPE: Record<string, string> = {
    static_codegen: '빌드 타임',
    binary_layout: '빌드 타임',
    lazy_mount: '창별 힌트',
    unmount_on_close: '창별 힌트',
    object_pool: '창별 힌트',
    sub_canvas_per_window: '창별 힌트',
    event_driven_tick: 'Host 전역',
    shared_resources: 'Host 전역',
  };

  function setTri(section: 'controls' | 'systems' | 'optimize', key: string, val: boolean | null) {
    onChangeConf({
      ...conf,
      [section]: {
        ...conf[section],
        [key]: val,
      },
    });
  }

  function sourceLabel(src: string | undefined): string {
    switch (src) {
      case 'preset': return '프리셋';
      case 'config': return '직접 지정';
      case 'autodetect': return '자동 감지';
      case 'project': return 'csproj';
      default: return '미지정';
    }
  }
</script>

<div class="cfg-wrap">
  <div class="cfg-head">
    <div>
      <strong>emui.conf 피처 & 최적화 매니저</strong>
      <span class="path">{confPath ?? '(저장되지 않음 — 프로젝트 루트에 emui.conf로 저장)'}</span>
    </div>
    <button type="button" class="save-btn" onclick={onSaveConf}>emui.conf 저장</button>
  </div>

  <div class="cfg-scroll">
    <div class="top-cards">
      <div class="card">
        <div class="card-title">빌드 모드 ([emui].mode)</div>
        <div class="seg">
          <button
            type="button"
            class:active={conf.mode === 'hub-linked'}
            onclick={() => onChangeConf({ ...conf, mode: 'hub-linked' })}
          >hub-linked (표준)</button>
          <button
            type="button"
            class:active={conf.mode === 'source-embedded'}
            onclick={() => onChangeConf({ ...conf, mode: 'source-embedded' })}
          >source-embedded (LVGL)</button>
        </div>
        <label class="chk">
          <input
            type="checkbox"
            checked={conf.autoDetect}
            onchange={(e) => onChangeConf({ ...conf, autoDetect: (e.currentTarget as HTMLInputElement).checked })}
          />
          <span>auto_detect_from_emui (.emui 사용 위젯 자동 활성화)</span>
        </label>
      </div>

      <div class="card">
        <div class="card-title">프리셋 ([preset].use)</div>
        <div class="seg">
          {#each Object.keys(schema?.presets ?? { none: [], minimal: [], standard: [], rich: [], full: [] }) as p}
            <button
              type="button"
              class:active={conf.preset === p}
              onclick={() => onChangeConf({ ...conf, preset: p })}
            >{p}</button>
          {/each}
        </div>
        <div class="hint">
          기본값은 전체 비활성입니다. 프리셋을 적용한 뒤 아래 개별 항목에서 <strong>상속 / ON / OFF</strong>로 덮어쓸 수 있습니다.
        </div>
      </div>
    </div>

    <div class="feature-cols">
      <div class="card">
        <div class="card-title">위젯 피처 ([features.controls])</div>
        <div class="feat-list">
          {#each schema?.controls ?? [] as key}
            {@const eff = resolved?.controls[key]}
            {@const raw = conf.controls[key] ?? null}
            <div class="feat-row">
              <span class="dot" class:on={eff?.enabled}></span>
              <code class="feat-name">{key}</code>
              <span class="src-badge">{sourceLabel(eff?.source)}</span>
              <div class="tri">
                <button type="button" class:sel={raw === null} onclick={() => setTri('controls', key, null)}>상속</button>
                <button type="button" class:sel={raw === true} class:on-btn={raw === true} onclick={() => setTri('controls', key, true)}>ON</button>
                <button type="button" class:sel={raw === false} class:off-btn={raw === false} onclick={() => setTri('controls', key, false)}>OFF</button>
              </div>
            </div>
          {/each}
        </div>
      </div>

      <div class="card">
        <div class="card-title">시스템 피처 ([features.systems])</div>
        <div class="feat-list">
          {#each schema?.systems ?? [] as key}
            {@const eff = resolved?.systems[key]}
            {@const raw = conf.systems[key] ?? null}
            <div class="feat-row">
              <span class="dot" class:on={eff?.enabled}></span>
              <code class="feat-name">{key}</code>
              <span class="src-badge">{sourceLabel(eff?.source)}</span>
              <div class="tri">
                <button type="button" class:sel={raw === null} onclick={() => setTri('systems', key, null)}>상속</button>
                <button type="button" class:sel={raw === true} class:on-btn={raw === true} onclick={() => setTri('systems', key, true)}>ON</button>
                <button type="button" class:sel={raw === false} class:off-btn={raw === false} onclick={() => setTri('systems', key, false)}>OFF</button>
              </div>
            </div>
          {/each}
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">최적화 옵션 ([optimize])</div>
      <div class="opt-grid">
        {#each Object.keys(schema?.optimizeDefaults ?? {}) as key}
          {@const eff = resolved?.optimize[key]}
          {@const raw = conf.optimize[key] ?? null}
          {@const scope = OPT_SCOPE[key] ?? ''}
          {@const ignoredInHub = conf.mode === 'hub-linked' && scope === 'Host 전역'}
          <div class="feat-row" class:dim={ignoredInHub}>
            <span class="dot" class:on={eff?.enabled}></span>
            <code class="feat-name">{key}</code>
            <span class="scope-pill" class:global={scope === 'Host 전역'}>{scope}</span>
            <div class="tri">
              <button type="button" class:sel={raw === null} onclick={() => setTri('optimize', key, null)}>기본</button>
              <button type="button" class:sel={raw === true} class:on-btn={raw === true} onclick={() => setTri('optimize', key, true)}>ON</button>
              <button type="button" class:sel={raw === false} class:off-btn={raw === false} onclick={() => setTri('optimize', key, false)}>OFF</button>
            </div>
          </div>
        {/each}
      </div>
    </div>

    {#if resolved && resolved.defines.length > 0}
      <div class="card">
        <div class="card-title">생성되는 DefineConstants (source-embedded 전용)</div>
        <div class="defines">
          {#each resolved.defines as d}
            <code>{d}</code>
          {/each}
        </div>
      </div>
    {/if}
  </div>
</div>

<style>
  .cfg-wrap {
    display: flex;
    flex-direction: column;
    flex: 1;
    min-height: 0;
  }
  .cfg-head {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 8px 14px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
    font-size: 12.5px;
  }
  .path {
    margin-left: 10px;
    font-size: 11px;
    color: var(--studio-muted);
    font-family: var(--font-mono);
  }
  .save-btn {
    padding: 5px 12px;
    border-radius: 5px;
    border: none;
    background: var(--studio-accent);
    color: #fff;
    font-size: 12px;
    font-weight: 600;
    cursor: pointer;
  }
  .cfg-scroll {
    flex: 1;
    overflow-y: auto;
    padding: 14px;
    display: flex;
    flex-direction: column;
    gap: 12px;
  }
  .top-cards,
  .feature-cols {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 12px;
  }
  .card {
    background: var(--studio-surface-2);
    border: 1px solid var(--studio-border);
    border-radius: 8px;
    padding: 12px;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .card-title {
    font-size: 11.5px;
    font-weight: 700;
    color: var(--studio-muted);
    text-transform: uppercase;
    letter-spacing: 0.03em;
  }
  .seg {
    display: flex;
    border: 1px solid var(--studio-border);
    border-radius: 6px;
    overflow: hidden;
  }
  .seg button {
    flex: 1;
    padding: 6px 8px;
    border: none;
    background: var(--studio-surface-1);
    color: var(--studio-muted);
    font-size: 11.5px;
    font-weight: 600;
    cursor: pointer;
  }
  .seg button.active {
    background: var(--studio-accent);
    color: #fff;
  }
  .chk {
    display: flex;
    align-items: center;
    gap: 7px;
    font-size: 12px;
    color: var(--studio-text);
    cursor: pointer;
  }
  .hint {
    font-size: 11px;
    color: var(--studio-muted);
    line-height: 1.45;
  }
  .feat-list,
  .opt-grid {
    display: flex;
    flex-direction: column;
    gap: 5px;
  }
  .opt-grid {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 6px 14px;
  }
  .feat-row {
    display: flex;
    align-items: center;
    gap: 7px;
    padding: 4px 6px;
    border-radius: 5px;
    background: var(--studio-surface-1);
  }
  .feat-row.dim {
    opacity: 0.6;
  }
  .dot {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background: #4b5563;
    flex-shrink: 0;
  }
  .dot.on {
    background: #38c97a;
  }
  .feat-name {
    flex: 1;
    font-family: var(--font-mono);
    font-size: 11.5px;
  }
  .src-badge,
  .scope-pill {
    font-size: 10px;
    padding: 1px 6px;
    border-radius: 4px;
    background: var(--studio-surface-3);
    color: var(--studio-muted);
  }
  .scope-pill.global {
    background: rgba(240, 180, 41, 0.18);
    color: #f0b429;
  }
  .tri {
    display: flex;
    border: 1px solid var(--studio-border);
    border-radius: 4px;
    overflow: hidden;
  }
  .tri button {
    border: none;
    padding: 2px 6px;
    font-size: 10px;
    background: transparent;
    color: var(--studio-muted);
    cursor: pointer;
  }
  .tri button.sel {
    background: var(--studio-surface-3);
    color: #fff;
    font-weight: 700;
  }
  .tri button.on-btn {
    background: rgba(56, 201, 122, 0.25);
    color: #6ee7b7;
  }
  .tri button.off-btn {
    background: rgba(229, 83, 101, 0.28);
    color: #ff94a2;
  }
  .defines {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
  }
  .defines code {
    font-family: var(--font-mono);
    font-size: 11px;
    padding: 2px 7px;
    border-radius: 4px;
    background: var(--studio-surface-1);
    border: 1px solid var(--studio-border);
    color: #9ec0ff;
  }
</style>
