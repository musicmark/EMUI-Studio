<script lang="ts">
  import type { EmuiDocument } from '../types';

  interface Props {
    doc: EmuiDocument | null;
    onSetEntry: (lang: string, key: string, value: string) => void;
    onAddLang: (lang: string) => void;
    onRemoveLang: (lang: string) => void;
    onAddKey: (key: string, defaultValue: string) => void;
    onRemoveKey: (key: string) => void;
  }

  let { doc, onSetEntry, onAddLang, onRemoveLang, onAddKey, onRemoveKey }: Props = $props();

  let newLang = $state('');
  let newKey = $state('');
  let newVal = $state('');

  let allKeys = $derived.by(() => {
    if (!doc) return [] as string[];
    const set = new Set<string>(doc.i18n.usedKeys);
    for (const l of doc.i18n.languages) {
      for (const k of Object.keys(doc.i18n.tables[l] ?? {})) set.add(k);
    }
    return Array.from(set);
  });

  function submitLang() {
    const tag = newLang.trim().toLowerCase();
    if (!tag) return;
    onAddLang(tag);
    newLang = '';
  }

  function submitKey() {
    const k = newKey.trim();
    if (!k) return;
    onAddKey(k, newVal);
    newKey = '';
    newVal = '';
  }
</script>

<div class="i18n-wrap">
  <div class="i18n-bar">
    <div class="bar-group">
      <input
        type="text"
        placeholder="언어 추가 (예: ja, zh-cn)"
        bind:value={newLang}
        onkeydown={(e) => e.key === 'Enter' && submitLang()}
      />
      <button type="button" onclick={submitLang}>+ 언어</button>
    </div>
    <div class="bar-group">
      <input
        type="text"
        placeholder="새 키 (예: opt.volume)"
        bind:value={newKey}
        onkeydown={(e) => e.key === 'Enter' && submitKey()}
      />
      <input
        type="text"
        placeholder="기본 번역값"
        bind:value={newVal}
        onkeydown={(e) => e.key === 'Enter' && submitKey()}
      />
      <button type="button" onclick={submitKey}>+ 키</button>
    </div>
  </div>

  {#if doc}
    <div class="table-scroll">
      <table>
        <thead>
          <tr>
            <th class="col-key">Key (@key)</th>
            {#each doc.i18n.languages as lang}
              <th>
                <div class="lang-head">
                  <span>{lang} {lang === doc.defaultLang ? '(기본)' : ''}</span>
                  {#if lang !== doc.defaultLang}
                    <button type="button" class="mini-x" title="{lang} 제거" onclick={() => onRemoveLang(lang)}>×</button>
                  {/if}
                </div>
              </th>
            {/each}
            <th class="col-act"></th>
          </tr>
        </thead>
        <tbody>
          {#each allKeys as key (key)}
            {@const used = doc.i18n.usedKeys.includes(key)}
            <tr>
              <td class="key-cell">
                <code>{key}</code>
                {#if used}
                  <span class="used-dot" title="문서에서 참조됨">●</span>
                {/if}
              </td>
              {#each doc.i18n.languages as lang}
                {@const val = doc.i18n.tables[lang]?.[key]}
                {@const missing = used && (val === undefined || val === '')}
                <td class:missing>
                  <input
                    type="text"
                    placeholder={missing ? '번역 누락!' : ''}
                    value={val ?? ''}
                    onchange={(e) => onSetEntry(lang, key, (e.currentTarget as HTMLInputElement).value)}
                  />
                </td>
              {/each}
              <td class="act-cell">
                <button type="button" class="mini-x" title="키 삭제" onclick={() => onRemoveKey(key)}>×</button>
              </td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
  {/if}
</div>

<style>
  .i18n-wrap {
    display: flex;
    flex-direction: column;
    flex: 1;
    min-height: 0;
  }
  .i18n-bar {
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    gap: 10px;
    padding: 8px 12px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
  }
  .bar-group {
    display: flex;
    gap: 6px;
  }
  .bar-group input {
    padding: 4px 8px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    color: var(--studio-text);
    font-size: 12px;
  }
  .bar-group button {
    padding: 4px 10px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-3);
    color: var(--studio-text);
    font-size: 11.5px;
    cursor: pointer;
  }
  .bar-group button:hover {
    border-color: var(--studio-accent);
  }
  .table-scroll {
    flex: 1;
    overflow: auto;
    padding: 10px;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 12px;
  }
  th, td {
    border: 1px solid var(--studio-border);
    padding: 5px 7px;
    text-align: left;
  }
  th {
    background: var(--studio-surface-2);
    color: var(--studio-muted);
    font-weight: 600;
    position: sticky;
    top: 0;
  }
  .col-key { width: 200px; }
  .col-act { width: 32px; }
  .lang-head {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }
  .key-cell {
    font-family: var(--font-mono);
    background: var(--studio-surface-2);
    white-space: nowrap;
  }
  .used-dot {
    color: #5b8cff;
    font-size: 9px;
    margin-left: 5px;
  }
  td.missing {
    background: rgba(240, 180, 41, 0.14);
  }
  td input {
    width: 100%;
    border: none;
    background: transparent;
    color: var(--studio-text);
    font-size: 12px;
    outline: none;
  }
  .act-cell {
    text-align: center;
  }
  .mini-x {
    border: none;
    background: transparent;
    color: var(--studio-muted);
    cursor: pointer;
    font-size: 13px;
  }
  .mini-x:hover {
    color: #ff7c8c;
  }
</style>
