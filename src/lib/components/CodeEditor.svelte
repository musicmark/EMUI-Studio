<script lang="ts">
  import type { EmuiDiagnostic } from '../types';

  interface Props {
    text: string;
    diagnostics: EmuiDiagnostic[];
    onChange: (next: string) => void;
    onFormat: () => void;
  }

  let { text, diagnostics, onChange, onFormat }: Props = $props();

  let lines = $derived(text.split('\n'));
  let errorLines = $derived(
    new Set(diagnostics.filter((d) => d.severity === 'error' && d.line > 0).map((d) => d.line))
  );
  let warnLines = $derived(
    new Set(diagnostics.filter((d) => d.severity === 'warning' && d.line > 0).map((d) => d.line))
  );

  let gutterEl: HTMLDivElement | undefined = $state();
  function syncScroll(e: Event) {
    if (gutterEl) gutterEl.scrollTop = (e.currentTarget as HTMLTextAreaElement).scrollTop;
  }
</script>

<div class="code-wrap">
  <div class="code-bar">
    <span class="code-info">TOML 1.0 서브셋 (.emui) · {lines.length}줄</span>
    <button type="button" class="btn-sm" onclick={onFormat}>정규 포맷팅 (emui-cli format)</button>
  </div>
  <div class="editor-area">
    <div class="gutter" bind:this={gutterEl}>
      {#each lines as _, i}
        <div
          class="ln"
          class:err={errorLines.has(i + 1)}
          class:warn={!errorLines.has(i + 1) && warnLines.has(i + 1)}
        >
          {i + 1}
        </div>
      {/each}
    </div>
    <textarea
      class="source"
      spellcheck="false"
      value={text}
      onscroll={syncScroll}
      oninput={(e) => onChange((e.currentTarget as HTMLTextAreaElement).value)}
    ></textarea>
  </div>
</div>

<style>
  .code-wrap {
    display: flex;
    flex-direction: column;
    flex: 1;
    min-height: 0;
  }
  .code-bar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 6px 12px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
    font-size: 11.5px;
    color: var(--studio-muted);
  }
  .btn-sm {
    padding: 4px 10px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-3);
    color: var(--studio-text);
    font-size: 11.5px;
    cursor: pointer;
  }
  .btn-sm:hover {
    border-color: var(--studio-accent);
  }
  .editor-area {
    display: flex;
    flex: 1;
    min-height: 0;
    background: #11131a;
  }
  .gutter {
    width: 46px;
    overflow: hidden;
    padding: 12px 6px;
    text-align: right;
    background: #0d0f15;
    border-right: 1px solid var(--studio-border);
    font-family: var(--font-mono);
    font-size: 12.5px;
    line-height: 1.55;
    color: #5a6275;
    user-select: none;
  }
  .ln.err {
    color: #ff6b7d;
    font-weight: 700;
  }
  .ln.warn {
    color: #f0b429;
  }
  .source {
    flex: 1;
    padding: 12px;
    border: none;
    outline: none;
    resize: none;
    background: transparent;
    color: #e4e9f5;
    font-family: var(--font-mono);
    font-size: 12.5px;
    line-height: 1.55;
    tab-size: 2;
    white-space: pre;
    overflow: auto;
  }
</style>
