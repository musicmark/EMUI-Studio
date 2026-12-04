<script lang="ts">
  import type { SnippetResponse } from '../types';

  interface Props {
    snippet: SnippetResponse | null;
    namespaceOverride: string;
    classNameOverride: string;
    modIdOverride: string;
    onUpdateOptions: (opts: { namespace: string; className: string; modId: string }) => void;
  }

  let { snippet, namespaceOverride, classNameOverride, modIdOverride, onUpdateOptions }: Props = $props();
  let copied = $state(false);

  async function copyCode() {
    if (!snippet) return;
    await navigator.clipboard.writeText(snippet.code);
    copied = true;
    setTimeout(() => (copied = false), 1500);
  }
</script>

<div class="snip-wrap">
  <div class="snip-bar">
    <div class="opts">
      <label>
        <span>Namespace</span>
        <input
          type="text"
          placeholder="자동 유도"
          value={namespaceOverride}
          onchange={(e) => onUpdateOptions({
            namespace: (e.currentTarget as HTMLInputElement).value.trim(),
            className: classNameOverride,
            modId: modIdOverride,
          })}
        />
      </label>
      <label>
        <span>Class</span>
        <input
          type="text"
          placeholder={snippet?.className ?? 'ModSettings'}
          value={classNameOverride}
          onchange={(e) => onUpdateOptions({
            namespace: namespaceOverride,
            className: (e.currentTarget as HTMLInputElement).value.trim(),
            modId: modIdOverride,
          })}
        />
      </label>
      <label>
        <span>ModId</span>
        <input
          type="text"
          placeholder={snippet?.modId ?? 'com.example.mod'}
          value={modIdOverride}
          onchange={(e) => onUpdateOptions({
            namespace: namespaceOverride,
            className: classNameOverride,
            modId: (e.currentTarget as HTMLInputElement).value.trim(),
          })}
        />
      </label>
    </div>
    <button type="button" class="copy-btn" onclick={copyCode}>
      {copied ? '복사됨!' : 'C# 코드 복사'}
    </button>
  </div>

  <pre class="code-view"><code>{snippet?.code ?? '// 스니펫 생성 중...'}</code></pre>
</div>

<style>
  .snip-wrap {
    display: flex;
    flex-direction: column;
    flex: 1;
    min-height: 0;
  }
  .snip-bar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
    padding: 8px 12px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
  }
  .opts {
    display: flex;
    flex-wrap: wrap;
    gap: 10px;
  }
  .opts label {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 11.5px;
    color: var(--studio-muted);
  }
  .opts input {
    padding: 4px 8px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    color: var(--studio-text);
    font-size: 12px;
    width: 150px;
    font-family: var(--font-mono);
  }
  .copy-btn {
    padding: 5px 12px;
    border-radius: 5px;
    border: none;
    background: var(--studio-accent);
    color: #fff;
    font-size: 12px;
    font-weight: 600;
    cursor: pointer;
  }
  .code-view {
    flex: 1;
    margin: 0;
    padding: 14px 16px;
    overflow: auto;
    background: #101219;
    color: #dfe6f7;
    font-family: var(--font-mono);
    font-size: 12.5px;
    line-height: 1.55;
  }
</style>
