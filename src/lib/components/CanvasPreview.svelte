<script lang="ts">
  import PreviewNode from './PreviewNode.svelte';
  import { PREVIEW_THEMES, resolveColorToken, resolveText } from '../themes';
  import type { EmuiDocument, EmuiNode, PreviewThemeName, SelectionTarget } from '../types';

  interface Props {
    doc: EmuiDocument | null;
    themeName: PreviewThemeName;
    lang: string;
    scale: number;
    selection: SelectionTarget;
    interactive: boolean;
    liveValues: Record<string, boolean | number | string>;
    onSelect: (target: SelectionTarget) => void;
    onLiveChange: (nodeId: string, value: boolean | number | string) => void;
    onResetLive: () => void;
    onDropPalette: (kind: 'layout' | 'widget', type: string, parentId: string) => void;
  }

  let {
    doc,
    themeName,
    lang,
    scale,
    selection,
    interactive,
    liveValues,
    onSelect,
    onLiveChange,
    onResetLive,
    onDropPalette,
  }: Props = $props();

  let palette = $derived(PREVIEW_THEMES[themeName]);

  let nodeMap = $derived.by(() => {
    const m = new Map<string, EmuiNode>();
    if (doc) for (const n of doc.nodes) m.set(n.id, n);
    return m;
  });

  let winSize = $derived.by(() => {
    const s = doc?.window.size;
    if (Array.isArray(s) && s.length === 2) return [Number(s[0]) || 520, Number(s[1]) || 440];
    return [520, 440];
  });

  let winPadding = $derived.by(() => {
    const p = doc?.window.padding;
    if (Array.isArray(p) && p.length === 4) return `${p[1]}px ${p[2]}px ${p[3]}px ${p[0]}px`;
    return '12px';
  });

  let winSpacing = $derived(Number(doc?.window.spacing ?? 8));
  let winBg = $derived(resolveColorToken(doc?.window.bg, themeName, palette.window_bg));
  let winTitle = $derived(resolveText(doc, doc?.window.title, lang) || 'Window');
  let winScroll = $derived(doc?.window.scroll !== false);

  let rootDragOver = $state(false);

  function handleRootDragOver(e: DragEvent) {
    if (e.dataTransfer?.types.includes('application/emui-palette')) {
      e.preventDefault();
      rootDragOver = true;
    }
  }

  function handleRootDrop(e: DragEvent) {
    rootDragOver = false;
    const raw = e.dataTransfer?.getData('application/emui-palette');
    if (!raw) return;
    e.preventDefault();
    try {
      const { kind, type } = JSON.parse(raw);
      onDropPalette(kind, type, 'root');
    } catch {
      /* ignore */
    }
  }
</script>

<!-- svelte-ignore a11y_click_events_have_key_events -->
<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="canvas-stage" onclick={() => onSelect({ kind: 'window' })}>
  <div class="stage-hint">
    <span>{winSize[0]} × {winSize[1]}</span>
    <span>·</span>
    <span>{Math.round(scale * 100)}%</span>
    <span>·</span>
    <span>{interactive ? '실시간 조건식 시뮬레이션 ON' : '편집 모드 (숨겨진 조건부 위젯은 점선 표시)'}</span>
    <button type="button" class="mini-reset" onclick={(e) => { e.stopPropagation(); onResetLive(); }}>
      시뮬레이션 값 초기화
    </button>
  </div>

  {#if doc}
    <div
      class="emui-window"
      class:win-selected={selection.kind === 'window'}
      class:drop-root={rootDragOver}
      style:width={`${winSize[0]}px`}
      style:min-height={`${winSize[1]}px`}
      style:max-height={winScroll ? `${winSize[1]}px` : 'none'}
      style:background={winBg}
      style:border-color={palette.border}
      style:color={palette.text}
      style:transform={`scale(${scale})`}
      ondragover={handleRootDragOver}
      ondragleave={() => (rootDragOver = false)}
      ondrop={handleRootDrop}
    >
      <div
        class="emui-topbar"
        style:background={palette.topbar_bg}
        style:border-bottom={`1px solid ${palette.border}`}
      >
        <span class="emui-title">{winTitle}</span>
        <span class="emui-close" style:color={palette.text_muted}>✕</span>
      </div>

      <div
        class="emui-body"
        class:scrollable={winScroll}
        style:padding={winPadding}
        style:gap={`${winSpacing}px`}
      >
        {#if doc.roots.length === 0}
          <div class="empty-root" style:border-color={palette.border} style:color={palette.text_muted}>
            왼쪽 팔레트에서 위젯이나 레이아웃을 클릭하거나 여기로 드래그하세요.
          </div>
        {:else}
          {#each doc.roots as rid (rid)}
            <PreviewNode
              {doc}
              {nodeMap}
              nodeId={rid}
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

      {#if doc.window.resizable}
        <div class="resize-corner" style:border-color={palette.text_muted}></div>
      {/if}
    </div>
  {:else}
    <div class="no-doc">문서를 불러오는 중...</div>
  {/if}
</div>

<style>
  .canvas-stage {
    position: relative;
    flex: 1;
    overflow: auto;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: flex-start;
    padding: 44px 32px 64px;
    background-color: #101218;
    background-image: radial-gradient(rgba(255, 255, 255, 0.08) 1px, transparent 1px);
    background-size: 20px 20px;
  }
  .stage-hint {
    position: sticky;
    top: 0;
    z-index: 5;
    display: flex;
    align-items: center;
    gap: 8px;
    padding: 4px 10px;
    margin-bottom: 18px;
    border-radius: 999px;
    background: rgba(20, 23, 32, 0.9);
    border: 1px solid var(--studio-border);
    color: var(--studio-muted);
    font-size: 11px;
  }
  .mini-reset {
    margin-left: 6px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-2);
    color: var(--studio-text);
    border-radius: 4px;
    padding: 1px 7px;
    font-size: 10.5px;
    cursor: pointer;
  }
  .mini-reset:hover {
    border-color: var(--studio-accent);
  }
  .emui-window {
    position: relative;
    display: flex;
    flex-direction: column;
    border-radius: 10px;
    border: 1px solid;
    box-shadow: 0 20px 50px rgba(0, 0, 0, 0.55);
    overflow: hidden;
    transform-origin: top center;
    flex-shrink: 0;
  }
  .emui-window.win-selected {
    box-shadow: 0 0 0 2px #5b8cff, 0 20px 50px rgba(0, 0, 0, 0.55);
  }
  .emui-window.drop-root {
    box-shadow: 0 0 0 2px #34d399, 0 20px 50px rgba(0, 0, 0, 0.55);
  }
  .emui-topbar {
    height: 40px;
    padding: 0 14px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-shrink: 0;
    user-select: none;
  }
  .emui-title {
    font-size: 13.5px;
    font-weight: 700;
  }
  .emui-close {
    font-size: 13px;
    opacity: 0.7;
  }
  .emui-body {
    flex: 1;
    display: flex;
    flex-direction: column;
    box-sizing: border-box;
    min-height: 0;
  }
  .emui-body.scrollable {
    overflow-y: auto;
  }
  .empty-root {
    border: 1.5px dashed;
    border-radius: 8px;
    padding: 36px 20px;
    text-align: center;
    font-size: 12.5px;
  }
  .resize-corner {
    position: absolute;
    right: 5px;
    bottom: 5px;
    width: 10px;
    height: 10px;
    border-right: 2px solid;
    border-bottom: 2px solid;
    opacity: 0.4;
    pointer-events: none;
  }
  .no-doc {
    color: var(--studio-muted);
    font-size: 13px;
    margin-top: 60px;
  }
</style>
