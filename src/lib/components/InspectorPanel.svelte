<script lang="ts">
  import { PREVIEW_THEMES } from '../themes';
  import type { EmuiDocument, EmuiNode, EmuiSchema, PreviewThemeName, PropSpec, SelectionTarget } from '../types';

  interface Props {
    doc: EmuiDocument | null;
    schema: EmuiSchema | null;
    selection: SelectionTarget;
    themeName: PreviewThemeName;
    onUpdateMeta: (patch: Partial<{ docId: string; defaultLang: string; i18nDir: string | null }>) => void;
    onUpdateWindow: (key: string, value: unknown) => void;
    onUpdateNodeProp: (nodeId: string, key: string, value: unknown) => void;
    onRenameNode: (oldId: string, newId: string) => void;
    onAddI18nKey: (key: string, defaultValue: string) => void;
  }

  let {
    doc,
    schema,
    selection,
    themeName,
    onUpdateMeta,
    onUpdateWindow,
    onUpdateNodeProp,
    onRenameNode,
    onAddI18nKey,
  }: Props = $props();

  let selectedNode = $derived.by<EmuiNode | null>(() => {
    if (!doc || selection.kind !== 'node') return null;
    return doc.nodes.find((n) => n.id === selection.id) ?? null;
  });

  let typeSpec = $derived.by(() => {
    if (!schema || !selectedNode) return null;
    const list = selectedNode.kind === 'layout' ? schema.layoutTypes : schema.widgetTypes;
    return list.find((t) => t.name === selectedNode.type) ?? null;
  });

  let containerIds = $derived.by(() => {
    if (!doc || !selectedNode) return ['root'];
    const ids = ['root'];
    if (selectedNode.kind === 'layout') ids.push('template');
    for (const n of doc.nodes) {
      if (n.isContainer && n.id !== selectedNode.id) ids.push(n.id);
    }
    return ids;
  });

  let referenceableWidgets = $derived.by(() => {
    if (!doc || !selectedNode) return [] as EmuiNode[];
    return doc.nodes.filter(
      (n) => n.kind === 'widget' && n.id !== selectedNode.id && n.valueType !== 'none'
    );
  });

  let templateLayoutIds = $derived.by(() => {
    if (!doc) return [] as string[];
    return doc.nodes.filter((n) => n.kind === 'layout' && n.isTemplate).map((n) => n.id);
  });

  let allI18nKeys = $derived.by(() => {
    if (!doc) return [] as string[];
    const set = new Set<string>(doc.i18n.usedKeys);
    for (const lang of doc.i18n.languages) {
      for (const k of Object.keys(doc.i18n.tables[lang] ?? {})) set.add(k);
    }
    return Array.from(set).sort();
  });

  let renameDraft = $state('');
  $effect(() => {
    renameDraft = selectedNode?.id ?? '';
  });

  // Condition quick-builder state
  let condProp = $state<'enable_if' | 'visible_if'>('enable_if');
  let condTarget = $state('');
  let condOp = $state('==');
  let condVal = $state('true');

  function applyConditionBuilder() {
    if (!selectedNode || !condTarget) return;
    const target = referenceableWidgets.find((w) => w.id === condTarget);
    let expr = '';
    if (target?.valueType === 'bool' && condOp === '==' && condVal === 'true') {
      expr = condTarget;
    } else if (target?.valueType === 'bool' && condOp === '==' && condVal === 'false') {
      expr = `!${condTarget}`;
    } else if (target?.valueType === 'string') {
      const cleaned = condVal.replace(/^"|"$/g, '');
      expr = `${condTarget} ${condOp} "${cleaned}"`;
    } else {
      expr = `${condTarget} ${condOp} ${condVal}`;
    }
    onUpdateNodeProp(selectedNode.id, condProp, expr);
  }

  function pairVal(v: unknown, idx: number): string {
    return Array.isArray(v) && typeof v[idx] === 'number' ? String(v[idx]) : '';
  }

  function updatePair(
    current: unknown,
    idx: number,
    raw: string,
    setter: (val: unknown) => void
  ) {
    const arr = Array.isArray(current) && current.length === 2 ? [...current] : [0, 0];
    if (raw.trim() === '') {
      arr[idx] = 0;
    } else {
      arr[idx] = Math.max(0, Math.round(Number(raw) || 0));
    }
    setter(arr[0] === 0 && arr[1] === 0 ? undefined : arr);
  }

  function updateQuad(
    current: unknown,
    idx: number,
    raw: string,
    setter: (val: unknown) => void
  ) {
    const arr = Array.isArray(current) && current.length === 4 ? [...current] : [0, 0, 0, 0];
    arr[idx] = Math.max(0, Math.round(Number(raw) || 0));
    setter(arr);
  }

  function parseDefaultForWidget(node: EmuiNode, raw: string): unknown {
    if (raw.trim() === '') return undefined;
    if (node.type === 'toggle' || node.type === 'card') return raw === 'true';
    if (node.type === 'dropdown' || node.type === 'segmented' || node.type === 'multi_dropdown') {
      return Math.round(Number(raw) || 0);
    }
    if (node.type === 'slider') {
      const n = Number(raw);
      return Number.isFinite(n) ? n : 0;
    }
    if (node.type === 'input_field' && node.props.math_eval) {
      const n = Number(raw);
      return Number.isFinite(n) ? n : raw;
    }
    return raw;
  }

  function editableProps(specs: PropSpec[]): PropSpec[] {
    return specs.filter((p) => p.name !== 'parent' && p.name !== 'type' && p.name !== 'order');
  }

  let palette = $derived(PREVIEW_THEMES[themeName]);
