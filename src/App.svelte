<script lang="ts">
  import { onMount } from 'svelte';
  import {
    fetchSchema,
    formatEmui,
    generateSnippet,
    getStartupInfo,
    isTauriRuntime,
    lintEmui,
    pickConfFile,
    pickDirectory,
    pickEmuiFile,
    pushHotReload,
    readTextFile,
    saveEmuiDialog,
    scanProjectDir,
    writeTextFile,
  } from './lib/api';
  import { serializeConf, type EditableConf } from './lib/confSerializer';
  import { serializeEmuiDocument } from './lib/emuiSerializer';
  import {
    createNewEmuiText,
    DEFAULT_CONF_TEXT,
    DEFAULT_EMUI_TEXT,
    defaultPropsForNode,
    prefixForType,
  } from './lib/templates';
  import type {
    CompatResult,
    EmuiDiagnostic,
    EmuiDocument,
    EmuiNode,
    EmuiSchema,
    PreviewThemeName,
    ProjectFiles,
    ResolvedConfig,
    SelectionTarget,
    SnippetResponse,
  } from './lib/types';

  import CanvasPreview from './lib/components/CanvasPreview.svelte';
  import CodeEditor from './lib/components/CodeEditor.svelte';
  import ConfigEditor from './lib/components/ConfigEditor.svelte';
  import DiagnosticsBar from './lib/components/DiagnosticsBar.svelte';
  import HierarchyPanel from './lib/components/HierarchyPanel.svelte';
  import InspectorPanel from './lib/components/InspectorPanel.svelte';
  import PalettePanel from './lib/components/PalettePanel.svelte';
  import SnippetPanel from './lib/components/SnippetPanel.svelte';
  import I18nEditor from './lib/components/I18nEditor.svelte';

  type CenterTab = 'canvas' | 'code' | 'i18n' | 'config' | 'snippet';

  let schema = $state<EmuiSchema | null>(null);
  let emuiPath = $state<string | null>(null);
  let confPath = $state<string | null>(null);
  let projectFiles = $state<ProjectFiles | null>(null);

  let emuiText = $state(DEFAULT_EMUI_TEXT);
  let baselineText = $state(DEFAULT_EMUI_TEXT);
  let confText = $state(DEFAULT_CONF_TEXT);
  let dirty = $state(false);

  let doc = $state<EmuiDocument | null>(null);
  let diagnostics = $state<EmuiDiagnostic[]>([]);
  let resolvedConfig = $state<ResolvedConfig | null>(null);
  let compat = $state<CompatResult | null>(null);
  let snippet = $state<SnippetResponse | null>(null);
  let cliError = $state<string | null>(null);

  let editableConf = $state<EditableConf>({
    mode: 'hub-linked',
    autoDetect: true,
    preset: 'standard',
    controls: {},
    systems: {},
    optimize: {},
  });

  let centerTab = $state<CenterTab>('canvas');
  let selection = $state<SelectionTarget>({ kind: 'window' });
  let previewTheme = $state<PreviewThemeName>('dark');
  let previewLang = $state('en');
  let previewScale = $state(1.0);
  let interactivePreview = $state(true);
  let liveValues = $state<Record<string, boolean | number | string>>({});

  // Snippet options
  let snippetNs = $state('');
  let snippetClass = $state('');
  let snippetModId = $state('');

  // Hot reload state
  let gamePath = $state('');
  let hotReloadModId = $state('com.example.speedmod');
  let autoPushOnSave = $state(false);
  let hotReloadStatus = $state('');

  // Undo / redo stacks
  let undoStack = $state<string[]>([]);
  let redoStack = $state<string[]>([]);

  let lintTimer: ReturnType<typeof setTimeout> | null = null;
  let lintSeq = 0;

  function parseConfToEditable(text: string): EditableConf {
    const out: EditableConf = {
      mode: 'hub-linked',
      autoDetect: false,
      preset: 'none',
      controls: {},
      systems: {},
      optimize: {},
    };
    let section = '';
    for (const rawLine of text.split(/\r?\n/)) {
      const line = rawLine.replace(/#.*$/, '').trim();
      if (!line) continue;
      if (line.startsWith('[') && line.endsWith(']')) {
        section = line.slice(1, -1).trim();
        continue;
      }
      const eq = line.indexOf('=');
      if (eq < 0) continue;
      const key = line.slice(0, eq).trim();
      const val = line.slice(eq + 1).trim();
      if (section === 'emui') {
        if (key === 'mode') out.mode = val.includes('source-embedded') ? 'source-embedded' : 'hub-linked';
        if (key === 'auto_detect_from_emui') out.autoDetect = val === 'true';
      } else if (section === 'preset' && key === 'use') {
        out.preset = val.replace(/^"|"$/g, '');
      } else if (section === 'features.controls') {
        out.controls[key] = val === 'true';
      } else if (section === 'features.systems') {
        out.systems[key] = val === 'true';
      } else if (section === 'optimize') {
        out.optimize[key] = val === 'true';
      }
    }
    return out;
  }

  function initLiveValuesFromDoc(d: EmuiDocument) {
    const next: Record<string, boolean | number | string> = { ...liveValues };
    for (const n of d.nodes) {
      if (n.id in next) continue;
      const def = n.props.default;
      if (n.type === 'toggle' || (n.type === 'card' && n.props.toggleable)) {
        next[n.id] = typeof def === 'boolean' ? def : false;
      } else if (n.type === 'slider' || n.type === 'dropdown' || n.type === 'segmented' || n.type === 'multi_dropdown') {
        next[n.id] = typeof def === 'number' ? def : Number(n.props.min ?? 0);
      } else if (n.type === 'input_field') {
        next[n.id] = n.valueType === 'number' ? Number(def ?? 0) : String(def ?? '');
      }
    }
    liveValues = next;
  }

  function resetLiveValues() {
    liveValues = {};
    if (doc) initLiveValuesFromDoc(doc);
  }

  async function runLintNow() {
    if (!isTauriRuntime()) return;
    const seq = ++lintSeq;
    try {
      const res = await lintEmui({
        emuiText,
        emuiPath,
        confText,
        confPath,
        baselineText,
      });
      if (seq !== lintSeq) return;
      cliError = null;
      doc = res.doc;
      diagnostics = res.diagnostics;
      resolvedConfig = res.config;
      compat = res.compat;
      initLiveValuesFromDoc(res.doc);
      if (res.doc.i18n.languages.length > 0 && !res.doc.i18n.languages.includes(previewLang)) {
        previewLang = res.doc.defaultLang || res.doc.i18n.languages[0];
      }
      if (centerTab === 'snippet') {
        await refreshSnippet();
      }
    } catch (err) {
      if (seq !== lintSeq) return;
      cliError = err instanceof Error ? err.message : String(err);
    }
  }

  function scheduleLint(immediate = false) {
    if (lintTimer) clearTimeout(lintTimer);
    if (immediate) {
      void runLintNow();
    } else {
      lintTimer = setTimeout(() => void runLintNow(), 140);
    }
  }

  async function refreshSnippet() {
    if (!isTauriRuntime()) return;
    try {
      snippet = await generateSnippet({
        emuiText,
        emuiPath,
        relativePath: emuiPath ? `UI/${emuiPath.split(/[\\/]/).pop()}` : 'UI/settings.emui',
        namespace: snippetNs || undefined,
        className: snippetClass || undefined,
        modId: snippetModId || undefined,
      });
    } catch {
      /* ignore */
    }
  }

  function commitEmuiText(nextText: string, recordUndo = true) {
    if (nextText === emuiText) return;
    if (recordUndo) {
      undoStack = [...undoStack.slice(-49), emuiText];
      redoStack = [];
    }
    emuiText = nextText;
    dirty = true;
    scheduleLint();
  }

  function mutateDoc(mutator: (draft: EmuiDocument) => void) {
    if (!doc) return;
    const draft: EmuiDocument = JSON.parse(JSON.stringify(doc));
    mutator(draft);
    const nextText = serializeEmuiDocument(draft);
    commitEmuiText(nextText, true);
    scheduleLint(true);
  }

  function undo() {
    if (undoStack.length === 0) return;
    const prev = undoStack[undoStack.length - 1];
    undoStack = undoStack.slice(0, -1);
    redoStack = [...redoStack, emuiText];
    emuiText = prev;
    dirty = true;
    scheduleLint(true);
  }

  function redo() {
    if (redoStack.length === 0) return;
    const next = redoStack[redoStack.length - 1];
    redoStack = redoStack.slice(0, -1);
    undoStack = [...undoStack, emuiText];
    emuiText = next;
    dirty = true;
    scheduleLint(true);
  }

  function nextUniqueId(d: EmuiDocument, kind: 'layout' | 'widget', type: string): string {
    const existing = new Set(d.nodes.map((n) => n.id));
    const base = prefixForType(kind, type);
    for (let i = 1; ; i++) {
      const cand = `${base}_${i}`;
      if (!existing.has(cand)) return cand;
    }
  }

  function targetParentForAdd(): string {
    if (doc && selection.kind === 'node') {
      const selId = selection.id;
      const sel = doc.nodes.find((n) => n.id === selId);
      if (sel?.isContainer) return sel.id;
      if (sel?.parentId) return sel.parentId;
    }
    return 'root';
  }

  function addNode(kind: 'layout' | 'widget', type: string, explicitParent?: string) {
    if (!doc) return;
    const parentId = explicitParent ?? targetParentForAdd();
    let createdId = '';
    mutateDoc((d) => {
      createdId = nextUniqueId(d, kind, type);
      const props = defaultPropsForNode(kind, type, parentId);
      const newNode: EmuiNode = {
        kind,
        id: createdId,
        pascalId: '',
        type,
        parentId,
        order: 0,
        sourceIndex: d.nodes.length,
        line: 0,
        isContainer: kind === 'layout' || type === 'card',
        isTemplate: parentId === 'template',
        valueType: 'none',
        isIntegerValue: false,
        bindingHint: '',
        children: [],
        props,
      };
      d.nodes.push(newNode);
    });
    if (createdId) selection = { kind: 'node', id: createdId };
  }

  function deleteNode(nodeId: string) {
    mutateDoc((d) => {
      const toRemove = new Set<string>([nodeId]);
      let changed = true;
      while (changed) {
        changed = false;
        for (const n of d.nodes) {
          if (n.parentId && toRemove.has(n.parentId) && !toRemove.has(n.id)) {
            toRemove.add(n.id);
            changed = true;
          }
        }
      }
      d.nodes = d.nodes.filter((n) => !toRemove.has(n.id));
    });
    if (selection.kind === 'node' && selection.id === nodeId) {
      selection = { kind: 'window' };
    }
  }

  function duplicateNode(nodeId: string) {
    if (!doc) return;
    const src = doc.nodes.find((n) => n.id === nodeId);
    if (!src) return;
    let newId = '';
    mutateDoc((d) => {
      newId = nextUniqueId(d, src.kind, src.type);
      const clone: EmuiNode = JSON.parse(JSON.stringify(src));
      clone.id = newId;
      clone.children = [];
      d.nodes.push(clone);
    });
    if (newId) selection = { kind: 'node', id: newId };
  }

  function reorderNode(nodeId: string, delta: -1 | 1) {
    mutateDoc((d) => {
      const node = d.nodes.find((n) => n.id === nodeId);
      if (!node) return;
      const nextOrder = (Number(node.props.order ?? 0) || 0) + delta;
      node.order = nextOrder;
      if (nextOrder === 0) delete node.props.order;
      else node.props.order = nextOrder;
    });
  }

  function renameNode(oldId: string, rawNewId: string) {
    const newId = rawNewId.trim();
    if (!/^[a-z][a-z0-9_]*$/.test(newId) || newId === 'root' || newId === 'template') {
      hotReloadStatus = 'ID는 소문자 snake_case ([a-z][a-z0-9_]*)여야 합니다.';
      return;
    }
    if (doc?.nodes.some((n) => n.id === newId)) {
      hotReloadStatus = `이미 존재하는 ID입니다: ${newId}`;
      return;
    }
    mutateDoc((d) => {
      for (const n of d.nodes) {
        if (n.id === oldId) n.id = newId;
        if (n.parentId === oldId) {
          n.parentId = newId;
          n.props.parent = newId;
        }
        if (n.props.template === oldId) n.props.template = newId;
        for (const exprKey of ['enable_if', 'visible_if']) {
          if (typeof n.props[exprKey] === 'string') {
            n.props[exprKey] = (n.props[exprKey] as string).replace(
              new RegExp(`\\b${oldId}\\b`, 'g'),
              newId
            );
          }
        }
      }
    });
    selection = { kind: 'node', id: newId };
  }

  function updateNodeProp(nodeId: string, key: string, value: unknown) {
    mutateDoc((d) => {
      const n = d.nodes.find((x) => x.id === nodeId);
      if (!n) return;
      if (value === undefined) {
        delete n.props[key];
      } else {
        n.props[key] = value;
      }
      if (key === 'parent' && typeof value === 'string') n.parentId = value;
      if (key === 'order') n.order = typeof value === 'number' ? value : 0;
    });
  }

  function updateWindowProp(key: string, value: unknown) {
    mutateDoc((d) => {
      if (value === undefined) delete d.window[key];
      else d.window[key] = value;
    });
  }

  function updateMeta(patch: Partial<{ docId: string; defaultLang: string; i18nDir: string | null }>) {
    mutateDoc((d) => {
      if (patch.docId !== undefined) d.docId = patch.docId;
      if (patch.defaultLang !== undefined) d.defaultLang = patch.defaultLang;
      if (patch.i18nDir !== undefined) d.i18nDir = patch.i18nDir;
    });
  }

  function setI18nEntry(lang: string, key: string, value: string) {
    mutateDoc((d) => {
      if (!d.i18n.languages.includes(lang)) d.i18n.languages.push(lang);
      if (!d.i18n.tables[lang]) d.i18n.tables[lang] = {};
      d.i18n.tables[lang][key] = value;
    });
  }

  function addI18nLang(lang: string) {
    mutateDoc((d) => {
      if (d.i18n.languages.includes(lang)) return;
      d.i18n.languages.push(lang);
      d.i18n.tables[lang] = {};
    });
  }

  function removeI18nLang(lang: string) {
    mutateDoc((d) => {
      d.i18n.languages = d.i18n.languages.filter((l) => l !== lang);
      delete d.i18n.tables[lang];
    });
  }

  function addI18nKey(key: string, defaultValue: string) {
    mutateDoc((d) => {
      const def = d.defaultLang || 'en';
      if (!d.i18n.languages.includes(def)) d.i18n.languages.push(def);
      if (!d.i18n.tables[def]) d.i18n.tables[def] = {};
      d.i18n.tables[def][key] = defaultValue;
    });
  }

  function removeI18nKey(key: string) {
    mutateDoc((d) => {
      for (const l of d.i18n.languages) {
        if (d.i18n.tables[l]) delete d.i18n.tables[l][key];
      }
    });
  }

  function updateConf(next: EditableConf) {
    editableConf = next;
    confText = serializeConf(next);
    scheduleLint(true);
  }

  function quickEnableControl(feature: string) {
    updateConf({
      ...editableConf,
      controls: { ...editableConf.controls, [feature]: true },
    });
    hotReloadStatus = `emui.conf에서 '${feature}' 피처를 활성화했습니다.`;
  }

  async function doFormat() {
    if (!isTauriRuntime()) return;
    try {
      const res = await formatEmui(emuiText, emuiPath);
      if (!res.hasErrors) {
        commitEmuiText(res.formatted, true);
        scheduleLint(true);
        hotReloadStatus = 'emui-cli format 적용 완료';
      }
    } catch (err) {
      hotReloadStatus = `포맷 실패: ${err}`;
    }
  }

  async function openEmuiFromPath(path: string) {
    const content = await readTextFile(path);
    emuiPath = path;
    emuiText = content;
    baselineText = content;
    dirty = false;
    undoStack = [];
    redoStack = [];
    liveValues = {};
    selection = { kind: 'window' };
    await runLintNow();
    if (doc?.docId) {
      hotReloadModId = doc.docId.endsWith('.settings') ? doc.docId.slice(0, -9) : doc.docId;
    }
    hotReloadStatus = `열림: ${path.split(/[\\/]/).pop()}`;
  }

  async function handleOpenEmui() {
    const p = await pickEmuiFile();
    if (p) await openEmuiFromPath(p);
  }

  async function handleOpenProject() {
    const dir = await pickDirectory('모드 프로젝트 폴더 선택');
    if (!dir) return;
    const files = await scanProjectDir(dir);
    projectFiles = files;
    if (files.confFile) {
      confPath = files.confFile;
      confText = await readTextFile(files.confFile);
      editableConf = parseConfToEditable(confText);
    }
    if (files.emuiFiles.length > 0) {
      await openEmuiFromPath(files.emuiFiles[0]);
    }
  }

  async function handleOpenConf() {
    const p = await pickConfFile();
    if (!p) return;
    confPath = p;
    confText = await readTextFile(p);
    editableConf = parseConfToEditable(confText);
    scheduleLint(true);
  }

  function handleNewEmui() {
    emuiPath = null;
    const fresh = createNewEmuiText();
    emuiText = fresh;
    baselineText = fresh;
    dirty = true;
    undoStack = [];
    redoStack = [];
    liveValues = {};
    selection = { kind: 'window' };
    scheduleLint(true);
  }

  async function handleSave(saveAs = false) {
    if (!isTauriRuntime()) return;
    let target = saveAs ? null : emuiPath;
    if (!target) {
      target = await saveEmuiDialog(emuiPath);
      if (!target) return;
      emuiPath = target;
    }
    await writeTextFile(target, emuiText);
    dirty = false;
    hotReloadStatus = `저장 완료: ${target.split(/[\\/]/).pop()}`;
    if (autoPushOnSave && gamePath && hotReloadModId) {
      await handlePushHotReload();
    }
  }

  async function handleSaveConf() {
    if (!isTauriRuntime()) return;
    let target = confPath;
    if (!target && emuiPath) {
      const dir = emuiPath.replace(/[\\/][^\\/]+$/, '');
      target = `${dir}\\emui.conf`;
    }
    if (!target) {
      const dir = await pickDirectory('emui.conf 저장 폴더 선택');
      if (!dir) return;
      target = `${dir}\\emui.conf`;
    }
    confPath = target;
    await writeTextFile(target, confText);
    hotReloadStatus = `emui.conf 저장 완료: ${target}`;
  }

  async function handlePushHotReload() {
    if (!isTauriRuntime()) return;
    if (diagnostics.some((d) => d.severity === 'error')) {
      hotReloadStatus = '오류가 있어 핫리로드 전송을 중단했습니다.';
      return;
    }
    try {
      const dest = await pushHotReload(gamePath, hotReloadModId, emuiText);
      hotReloadStatus = `핫리로드 전송 완료 → ${dest.split(/[\\/]/).pop()}`;
    } catch (err) {
      hotReloadStatus = `핫리로드 실패: ${err}`;
    }
  }

  async function handlePickGamePath() {
    const dir = await pickDirectory('ADOFAI 설치 폴더 선택');
    if (dir) gamePath = dir;
  }

  function handleJumpDiagnostic(d: EmuiDiagnostic) {
    if (d.file && d.file.endsWith('emui.conf')) {
      centerTab = 'config';
      return;
    }
    if (doc && d.line > 0) {
      let best: EmuiNode | null = null;
      for (const n of doc.nodes) {
        if (n.line <= d.line && (!best || n.line > best.line)) best = n;
      }
      if (best) selection = { kind: 'node', id: best.id };
    }
    centerTab = 'code';
  }

  function handleGlobalKeydown(e: KeyboardEvent) {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
      e.preventDefault();
      void handleSave(e.shiftKey);
    } else if ((e.ctrlKey || e.metaKey) && !e.shiftKey && e.key.toLowerCase() === 'z' && centerTab !== 'code') {
      e.preventDefault();
      undo();
    } else if ((e.ctrlKey || e.metaKey) && (e.key.toLowerCase() === 'y' || (e.shiftKey && e.key.toLowerCase() === 'z')) && centerTab !== 'code') {
      e.preventDefault();
      redo();
    }
  }

  $effect(() => {
    if (centerTab === 'snippet') {
      void refreshSnippet();
    }
  });

  onMount(async () => {
    editableConf = parseConfToEditable(confText);
    if (!isTauriRuntime()) {
      cliError = '브라우저 미리보기 모드입니다. 전체 기능(emui-cli·파일 입출력·핫리로드)은 Tauri 데스크톱 앱에서 실행하세요.';
      return;
    }
    try {
      schema = await fetchSchema();
      const startup = await getStartupInfo();
      if (startup.gamePath) gamePath = startup.gamePath;
      if (startup.confPath) {
        confPath = startup.confPath;
        confText = await readTextFile(startup.confPath);
        editableConf = parseConfToEditable(confText);
      }
      if (startup.emuiPath) {
        await openEmuiFromPath(startup.emuiPath);
      } else {
        await runLintNow();
      }
    } catch (err) {
      cliError = err instanceof Error ? err.message : String(err);
    }
  });
