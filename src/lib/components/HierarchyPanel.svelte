<script lang="ts">
  import type { EmuiDocument, EmuiNode, SelectionTarget } from '../types';

  interface Props {
    doc: EmuiDocument | null;
    selection: SelectionTarget;
    onSelect: (target: SelectionTarget) => void;
    onReorder: (nodeId: string, delta: -1 | 1) => void;
    onDelete: (nodeId: string) => void;
    onDuplicate: (nodeId: string) => void;
  }

  let { doc, selection, onSelect, onReorder, onDelete, onDuplicate }: Props = $props();

  let nodeMap = $derived.by(() => {
    const m = new Map<string, EmuiNode>();
    if (doc) for (const n of doc.nodes) m.set(n.id, n);
    return m;
  });

  interface FlatRow {
    node: EmuiNode;
    depth: number;
  }

  let flatRows = $derived.by(() => {
    const rows: FlatRow[] = [];
    if (!doc) return rows;
    const visit = (id: string, depth: number, visited: Set<string>) => {
      if (visited.has(id)) return;
      const n = nodeMap.get(id);
      if (!n) return;
      visited.add(id);
      rows.push({ node: n, depth });
      for (const cid of n.children) visit(cid, depth + 1, visited);
    };
    const seen = new Set<string>();
    for (const rid of doc.roots) visit(rid, 1, seen);
    for (const tid of doc.templates) visit(tid, 1, seen);
    // Orphan nodes (e.g. broken parent) still remain reachable for fixing
    for (const n of doc.nodes) {
      if (!seen.has(n.id)) visit(n.id, 1, seen);
    }
    return rows;
  });

  function isSelectedNode(id: string): boolean {
    return selection.kind === 'node' && selection.id === id;
  }

  function badgeFor(node: EmuiNode): string {
    if (node.kind === 'layout') return node.type.slice(0, 3).toUpperCase();
    const map: Record<string, string> = {
      label: 'TXT',
      button: 'BTN',
      toggle: 'TGL',
      slider: 'SLD',
      input_field: 'INP',
      dropdown: 'DD',
      multi_dropdown: 'MDD',
      segmented: 'SEG',
      color_picker: 'CLR',
      virtual_list: 'LST',
      separator: 'SEP',
      card: 'CRD',
    };
    return map[node.type] ?? 'WGT';
  }
</script>

<div class="panel-section hierarchy">
  <div class="panel-header">
    <span>계층 구조 (Hierarchy)</span>
    {#if doc}
      <span class="count">{doc.nodes.length}</span>
    {/if}
  </div>

  <div class="tree-list">
    <button
      type="button"
      class="tree-row"
      class:selected={selection.kind === 'meta'}
      onclick={() => onSelect({ kind: 'meta' })}
    >
      <span class="tag tag-meta">META</span>
      <span class="node-id">{doc?.docId || '[meta]'}</span>
    </button>

    <button
      type="button"
      class="tree-row"
      class:selected={selection.kind === 'window'}
      onclick={() => onSelect({ kind: 'window' })}
    >
      <span class="tag tag-win">WIN</span>
      <span class="node-id">root [window]</span>
    </button>

    {#each flatRows as row (row.node.id)}
      <div
        class="tree-row"
        class:selected={isSelectedNode(row.node.id)}
        style="padding-left: {10 + row.depth * 14}px"
        role="button"
        tabindex="0"
        onclick={() => onSelect({ kind: 'node', id: row.node.id })}
        onkeydown={(e) => e.key === 'Enter' && onSelect({ kind: 'node', id: row.node.id })}
      >
        <span class="tag" class:tag-layout={row.node.kind === 'layout'} class:tag-widget={row.node.kind === 'widget'}>
          {badgeFor(row.node)}
        </span>
        <span class="node-id" title="{row.node.kind}.{row.node.id} ({row.node.type}) — Ids.{row.node.pascalId}">
          {row.node.id}
        </span>
        {#if row.node.order !== 0}
          <span class="order-pill" title="order 속성">#{row.node.order}</span>
        {/if}
        <span class="row-actions">
          <button
            type="button"
            class="icon-btn"
            title="order 감소 (앞으로)"
            onclick={(e) => { e.stopPropagation(); onReorder(row.node.id, -1); }}
          >↑</button>
          <button
            type="button"
            class="icon-btn"
            title="order 증가 (뒤로)"
            onclick={(e) => { e.stopPropagation(); onReorder(row.node.id, 1); }}
          >↓</button>
          <button
            type="button"
            class="icon-btn"
            title="복제"
            onclick={(e) => { e.stopPropagation(); onDuplicate(row.node.id); }}
          >⧉</button>
          <button
            type="button"
            class="icon-btn danger"
            title="삭제"
            onclick={(e) => { e.stopPropagation(); onDelete(row.node.id); }}
          >×</button>
        </span>
      </div>
    {/each}
  </div>
</div>

<style>
  .hierarchy {
    display: flex;
    flex-direction: column;
    min-height: 0;
    flex: 1.15;
    border-bottom: 1px solid var(--studio-border);
  }
  .panel-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 8px 10px;
    font-size: 11px;
    font-weight: 600;
    letter-spacing: 0.03em;
    color: var(--studio-muted);
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
  }
  .count {
    background: var(--studio-surface-3);
    color: var(--studio-text);
    padding: 1px 6px;
    border-radius: 999px;
    font-size: 10px;
  }
  .tree-list {
    overflow-y: auto;
    flex: 1;
    padding: 4px 0;
  }
  .tree-row {
    display: flex;
    align-items: center;
    gap: 6px;
    width: 100%;
    padding: 4px 8px 4px 10px;
    border: none;
    background: transparent;
    color: var(--studio-text);
    font-size: 12px;
    text-align: left;
    cursor: pointer;
    box-sizing: border-box;
  }
  .tree-row:hover {
    background: var(--studio-hover);
  }
  .tree-row.selected {
    background: rgba(91, 140, 255, 0.22);
    color: #fff;
  }
  .tag {
    font-size: 9px;
    font-weight: 700;
    padding: 1px 4px;
    border-radius: 3px;
    min-width: 28px;
    text-align: center;
    font-family: var(--font-mono);
  }
  .tag-meta { background: #3b2f5c; color: #c7b6ff; }
  .tag-win { background: #223b5e; color: #8fc1ff; }
  .tag-layout { background: #1f443d; color: #6ee7b7; }
  .tag-widget { background: #2c3448; color: #b7c8ee; }
  .node-id {
    flex: 1;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-family: var(--font-mono);
    font-size: 11.5px;
  }
  .order-pill {
    font-size: 10px;
    color: var(--studio-muted);
    font-family: var(--font-mono);
  }
  .row-actions {
    display: none;
    gap: 2px;
  }
  .tree-row:hover .row-actions,
  .tree-row.selected .row-actions {
    display: flex;
  }
  .icon-btn {
    border: none;
    background: transparent;
    color: var(--studio-muted);
    cursor: pointer;
    font-size: 11px;
    padding: 0 3px;
    border-radius: 3px;
  }
  .icon-btn:hover {
    background: var(--studio-surface-3);
    color: var(--studio-text);
  }
  .icon-btn.danger:hover {
    background: rgba(229, 83, 101, 0.25);
    color: #ff8a98;
  }
</style>
