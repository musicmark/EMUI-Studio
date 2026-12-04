<script lang="ts">
  import Self from './PreviewNode.svelte';
  import { evalCondition } from '../expr';
  import { PREVIEW_THEMES, resolveColorToken, resolveText } from '../themes';
  import type { EmuiDocument, EmuiNode, PreviewThemeName, SelectionTarget } from '../types';

  interface Props {
    doc: EmuiDocument;
    nodeMap: Map<string, EmuiNode>;
    nodeId: string;
    themeName: PreviewThemeName;
    lang: string;
    selection: SelectionTarget;
    interactive: boolean;
    liveValues: Record<string, boolean | number | string>;
    onSelect: (target: SelectionTarget) => void;
    onLiveChange: (nodeId: string, value: boolean | number | string) => void;
    onDropPalette: (kind: 'layout' | 'widget', type: string, parentId: string) => void;
  }

  let {
    doc,
    nodeMap,
    nodeId,
    themeName,
    lang,
    selection,
    interactive,
    liveValues,
    onSelect,
    onLiveChange,
    onDropPalette,
  }: Props = $props();

  let node = $derived(nodeMap.get(nodeId));
  let palette = $derived(PREVIEW_THEMES[themeName]);
  let selected = $derived(selection.kind === 'node' && selection.id === nodeId);

  let visible = $derived.by(() => {
    if (!node) return false;
    if (!interactive) return true;
    return evalCondition(node.props.visible_if, liveValues);
  });

  let enabled = $derived.by(() => {
    if (!node) return true;
    if (!interactive) return true;
    return evalCondition(node.props.enable_if, liveValues);
  });

  let condHiddenInEdit = $derived.by(() => {
    if (!node || interactive) return false;
    return !evalCondition(node.props.visible_if, liveValues);
  });

  let cardOpen = $state(true);
  $effect(() => {
    if (node?.type === 'card') {
      const defOpen = node.props.default_open;
      cardOpen = typeof defOpen === 'boolean' ? defOpen : true;
    }
  });

  let dragOver = $state(false);

  function padStyle(v: unknown): string {
    if (Array.isArray(v) && v.length === 4) {
      return `${v[1]}px ${v[2]}px ${v[3]}px ${v[0]}px`;
    }
    return '0px';
  }

  function alignToCss(v: unknown): string {
    if (v === 'start') return 'flex-start';
    if (v === 'center') return 'center';
    if (v === 'end') return 'flex-end';
    return 'stretch';
  }

  function handleClick(e: MouseEvent) {
    e.stopPropagation();
    onSelect({ kind: 'node', id: nodeId });
  }

  function handleDragOver(e: DragEvent) {
    if (!node?.isContainer) return;
    if (e.dataTransfer?.types.includes('application/emui-palette')) {
      e.preventDefault();
      e.stopPropagation();
      dragOver = true;
    }
  }

  function handleDrop(e: DragEvent) {
    dragOver = false;
    if (!node?.isContainer) return;
    const raw = e.dataTransfer?.getData('application/emui-palette');
    if (!raw) return;
    e.preventDefault();
    e.stopPropagation();
    try {
      const { kind, type } = JSON.parse(raw);
      onDropPalette(kind, type, node.id);
    } catch {
      /* ignore */
    }
  }

  function currentBool(): boolean {
    const v = liveValues[nodeId];
    if (typeof v === 'boolean') return v;
    return Boolean(node?.props.default);
  }

  function currentNum(fallback = 0): number {
    const v = liveValues[nodeId];
    if (typeof v === 'number') return v;
    const d = node?.props.default;
    return typeof d === 'number' ? d : fallback;
  }

  function currentStr(): string {
    const v = liveValues[nodeId];
    if (typeof v === 'string') return v;
    const d = node?.props.default;
    return typeof d === 'string' || typeof d === 'number' ? String(d) : '';
  }

  function formatSliderVal(val: number): string {
    const fmt = typeof node?.props.format === 'string' ? node.props.format : 'F2';
    const m = /^F(\d+)$/i.exec(fmt);
    if (m) return val.toFixed(Number(m[1]));
    return String(val);
  }

  function toggleMultiFlag(idx: number) {
    const mask = currentNum(0);
    onLiveChange(nodeId, mask ^ (1 << idx));
  }
</script>