</script>

<svelte:window onkeydown={handleGlobalKeydown} />

<div class="studio-shell">
  <header class="toolbar">
    <div class="brand">
      <span class="logo-dot"></span>
      <strong>EMUI Studio</strong>
      <span class="file-badge" title={emuiPath ?? '새 문서'}>
        {emuiPath ? emuiPath.split(/[\\/]/).pop() : 'untitled.emui'}{dirty ? ' *' : ''}
      </span>
    </div>

    <div class="tool-group">
      <button type="button" onclick={handleNewEmui}>새로 만들기</button>
      <button type="button" onclick={handleOpenEmui}>.emui 열기</button>
      <button type="button" onclick={handleOpenProject}>프로젝트 폴더</button>
      <button type="button" onclick={handleOpenConf}>emui.conf</button>
      <button type="button" class="primary" onclick={() => handleSave(false)}>저장</button>
      {#if projectFiles && projectFiles.emuiFiles.length > 1}
        <select
          class="proj-select"
          value={emuiPath ?? ''}
          onchange={(e) => openEmuiFromPath((e.currentTarget as HTMLSelectElement).value)}
        >
          {#each projectFiles.emuiFiles as f}
            <option value={f}>{f.replace(projectFiles.root, '').replace(/^[\\/]/, '')}</option>
          {/each}
        </select>
      {/if}
    </div>

    <div class="tab-switcher">
      <button type="button" class:active={centerTab === 'canvas'} onclick={() => (centerTab = 'canvas')}>캔버스</button>
      <button type="button" class:active={centerTab === 'code'} onclick={() => (centerTab = 'code')}>.emui 코드</button>
      <button type="button" class:active={centerTab === 'i18n'} onclick={() => (centerTab = 'i18n')}>i18n</button>
      <button type="button" class:active={centerTab === 'config'} onclick={() => (centerTab = 'config')}>emui.conf</button>
      <button type="button" class:active={centerTab === 'snippet'} onclick={() => (centerTab = 'snippet')}>C# 스니펫</button>
    </div>

    <div class="preview-controls">
      <select title="프리뷰 테마" bind:value={previewTheme}>
        <option value="dark">Dark</option>
        <option value="light">Light</option>
        <option value="overlayer">Overlayer</option>
      </select>
      <select title="프리뷰 언어" bind:value={previewLang}>
        {#each doc?.i18n.languages ?? ['en'] as l}
          <option value={l}>{l}</option>
        {/each}
      </select>
      <select title="배율" bind:value={previewScale}>
        <option value={0.75}>75%</option>
        <option value={1}>100%</option>
        <option value={1.25}>125%</option>
      </select>
      <button
        type="button"
        class:toggle-on={interactivePreview}
        title="실시간 enable_if / visible_if 시뮬레이션 전환"
        onclick={() => (interactivePreview = !interactivePreview)}
      >
        {interactivePreview ? '시뮬 ON' : '편집 뷰'}
      </button>
      <button type="button" class="hr-btn" onclick={handlePushHotReload} title="ADOFAI HotReload 폴더로 전송">
        ⚡ 핫리로드
      </button>
    </div>
  </header>

  {#if cliError}
    <div class="error-banner">{cliError}</div>
  {/if}

  <div class="main-body">
    <aside class="left-pane">
      <HierarchyPanel
        {doc}
        {selection}
        onSelect={(t) => (selection = t)}
        onReorder={reorderNode}
        onDelete={deleteNode}
        onDuplicate={duplicateNode}
      />
      <PalettePanel
        {schema}
        config={resolvedConfig}
        onAdd={(kind, type) => addNode(kind, type)}
        onEnableFeature={quickEnableControl}
      />
    </aside>

    <main class="center-pane">
      {#if centerTab === 'canvas'}
        <CanvasPreview
          {doc}
          themeName={previewTheme}
          lang={previewLang}
          scale={previewScale}
          {selection}
          interactive={interactivePreview}
          {liveValues}
          onSelect={(t) => (selection = t)}
          onLiveChange={(id, val) => (liveValues = { ...liveValues, [id]: val })}
          onResetLive={resetLiveValues}
          onDropPalette={(kind, type, parentId) => addNode(kind, type, parentId)}
        />
      {:else if centerTab === 'code'}
        <CodeEditor
          text={emuiText}
          {diagnostics}
          onChange={(next) => commitEmuiText(next, true)}
          onFormat={doFormat}
        />
      {:else if centerTab === 'i18n'}
        <I18nEditor
          {doc}
          onSetEntry={setI18nEntry}
          onAddLang={addI18nLang}
          onRemoveLang={removeI18nLang}
          onAddKey={addI18nKey}
          onRemoveKey={removeI18nKey}
        />
      {:else if centerTab === 'config'}
        <ConfigEditor
          {schema}
          conf={editableConf}
          resolved={resolvedConfig}
          {confPath}
          onChangeConf={updateConf}
          onSaveConf={handleSaveConf}
        />
      {:else}
        <SnippetPanel
          {snippet}
          namespaceOverride={snippetNs}
          classNameOverride={snippetClass}
          modIdOverride={snippetModId}
          onUpdateOptions={(o) => {
            snippetNs = o.namespace;
            snippetClass = o.className;
            snippetModId = o.modId;
            void refreshSnippet();
          }}
        />
      {/if}

      <DiagnosticsBar
        {diagnostics}
        {compat}
        {gamePath}
        {hotReloadModId}
        {autoPushOnSave}
        {hotReloadStatus}
        onPickGamePath={handlePickGamePath}
        onUpdateHotReload={(p) => {
          if (p.gamePath !== undefined) gamePath = p.gamePath;
          if (p.modId !== undefined) hotReloadModId = p.modId;
          if (p.autoPush !== undefined) autoPushOnSave = p.autoPush;
        }}
        onPushNow={handlePushHotReload}
        onResetBaseline={() => {
          baselineText = emuiText;
          scheduleLint(true);
          hotReloadStatus = '핫리로드 기준선을 현재 문서로 갱신했습니다.';
        }}
        onJumpDiagnostic={handleJumpDiagnostic}
      />
    </main>

    <aside class="right-pane">
      <InspectorPanel
        {doc}
        {schema}
        {selection}
        themeName={previewTheme}
        onUpdateMeta={updateMeta}
        onUpdateWindow={updateWindowProp}
        onUpdateNodeProp={updateNodeProp}
        onRenameNode={renameNode}
        onAddI18nKey={addI18nKey}
      />
    </aside>
  </div>
</div>

<style>
  .studio-shell {
    display: flex;
    flex-direction: column;
    width: 100%;
    height: 100%;
    overflow: hidden;
  }
  .toolbar {
    height: 44px;
    padding: 0 12px;
    display: flex;
    align-items: center;
    gap: 12px;
    background: var(--studio-surface-2);
    border-bottom: 1px solid var(--studio-border);
    flex-shrink: 0;
  }
  .brand {
    display: flex;
    align-items: center;
    gap: 7px;
    font-size: 13px;
    white-space: nowrap;
  }
  .logo-dot {
    width: 10px;
    height: 10px;
    border-radius: 3px;
    background: linear-gradient(135deg, #5b8cff, #a78bfa);
  }
  .file-badge {
    font-family: var(--font-mono);
    font-size: 11px;
    padding: 2px 7px;
    border-radius: 4px;
    background: var(--studio-surface-1);
    border: 1px solid var(--studio-border);
    color: var(--studio-muted);
    max-width: 160px;
    overflow: hidden;
    text-overflow: ellipsis;
  }
  .tool-group,
  .preview-controls {
    display: flex;
    align-items: center;
    gap: 5px;
  }
  .tool-group button,
  .preview-controls button,
  .preview-controls select,
  .proj-select {
    padding: 4px 9px;
    border-radius: 5px;
    border: 1px solid var(--studio-border);
    background: var(--studio-surface-3);
    color: var(--studio-text);
    font-size: 11.5px;
    cursor: pointer;
  }
  .tool-group button:hover,
  .preview-controls button:hover {
    border-color: var(--studio-accent);
  }
  .tool-group button.primary {
    border-color: var(--studio-accent);
    background: var(--studio-accent);
    color: #fff;
    font-weight: 600;
  }
  .tab-switcher {
    display: flex;
    margin: 0 auto;
    border: 1px solid var(--studio-border);
    border-radius: 6px;
    overflow: hidden;
    background: var(--studio-surface-1);
  }
  .tab-switcher button {
    border: none;
    padding: 5px 11px;
    background: transparent;
    color: var(--studio-muted);
    font-size: 11.5px;
    font-weight: 600;
    cursor: pointer;
  }
  .tab-switcher button.active {
    background: var(--studio-accent);
    color: #fff;
  }
  .preview-controls button.toggle-on {
    border-color: #38c97a;
    background: rgba(56, 201, 122, 0.2);
    color: #6ee7b7;
  }
  .preview-controls button.hr-btn {
    border-color: rgba(240, 180, 41, 0.5);
    background: rgba(240, 180, 41, 0.14);
    color: #f6c453;
    font-weight: 600;
  }
  .error-banner {
    padding: 6px 14px;
    background: rgba(229, 83, 101, 0.2);
    border-bottom: 1px solid rgba(229, 83, 101, 0.45);
    color: #ffa3ae;
    font-size: 12px;
  }
  .main-body {
    flex: 1;
    display: flex;
    min-height: 0;
    overflow: hidden;
  }
  .left-pane {
    width: 260px;
    min-width: 220px;
    display: flex;
    flex-direction: column;
    border-right: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    flex-shrink: 0;
  }
  .center-pane {
    flex: 1;
    display: flex;
    flex-direction: column;
    min-width: 0;
    min-height: 0;
  }
  .right-pane {
    width: 300px;
    min-width: 260px;
    border-left: 1px solid var(--studio-border);
    background: var(--studio-surface-1);
    flex-shrink: 0;
  }
</style>