</script>

<div class="inspector">
  <div class="panel-header">
    <span>속성 인스펙터 (Inspector)</span>
  </div>

  <div class="insp-scroll">
    {#if !doc}
      <div class="empty">문서가 없습니다.</div>
    {:else if selection.kind === 'meta'}
      <div class="section-badge">[meta] 문서 메타데이터</div>
      <label class="field">
        <span>format</span>
        <input type="number" value={doc.format} disabled />
      </label>
      <label class="field">
        <span>id (문서 고유 ID)</span>
        <input
          type="text"
          value={doc.docId}
          onchange={(e) => onUpdateMeta({ docId: (e.currentTarget as HTMLInputElement).value.trim() })}
        />
      </label>
      <label class="field">
        <span>default_lang (BCP 47)</span>
        <input
          type="text"
          value={doc.defaultLang}
          onchange={(e) => onUpdateMeta({ defaultLang: (e.currentTarget as HTMLInputElement).value.trim() || 'en' })}
        />
      </label>
      <label class="field">
        <span>i18n_dir (선택, 외부 번역 폴더)</span>
        <input
          type="text"
          placeholder="비워두면 인라인 [i18n.*] 사용"
          value={doc.i18nDir ?? ''}
          onchange={(e) => {
            const v = (e.currentTarget as HTMLInputElement).value.trim();
            onUpdateMeta({ i18nDir: v.length > 0 ? v : null });
          }}
        />
      </label>
    {:else if selection.kind === 'window'}
      <div class="section-badge">[window] 창 속성</div>

      <label class="field">
        <span>title</span>
        <input
          type="text"
          value={String(doc.window.title ?? '')}
          onchange={(e) => onUpdateWindow('title', (e.currentTarget as HTMLInputElement).value)}
        />
      </label>

      <div class="field">
        <span>size [width, height]</span>
        <div class="pair">
          <input
            type="number"
            placeholder="W"
            value={pairVal(doc.window.size, 0)}
            onchange={(e) => updatePair(doc.window.size, 0, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateWindow('size', v))}
          />
          <input
            type="number"
            placeholder="H"
            value={pairVal(doc.window.size, 1)}
            onchange={(e) => updatePair(doc.window.size, 1, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateWindow('size', v))}
          />
        </div>
      </div>

      <div class="field">
        <span>min_size [width, height]</span>
        <div class="pair">
          <input
            type="number"
            placeholder="Min W"
            value={pairVal(doc.window.min_size, 0)}
            onchange={(e) => updatePair(doc.window.min_size, 0, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateWindow('min_size', v))}
          />
          <input
            type="number"
            placeholder="Min H"
            value={pairVal(doc.window.min_size, 1)}
            onchange={(e) => updatePair(doc.window.min_size, 1, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateWindow('min_size', v))}
          />
        </div>
      </div>

      <div class="field-row">
        <label class="chk">
          <input
            type="checkbox"
            checked={Boolean(doc.window.resizable)}
            onchange={(e) => onUpdateWindow('resizable', (e.currentTarget as HTMLInputElement).checked)}
          />
          <span>resizable</span>
        </label>
        <label class="chk">
          <input
            type="checkbox"
            checked={doc.window.scroll !== false}
            onchange={(e) => onUpdateWindow('scroll', (e.currentTarget as HTMLInputElement).checked)}
          />
          <span>scroll</span>
        </label>
      </div>

      <label class="field">
        <span>spacing (px)</span>
        <input
          type="number"
          value={Number(doc.window.spacing ?? 8)}
          onchange={(e) => onUpdateWindow('spacing', Math.max(0, Math.round(Number((e.currentTarget as HTMLInputElement).value) || 0)))}
        />
      </label>

      <div class="field">
        <span>padding [L, T, R, B]</span>
        <div class="quad">
          {#each [0, 1, 2, 3] as idx}
            <input
              type="number"
              value={Array.isArray(doc.window.padding) ? Number(doc.window.padding[idx] ?? 0) : 12}
              onchange={(e) => updateQuad(doc.window.padding, idx, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateWindow('padding', v))}
            />
          {/each}
        </div>
      </div>

      <label class="field">
        <span>bg (시맨틱 테마 토큰)</span>
        <select
          value={String(doc.window.bg ?? '@color.window_bg')}
          onchange={(e) => onUpdateWindow('bg', (e.currentTarget as HTMLSelectElement).value || undefined)}
        >
          <option value="">(기본)</option>
          {#each schema?.themeTokens ?? [] as tok}
            <option value={`@color.${tok}`}>@color.{tok}</option>
          {/each}
        </select>
      </label>
    {:else if selectedNode}
      <div class="section-badge">
        <span>[{selectedNode.kind}.{selectedNode.id}]</span>
        <span class="type-pill">{selectedNode.type}</span>
      </div>

      <div class="binding-card">
        <div class="bc-row">
          <span class="bc-k">C# 상수</span>
          <code>Ids.{selectedNode.pascalId}</code>
          <span class="slot-tag">slot #{selectedNode.sourceIndex}</span>
        </div>
        <div class="bc-row">
          <span class="bc-k">바인딩 타입</span>
          <code>{selectedNode.bindingHint}</code>
        </div>
      </div>

      <div class="field">
        <span>id (snake_case)</span>
        <div class="inline-btn">
          <input
            type="text"
            bind:value={renameDraft}
            onkeydown={(e) => e.key === 'Enter' && renameDraft !== selectedNode.id && onRenameNode(selectedNode.id, renameDraft)}
          />
          <button
            type="button"
            disabled={!renameDraft || renameDraft === selectedNode.id}
            onclick={() => onRenameNode(selectedNode.id, renameDraft)}
          >변경</button>
        </div>
      </div>

      <div class="pair">
        <label class="field">
          <span>parent</span>
          <select
            value={selectedNode.parentId ?? 'root'}
            onchange={(e) => onUpdateNodeProp(selectedNode.id, 'parent', (e.currentTarget as HTMLSelectElement).value)}
          >
            {#each containerIds as cid}
              <option value={cid}>{cid}</option>
            {/each}
          </select>
        </label>
        <label class="field">
          <span>order</span>
          <input
            type="number"
            value={selectedNode.order}
            onchange={(e) => onUpdateNodeProp(selectedNode.id, 'order', Math.round(Number((e.currentTarget as HTMLInputElement).value) || 0))}
          />
        </label>
      </div>

      <hr class="divider" />

      {#if typeSpec}
        {#each editableProps(typeSpec.props) as prop (prop.name)}
          {@const val = selectedNode.props[prop.name]}
          {#if prop.kind === 'bool'}
            <label class="chk standalone">
              <input
                type="checkbox"
                checked={Boolean(val)}
                onchange={(e) => onUpdateNodeProp(selectedNode.id, prop.name, (e.currentTarget as HTMLInputElement).checked)}
              />
              <span>{prop.name}</span>
            </label>
          {:else if prop.kind === 'enum'}
            <label class="field">
              <span>{prop.name}</span>
              <select
                value={typeof val === 'string' ? val : ''}
                onchange={(e) => {
                  const v = (e.currentTarget as HTMLSelectElement).value;
                  onUpdateNodeProp(selectedNode.id, prop.name, v || undefined);
                }}
              >
                <option value="">(기본)</option>
                {#each prop.enumValues as ev}
                  <option value={ev}>{ev}</option>
                {/each}
              </select>
            </label>
          {:else if prop.kind === 'color'}
            <div class="field">
              <span>{prop.name}</span>
              <div class="color-row">
                <span
                  class="color-dot"
                  style:background={typeof val === 'string' && val.startsWith('@color.')
                    ? palette[val.slice(7) as keyof typeof palette] ?? '#5b8cff'
                    : typeof val === 'string' && val.startsWith('#')
                      ? val.slice(0, 7)
                      : 'transparent'}
                ></span>
                <select
                  value={typeof val === 'string' && val.startsWith('@color.') ? val : ''}
                  onchange={(e) => {
                    const v = (e.currentTarget as HTMLSelectElement).value;
                    onUpdateNodeProp(selectedNode.id, prop.name, v || undefined);
                  }}
                >
                  <option value="">(기본 테마)</option>
                  {#each schema?.themeTokens ?? [] as tok}
                    <option value={`@color.${tok}`}>@color.{tok}</option>
                  {/each}
                </select>
              </div>
            </div>
          {:else if prop.kind === 'integer' || prop.kind === 'number'}
            <label class="field">
              <span>{prop.name}</span>
              <input
                type="number"
                step={prop.kind === 'integer' ? 1 : 'any'}
                value={typeof val === 'number' ? val : ''}
                placeholder="(자동)"
                onchange={(e) => {
                  const raw = (e.currentTarget as HTMLInputElement).value.trim();
                  if (!raw) onUpdateNodeProp(selectedNode.id, prop.name, undefined);
                  else {
                    const num = Number(raw);
                    onUpdateNodeProp(selectedNode.id, prop.name, prop.kind === 'integer' ? Math.round(num) : num);
                  }
                }}
              />
            </label>
          {:else if prop.kind === 'intpair'}
            <div class="field">
              <span>{prop.name} [w, h]</span>
              <div class="pair">
                <input
                  type="number"
                  value={pairVal(val, 0)}
                  onchange={(e) => updatePair(val, 0, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateNodeProp(selectedNode.id, prop.name, v))}
                />
                <input
                  type="number"
                  value={pairVal(val, 1)}
                  onchange={(e) => updatePair(val, 1, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateNodeProp(selectedNode.id, prop.name, v))}
                />
              </div>
            </div>
          {:else if prop.kind === 'intquad'}
            <div class="field">
              <span>{prop.name} [L, T, R, B]</span>
              <div class="quad">
                {#each [0, 1, 2, 3] as idx}
                  <input
                    type="number"
                    value={Array.isArray(val) ? Number(val[idx] ?? 0) : 0}
                    onchange={(e) => updateQuad(val, idx, (e.currentTarget as HTMLInputElement).value, (v) => onUpdateNodeProp(selectedNode.id, prop.name, v))}
                  />
                {/each}
              </div>
            </div>
          {:else if prop.kind === 'textarray'}
            <label class="field">
              <span>{prop.name} (줄바꿈으로 항목 구분)</span>
              <textarea
                rows="3"
                value={Array.isArray(val) ? val.map(String).join('\n') : ''}
                onchange={(e) => {
                  const items = (e.currentTarget as HTMLTextAreaElement).value
                    .split('\n')
                    .map((s) => s.trim())
                    .filter((s) => s.length > 0);
                  onUpdateNodeProp(selectedNode.id, prop.name, items);
                }}
              ></textarea>
            </label>
          {:else if prop.kind === 'noderef'}
            <label class="field">
              <span>{prop.name}</span>
              <select
                value={typeof val === 'string' ? val : ''}
                onchange={(e) => onUpdateNodeProp(selectedNode.id, prop.name, (e.currentTarget as HTMLSelectElement).value || undefined)}
              >
                <option value="">(없음)</option>
                {#each templateLayoutIds as tid}
                  <option value={tid}>{tid}</option>
                {/each}
              </select>
            </label>
          {:else if prop.kind === 'any' && prop.name === 'default'}
            <label class="field">
              <span>default</span>
              {#if selectedNode.type === 'toggle' || selectedNode.type === 'card'}
                <select
                  value={typeof val === 'boolean' ? String(val) : ''}
                  onchange={(e) => {
                    const v = (e.currentTarget as HTMLSelectElement).value;
                    onUpdateNodeProp(selectedNode.id, 'default', v === '' ? undefined : v === 'true');
                  }}
                >
                  <option value="">(미지정)</option>
                  <option value="true">true</option>
                  <option value="false">false</option>
                </select>
              {:else if selectedNode.type === 'color_picker'}
                <div class="color-row">
                  <input
                    type="color"
                    class="native-color"
                    value={typeof val === 'string' && val.startsWith('#') ? val.slice(0, 7) : '#5b8cff'}
                    oninput={(e) => {
                      const hex6 = (e.currentTarget as HTMLInputElement).value.toUpperCase();
                      const alpha = typeof val === 'string' && val.length === 9 ? val.slice(7) : 'FF';
                      onUpdateNodeProp(selectedNode.id, 'default', `${hex6}${alpha}`);
                    }}
                  />
                  <input
                    type="text"
                    value={typeof val === 'string' ? val : '#5B8CFFFF'}
                    onchange={(e) => onUpdateNodeProp(selectedNode.id, 'default', (e.currentTarget as HTMLInputElement).value.trim())}
                  />
                </div>
              {:else}
                <input
                  type="text"
                  value={val !== undefined && val !== null ? String(val) : ''}
                  onchange={(e) => onUpdateNodeProp(selectedNode.id, 'default', parseDefaultForWidget(selectedNode, (e.currentTarget as HTMLInputElement).value))}
                />
              {/if}
            </label>
          {:else if prop.kind === 'expression'}
            <label class="field">
              <span>{prop.name}</span>
              <input
                type="text"
                class="mono"
                placeholder='예: tgl_enabled && dd_mode == 2'
                value={typeof val === 'string' ? val : ''}
                onchange={(e) => {
                  const v = (e.currentTarget as HTMLInputElement).value.trim();
                  onUpdateNodeProp(selectedNode.id, prop.name, v || undefined);
                }}
              />
            </label>
          {:else}
            <div class="field">
              <span>{prop.name}</span>
              <div class="inline-btn">
                <input
                  type="text"
                  list={prop.kind === 'text' ? 'emui-i18n-keys' : undefined}
                  value={typeof val === 'string' ? val : ''}
                  onchange={(e) => {
                    const v = (e.currentTarget as HTMLInputElement).value;
                    onUpdateNodeProp(selectedNode.id, prop.name, v === '' ? undefined : v);
                  }}
                />
                {#if prop.kind === 'text' && typeof val === 'string' && val.length > 0 && !val.startsWith('@')}
                  <button
                    type="button"
                    title="현재 텍스트를 @i18n 키로 추출"
                    onclick={() => {
                      const key = `${selectedNode.id}.${prop.name}`;
                      onAddI18nKey(key, val);
                      onUpdateNodeProp(selectedNode.id, prop.name, `@${key}`);
                    }}
                  >@키</button>
                {/if}
              </div>
            </div>
          {/if}
        {/each}
      {/if}

      <datalist id="emui-i18n-keys">
        {#each allI18nKeys as k}
          <option value={`@${k}`}></option>
        {/each}
      </datalist>

      {#if referenceableWidgets.length > 0}
        <div class="cond-builder">
          <div class="cb-title">조건식 빠른 빌더</div>
          <div class="cb-grid">
            <select bind:value={condProp}>
              {#if selectedNode.kind === 'widget'}
                <option value="enable_if">enable_if</option>
              {/if}
              <option value="visible_if">visible_if</option>
            </select>
            <select bind:value={condTarget}>
              <option value="">대상 위젯...</option>
              {#each referenceableWidgets as w}
                <option value={w.id}>{w.id} ({w.valueType})</option>
              {/each}
            </select>
            <select bind:value={condOp}>
              <option value="==">==</option>
              <option value="!=">!=</option>
              <option value=">">&gt;</option>
              <option value=">=">&gt;=</option>
              <option value="<">&lt;</option>
              <option value="<=">&lt;=</option>
            </select>
            <input type="text" bind:value={condVal} placeholder="값 (true / 0)" />
          </div>
          <button type="button" class="cb-apply" disabled={!condTarget} onclick={applyConditionBuilder}>
            조건식 적용
          </button>
        </div>
      {/if}
    {/if}
  </div>
</div>

<style>
  .inspector {
    display: flex;
    flex-direction: column;
    height: 100%;
    min-height: 0;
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
  .insp-scroll {
    flex: 1;
    overflow-y: auto;
    padding: 10px;
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .section-badge {
    display: flex;
    align-items: center;
    justify-content: space-between;
    font-family: var(--font-mono);
    font-size: 12px;
    font-weight: 700;
    color: #9ec0ff;
    padding: 6px 8px;
    background: rgba(91, 140, 255, 0.12);
    border: 1px solid rgba(91, 140, 255, 0.3);
    border-radius: 6px;
  }
  .type-pill {
    font-size: 10px;
    padding: 1px 6px;
    border-radius: 4px;
    background: var(--studio-surface-3);
    color: var(--studio-text);
  }
  .binding-card {
    background: var(--studio-surface-2);
    border: 1px solid var(--studio-border);
    border-radius: 6px;
    padding: 7px 8px;
    display: flex;
    flex-direction: column;
    gap: 4px;
    font-size: 11px;
  }
  .bc-row {
    display: flex;
    align-items: center;
    gap: 6px;
  }
  .bc-k {
    color: var(--studio-muted);
    min-width: 64px;
  }
  .slot-tag {
    margin-left: auto;
    font-size: 10px;
    color: var(--studio-muted);
    font-family: var(--font-mono);
  }
  .field {
    display: flex;
    flex-direction: column;
    gap: 3px;
    font-size: 11px;
    color: var(--studio-muted);
  }
  .field input,
  .field select,
  .field textarea {
    width: 100%;
    padding: 5px 7px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-2);
    color: var(--studio-text);
    font-size: 12px;
    box-sizing: border-box;
  }
  .field input.mono {
    font-family: var(--font-mono);
  }
  .field input:focus,
  .field select:focus,
  .field textarea:focus {
    outline: none;
    border-color: var(--studio-accent);
  }
  .pair {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 6px;
  }
  .quad {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 4px;
  }
  .field-row {
    display: flex;
    gap: 14px;
    padding: 2px 0;
  }
  .chk {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 12px;
    color: var(--studio-text);
    cursor: pointer;
  }
  .chk.standalone {
    padding: 3px 0;
  }
  .inline-btn {
    display: flex;
    gap: 4px;
  }
  .inline-btn button {
    flex-shrink: 0;
    padding: 4px 8px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-3);
    color: var(--studio-text);
    font-size: 11px;
    cursor: pointer;
  }
  .inline-btn button:disabled {
    opacity: 0.4;
    cursor: default;
  }
  .color-row {
    display: flex;
    align-items: center;
    gap: 6px;
  }
  .color-dot {
    width: 22px;
    height: 22px;
    border-radius: 4px;
    border: 1px solid var(--studio-border);
    flex-shrink: 0;
  }
  .native-color {
    width: 34px !important;
    height: 28px;
    padding: 1px !important;
    cursor: pointer;
  }
  .divider {
    border: none;
    border-top: 1px solid var(--studio-border);
    margin: 4px 0;
  }
  .cond-builder {
    margin-top: 6px;
    padding: 8px;
    border-radius: 6px;
    background: var(--studio-surface-2);
    border: 1px solid var(--studio-border);
    display: flex;
    flex-direction: column;
    gap: 6px;
  }
  .cb-title {
    font-size: 11px;
    font-weight: 600;
    color: var(--studio-muted);
  }
  .cb-grid {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 5px;
  }
  .cb-grid select,
  .cb-grid input {
    padding: 4px 6px;
    border-radius: 4px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    color: var(--studio-text);
    font-size: 11.5px;
  }
  .cb-apply {
    padding: 5px 8px;
    border-radius: 5px;
    border: none;
    background: var(--studio-accent);
    color: #fff;
    font-size: 11.5px;
    font-weight: 600;
    cursor: pointer;
  }
  .cb-apply:disabled {
    opacity: 0.4;
    cursor: default;
  }
  .empty {
    color: var(--studio-muted);
    font-size: 12px;
    text-align: center;
    padding-top: 24px;
  }
</style>
