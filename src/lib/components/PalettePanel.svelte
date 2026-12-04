<script lang="ts">
  import type { EmuiSchema, ResolvedConfig } from '../types';

  interface Props {
    schema: EmuiSchema | null;
    config: ResolvedConfig | null;
    onAdd: (kind: 'layout' | 'widget', type: string) => void;
    onEnableFeature: (feature: string) => void;
  }

  let { schema, config, onAdd, onEnableFeature }: Props = $props();

  const LAYOUT_LABELS: Record<string, string> = {
    row: 'Row (가로)',
    column: 'Column (세로)',
    grid: 'Grid (격자)',
    scroll: 'Scroll (스크롤)',
  };

  const WIDGET_LABELS: Record<string, string> = {
    label: 'Label',
    button: 'Button',
    toggle: 'Toggle',
    slider: 'Slider',
    input_field: 'InputField',
    dropdown: 'Dropdown',
    multi_dropdown: 'MultiDropdown',
    segmented: 'Segmented',
    color_picker: 'ColorPicker',
    virtual_list: 'VirtualList',
    separator: 'Separator',
    card: 'Card',
  };

  function isControlEnabled(flag: string | null): boolean {
    if (!flag || !config) return true;
    return config.controls[flag]?.enabled ?? false;
  }

  function isExplicitDisabled(flag: string | null): boolean {
    if (!flag || !config) return false;
    const f = config.controls[flag];
    return Boolean(f && !f.enabled && f.explicit);
  }

  function handleDragStart(e: DragEvent, kind: 'layout' | 'widget', type: string) {
    e.dataTransfer?.setData('application/emui-palette', JSON.stringify({ kind, type }));
    if (e.dataTransfer) e.dataTransfer.effectAllowed = 'copy';
  }
</script>

<div class="panel-section palette">
  <div class="panel-header">
    <span>팔레트 (클릭 또는 드래그)</span>
  </div>

  <div class="palette-scroll">
    <div class="group-title">레이아웃 (항상 포함)</div>
    <div class="grid">
      {#each schema?.layoutTypes ?? [] as item (item.name)}
        <button
          type="button"
          class="pal-btn"
          draggable="true"
          ondragstart={(e) => handleDragStart(e, 'layout', item.name)}
          onclick={() => onAdd('layout', item.name)}
          title="클릭하거나 캔버스에 드래그해 {item.name} 추가"
        >
          <span class="dot dot-layout"></span>
          <span class="pal-name">{LAYOUT_LABELS[item.name] ?? item.name}</span>
        </button>
      {/each}
    </div>

    <div class="group-title">위젯 (emui.conf 연동)</div>
    <div class="grid">
      {#each schema?.widgetTypes ?? [] as item (item.name)}
        {@const enabled = isControlEnabled(item.featureFlag)}
        {@const explicitOff = isExplicitDisabled(item.featureFlag)}
        <div class="pal-wrap">
          <button
            type="button"
            class="pal-btn"
            class:disabled-feature={!enabled}
            draggable="true"
            ondragstart={(e) => handleDragStart(e, 'widget', item.name)}
            onclick={() => onAdd('widget', item.name)}
            title={enabled
              ? `${item.name} 추가 (활성)`
              : explicitOff
                ? `${item.name} (emui.conf에서 명시적 비활성 — 추가 시 EMUI003)`
                : `${item.name} (비활성 — auto_detect 시 자동 활성화)`}
          >
            <span
              class="dot"
              class:dot-on={enabled}
              class:dot-off={!enabled && !explicitOff}
              class:dot-blocked={explicitOff}
            ></span>
            <span class="pal-name">{WIDGET_LABELS[item.name] ?? item.name}</span>
          </button>
          {#if !enabled && item.featureFlag}
            <button
              type="button"
              class="enable-mini"
              title="emui.conf에서 {item.featureFlag} 켜기"
              onclick={() => onEnableFeature(item.featureFlag!)}
            >ON</button>
          {/if}
        </div>
      {/each}
    </div>
  </div>
</div>

<style>
  .palette {
    display: flex;
    flex-direction: column;
    min-height: 0;
    flex: 1;
  }
  .panel-header {
    padding: 8px 10px;
    font-size: 11px;
    font-weight: 600;
    letter-spacing: 0.03em;
    color: var(--studio-muted);
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
  }
  .palette-scroll {
    overflow-y: auto;
    padding: 8px;
    flex: 1;
  }
  .group-title {
    font-size: 10px;
    font-weight: 600;
    color: var(--studio-muted);
    text-transform: uppercase;
    margin: 6px 2px 5px;
  }
  .group-title:first-child {
    margin-top: 0;
  }
  .grid {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 5px;
  }
  .pal-wrap {
    position: relative;
    display: flex;
  }
  .pal-btn {
    flex: 1;
    display: flex;
    align-items: center;
    gap: 6px;
    padding: 6px 7px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-2);
    color: var(--studio-text);
    font-size: 11.5px;
    cursor: grab;
    text-align: left;
    min-width: 0;
  }
  .pal-btn:hover {
    border-color: var(--studio-accent);
    background: var(--studio-surface-3);
  }
  .pal-btn.disabled-feature {
    opacity: 0.65;
    border-style: dashed;
  }
  .pal-name {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .dot {
    width: 7px;
    height: 7px;
    border-radius: 50%;
    flex-shrink: 0;
  }
  .dot-layout { background: #34d399; }
  .dot-on { background: #5b8cff; }
  .dot-off { background: #6b7280; }
  .dot-blocked { background: #e55365; }
  .enable-mini {
    position: absolute;
    right: 3px;
    top: 50%;
    transform: translateY(-50%);
    font-size: 9px;
    font-weight: 700;
    padding: 1px 4px;
    border-radius: 3px;
    border: 1px solid var(--studio-accent);
    background: rgba(91, 140, 255, 0.2);
    color: #b7d0ff;
    cursor: pointer;
  }
  .enable-mini:hover {
    background: var(--studio-accent);
    color: #fff;
  }
</style>