{#if node && visible}
  {@const nodeBg = node.props.bg ? resolveColorToken(node.props.bg, themeName) : undefined}
  {@const nodeColor = node.props.color ? resolveColorToken(node.props.color, themeName) : undefined}
  {@const customW = typeof node.props.width === 'number' && node.props.width > 0 ? `${node.props.width}px` : undefined}
  {@const customH = typeof node.props.height === 'number' && node.props.height > 0 ? `${node.props.height}px` : undefined}

  <!-- svelte-ignore a11y_click_events_have_key_events -->
  <!-- svelte-ignore a11y_no_static_element_interactions -->
  <div
    class="pv-node"
    class:selected
    class:disabled={!enabled}
    class:cond-ghost={condHiddenInEdit}
    class:drop-target={dragOver}
    style:width={customW}
    style:height={customH}
    onclick={handleClick}
    ondragover={handleDragOver}
    ondragleave={() => (dragOver = false)}
    ondrop={handleDrop}
    title={typeof node.props.tooltip === 'string' ? resolveText(doc, node.props.tooltip, lang) : `${node.kind}.${node.id}`}
  >
    {#if node.kind === 'layout'}
      {#if node.type === 'row' || node.type === 'column'}
        <div
          class="pv-layout"
          style:display="flex"
          style:flex-direction={node.type === 'row' ? 'row' : 'column'}
          style:gap={`${Number(node.props.spacing ?? 8)}px`}
          style:padding={padStyle(node.props.padding)}
          style:align-items={alignToCss(node.props.align)}
          style:background={nodeBg}
        >
          {#if node.children.length === 0}
            <div class="empty-slot" style:border-color={palette.border} style:color={palette.text_muted}>
              {node.type}.{node.id} (여기에 드롭)
            </div>
          {:else}
            {#each node.children as cid (cid)}
              <div class:row-child={node.type === 'row'}>
                <Self
                  {doc}
                  {nodeMap}
                  nodeId={cid}
                  {themeName}
                  {lang}
                  {selection}
                  {interactive}
                  {liveValues}
                  {onSelect}
                  {onLiveChange}
                  {onDropPalette}
                />
              </div>
            {/each}
          {/if}
        </div>
      {:else if node.type === 'grid'}
        <div
          class="pv-layout"
          style:display="grid"
          style:grid-template-columns={`repeat(${Math.max(1, Number(node.props.columns ?? 2))}, minmax(0, 1fr))`}
          style:gap={`${Number(node.props.spacing ?? 8)}px`}
          style:padding={padStyle(node.props.padding)}
          style:background={nodeBg}
        >
          {#if node.children.length === 0}
            <div class="empty-slot" style:border-color={palette.border} style:color={palette.text_muted}>
              grid.{node.id}
            </div>
          {:else}
            {#each node.children as cid (cid)}
              <Self
                {doc}
                {nodeMap}
                nodeId={cid}
                {themeName}
                {lang}
                {selection}
                {interactive}
                {liveValues}
                {onSelect}
                {onLiveChange}
                {onDropPalette}
              />
            {/each}
          {/if}
        </div>
      {:else}
        <div
          class="pv-scroll"
          style:display="flex"
          style:flex-direction="column"
          style:gap={`${Number(node.props.spacing ?? 8)}px`}
          style:padding={padStyle(node.props.padding)}
          style:background={nodeBg ?? palette.surface}
          style:border={`1px solid ${palette.border}`}
          style:max-height={customH ?? '180px'}
        >
          {#each node.children as cid (cid)}
            <Self
              {doc}
              {nodeMap}
              nodeId={cid}
              {themeName}
              {lang}
              {selection}
              {interactive}
              {liveValues}
              {onSelect}
              {onLiveChange}
              {onDropPalette}
            />
          {/each}
        </div>
      {/if}
    {:else if node.type === 'label'}
      {@const st = String(node.props.style ?? 'body')}
      <div
        class="pv-label"
        style:color={nodeColor ?? (st === 'caption' ? palette.text_muted : palette.text)}
        style:font-size={st === 'h1' ? '18px' : st === 'h2' ? '15px' : st === 'caption' ? '11px' : '13px'}
        style:font-weight={st === 'h1' || st === 'h2' ? '700' : '400'}
        style:text-align={String(node.props.align ?? 'left')}
      >
        {resolveText(doc, node.props.text, lang) || node.id}
      </div>
    {:else if node.type === 'button'}
      {@const accent = node.props.accent ? resolveColorToken(node.props.accent, themeName) : palette.control_bg}
      <button
        type="button"
        class="pv-button"
        disabled={!enabled}
        style:background={accent}
        style:color={node.props.accent ? '#ffffff' : palette.text}
        style:border-color={palette.border}
      >
        {resolveText(doc, node.props.label, lang) || node.id}
      </button>
    {:else if node.type === 'toggle'}
      {@const checked = currentBool()}
      <div
        class="pv-control-row"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
        onclick={(e) => {
          handleClick(e);
          if (enabled) onLiveChange(nodeId, !checked);
        }}
      >
        <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang) || node.id}</span>
        <span
          class="pv-switch"
          style:background={checked ? palette.accent : palette.surface_alt}
          style:border-color={checked ? palette.accent : palette.border}
        >
          <span class="pv-knob" class:on={checked}></span>
        </span>
      </div>
    {:else if node.type === 'slider'}
      {@const min = Number(node.props.min ?? 0)}
      {@const max = Number(node.props.max ?? 100)}
      {@const step = Number(node.props.step ?? (node.isIntegerValue ? 1 : 0.01))}
      {@const val = currentNum(min)}
      <div
        class="pv-slider-box"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        <div class="pv-slider-top">
          <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang) || node.id}</span>
          <span class="pv-val-badge" style:background={palette.surface} style:color={palette.accent}>
            {formatSliderVal(val)}
          </span>
        </div>
        <input
          type="range"
          class="pv-range"
          {min}
          {max}
          {step}
          value={val}
          disabled={!enabled}
          style:accent-color={palette.accent}
          oninput={(e) => onLiveChange(nodeId, Number((e.currentTarget as HTMLInputElement).value))}
        />
      </div>
    {:else if node.type === 'input_field'}
      <div
        class="pv-input-box"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        {#if node.props.label}
          <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang)}</span>
        {/if}
        {#if node.props.multiline}
          <textarea
            class="pv-input"
            rows="3"
            disabled={!enabled}
            style:background={palette.surface}
            style:color={palette.text}
            style:border-color={palette.border}
            style:font-family={node.props.monospace ? 'var(--font-mono)' : 'inherit'}
            placeholder={resolveText(doc, node.props.placeholder, lang)}
            value={currentStr()}
            oninput={(e) => onLiveChange(nodeId, (e.currentTarget as HTMLTextAreaElement).value)}
          ></textarea>
        {:else}
          <input
            type="text"
            class="pv-input"
            disabled={!enabled}
            style:background={palette.surface}
            style:color={palette.text}
            style:border-color={palette.border}
            style:font-family={node.props.monospace ? 'var(--font-mono)' : 'inherit'}
            placeholder={resolveText(doc, node.props.placeholder, lang)}
            value={currentStr()}
            oninput={(e) => onLiveChange(nodeId, (e.currentTarget as HTMLInputElement).value)}
          />
        {/if}
      </div>
    {:else if node.type === 'dropdown'}
      {@const opts = Array.isArray(node.props.options) ? node.props.options : []}
      {@const idx = currentNum(0)}
      <div
        class="pv-control-row"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang) || node.id}</span>
        <select
          class="pv-select"
          disabled={!enabled}
          style:background={palette.surface}
          style:color={palette.text}
          style:border-color={palette.border}
          value={idx}
          onchange={(e) => onLiveChange(nodeId, Number((e.currentTarget as HTMLSelectElement).value))}
        >
          {#each opts as opt, i}
            <option value={i}>{resolveText(doc, opt, lang)}</option>
          {/each}
        </select>
      </div>
    {:else if node.type === 'multi_dropdown'}
      {@const opts = Array.isArray(node.props.options) ? node.props.options : []}
      {@const mask = currentNum(0)}
      <div
        class="pv-input-box"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang) || node.id}</span>
        <div class="pv-chips">
          {#each opts as opt, i}
            {@const active = (mask & (1 << i)) !== 0}
            <button
              type="button"
              class="pv-chip"
              disabled={!enabled}
              style:background={active ? palette.accent : palette.surface}
              style:color={active ? '#fff' : palette.text_muted}
              style:border-color={active ? palette.accent : palette.border}
              onclick={(e) => { e.stopPropagation(); toggleMultiFlag(i); }}
            >
              {resolveText(doc, opt, lang)}
            </button>
          {/each}
        </div>
      </div>
    {:else if node.type === 'segmented'}
      {@const opts = Array.isArray(node.props.options) ? node.props.options : []}
      {@const idx = currentNum(0)}
      <div
        class="pv-input-box"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        {#if node.props.label}
          <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang)}</span>
        {/if}
        <div class="pv-seg" style:background={palette.surface} style:border-color={palette.border}>
          {#each opts as opt, i}
            <button
              type="button"
              class="pv-seg-item"
              disabled={!enabled}
              style:background={idx === i ? palette.accent : 'transparent'}
              style:color={idx === i ? '#fff' : palette.text_muted}
              onclick={(e) => { e.stopPropagation(); onLiveChange(nodeId, i); }}
            >
              {resolveText(doc, opt, lang)}
            </button>
          {/each}
        </div>
      </div>
    {:else if node.type === 'color_picker'}
      {@const hex = typeof node.props.default === 'string' ? node.props.default : '#5B8CFFFF'}
      <div
        class="pv-control-row"
        style:background={nodeBg ?? palette.control_bg}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        <span class="pv-ctrl-label">{resolveText(doc, node.props.label, lang) || node.id}</span>
        <span class="pv-color-chip">
          <span class="pv-swatch" style:background={hex.slice(0, 7)} style:border-color={palette.border}></span>
          <code style:color={palette.text_muted}>{hex}</code>
        </span>
      </div>
    {:else if node.type === 'virtual_list'}
      <div
        class="pv-vlist"
        style:background={nodeBg ?? palette.surface}
        style:border-color={palette.border}
        style:color={palette.text_muted}
        style:height={customH ?? '120px'}
      >
        <div>VirtualList · <code>{node.id}</code></div>
        <div class="vlist-sub">item_height: {node.props.item_height ?? 36}px · template: {node.props.template ?? '(none)'}</div>
      </div>
    {:else if node.type === 'separator'}
      <div
        class="pv-sep"
        style:height={`${Math.max(1, Number(node.props.thickness ?? 1))}px`}
        style:background={nodeColor ?? palette.border}
      ></div>
    {:else if node.type === 'card'}
      <div
        class="pv-card"
        style:background={nodeBg ?? palette.surface}
        style:border-color={palette.border}
        style:color={palette.text}
      >
        <div
          class="pv-card-head"
          style:background={palette.surface_alt}
          style:border-bottom={cardOpen ? `1px solid ${palette.border}` : 'none'}
        >
          {#if node.props.collapsible}
            <button
              type="button"
              class="pv-card-toggle"
              style:color={palette.text_muted}
              onclick={(e) => { e.stopPropagation(); cardOpen = !cardOpen; }}
            >
              {cardOpen ? '▾' : '▸'}
            </button>
          {/if}
          <span class="pv-card-title">{resolveText(doc, node.props.title, lang) || node.id}</span>
          {#if node.props.toggleable}
            {@const checked = currentBool()}
            <span
              class="pv-switch"
              style:background={checked ? palette.accent : palette.control_bg}
              onclick={(e) => { e.stopPropagation(); if (enabled) onLiveChange(nodeId, !checked); }}
            >
              <span class="pv-knob" class:on={checked}></span>
            </span>
          {/if}
        </div>
        {#if cardOpen}
          <div class="pv-card-body">
            {#if node.children.length === 0}
              <div class="empty-slot" style:border-color={palette.border} style:color={palette.text_muted}>
                card.{node.id} (여기에 드롭)
              </div>
            {:else}
              {#each node.children as cid (cid)}
                <Self
                  {doc}
                  {nodeMap}
                  nodeId={cid}
                  {themeName}
                  {lang}
                  {selection}
                  {interactive}
                  {liveValues}
                  {onSelect}
                  {onLiveChange}
                  {onDropPalette}
                />
              {/each}
            {/if}
          </div>
        {/if}
      </div>
    {/if}
  </div>
{/if}

<style>
  .pv-node {
    position: relative;
    border-radius: 6px;
    outline: 1.5px solid transparent;
    outline-offset: 1px;
    transition: outline-color 0.1s;
    box-sizing: border-box;
  }
  .pv-node:hover {
    outline-color: rgba(91, 140, 255, 0.45);
  }
  .pv-node.selected {
    outline: 2px solid #5b8cff;
  }
  .pv-node.drop-target {
    outline: 2px dashed #34d399;
    background: rgba(52, 211, 153, 0.08);
  }
  .pv-node.disabled {
    opacity: 0.45;
  }
  .pv-node.cond-ghost {
    opacity: 0.55;
    outline: 1px dashed rgba(240, 180, 41, 0.7);
  }
  .row-child {
    flex: 1;
    min-width: 0;
  }
  .empty-slot {
    border: 1px dashed;
    border-radius: 5px;
    padding: 10px;
    font-size: 11px;
    text-align: center;
    opacity: 0.75;
    width: 100%;
    box-sizing: border-box;
  }
  .pv-scroll {
    border-radius: 6px;
    overflow-y: auto;
    padding: 8px;
  }
  .pv-label {
    padding: 2px 4px;
    line-height: 1.35;
  }
  .pv-button {
    width: 100%;
    padding: 7px 12px;
    border-radius: 6px;
    border: 1px solid;
    font-size: 12.5px;
    font-weight: 600;
    cursor: pointer;
  }
  .pv-control-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
    padding: 7px 10px;
    border-radius: 6px;
    border: 1px solid;
    min-height: 34px;
    box-sizing: border-box;
  }
  .pv-ctrl-label {
    font-size: 12.5px;
    font-weight: 500;
  }
  .pv-switch {
    position: relative;
    width: 34px;
    height: 19px;
    border-radius: 999px;
    border: 1px solid transparent;
    flex-shrink: 0;
    transition: background 0.15s;
    cursor: pointer;
  }
  .pv-knob {
    position: absolute;
    top: 2px;
    left: 2px;
    width: 13px;
    height: 13px;
    border-radius: 50%;
    background: #fff;
    transition: transform 0.15s;
  }
  .pv-knob.on {
    transform: translateX(15px);
  }
  .pv-slider-box {
    padding: 7px 10px;
    border-radius: 6px;
    border: 1px solid;
    display: flex;
    flex-direction: column;
    gap: 5px;
  }
  .pv-slider-top {
    display: flex;
    justify-content: space-between;
    align-items: center;
  }
  .pv-val-badge {
    font-family: var(--font-mono);
    font-size: 11px;
    padding: 1px 6px;
    border-radius: 4px;
  }
  .pv-range {
    width: 100%;
    margin: 0;
  }
  .pv-input-box {
    padding: 7px 10px;
    border-radius: 6px;
    border: 1px solid;
    display: flex;
    flex-direction: column;
    gap: 5px;
  }
  .pv-input {
    width: 100%;
    padding: 5px 8px;
    border-radius: 5px;
    border: 1px solid;
    font-size: 12px;
    box-sizing: border-box;
  }
  .pv-select {
    padding: 4px 8px;
    border-radius: 5px;
    border: 1px solid;
    font-size: 12px;
    min-width: 120px;
  }
  .pv-chips {
    display: flex;
    flex-wrap: wrap;
    gap: 4px;
  }
  .pv-chip {
    border: 1px solid;
    border-radius: 4px;
    padding: 3px 8px;
    font-size: 11px;
    cursor: pointer;
  }
  .pv-seg {
    display: flex;
    border: 1px solid;
    border-radius: 6px;
    overflow: hidden;
  }
  .pv-seg-item {
    flex: 1;
    border: none;
    padding: 5px 8px;
    font-size: 11.5px;
    font-weight: 500;
    cursor: pointer;
  }
  .pv-color-chip {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 11px;
  }
  .pv-swatch {
    width: 22px;
    height: 16px;
    border-radius: 4px;
    border: 1px solid;
  }
  .pv-vlist {
    border: 1px dashed;
    border-radius: 6px;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    font-size: 12px;
    gap: 3px;
  }
  .vlist-sub {
    font-size: 10.5px;
    opacity: 0.75;
  }
  .pv-sep {
    width: 100%;
    margin: 3px 0;
    border-radius: 2px;
  }
  .pv-card {
    border: 1px solid;
    border-radius: 7px;
    overflow: hidden;
  }
  .pv-card-head {
    display: flex;
    align-items: center;
    gap: 6px;
    padding: 7px 10px;
    font-size: 12.5px;
    font-weight: 600;
  }
  .pv-card-toggle {
    border: none;
    background: transparent;
    cursor: pointer;
    padding: 0 2px;
    font-size: 12px;
  }
  .pv-card-title {
    flex: 1;
  }
  .pv-card-body {
    padding: 8px;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
</style>
