export type Severity = 'info' | 'warning' | 'error';

export interface EmuiDiagnostic {
  code: string;
  severity: Severity;
  message: string;
  file: string | null;
  line: number;
  column: number;
}

export type PropKind =
  | 'string'
  | 'text'
  | 'color'
  | 'bool'
  | 'integer'
  | 'number'
  | 'intpair'
  | 'intquad'
  | 'textarray'
  | 'expression'
  | 'enum'
  | 'any'
  | 'noderef';

export interface PropSpec {
  name: string;
  kind: PropKind;
  enumValues: string[];
}

export interface TypeSpec {
  name: string;
  kind: 'layout' | 'widget';
  featureFlag: string | null;
  isContainer: boolean;
  ordinal: number;
  props: PropSpec[];
}

export interface EmuiSchema {
  layoutTypes: TypeSpec[];
  widgetTypes: TypeSpec[];
  metaProps: PropSpec[];
  windowProps: PropSpec[];
  themeTokens: string[];
  controls: string[];
  systems: string[];
  optimizeDefaults: Record<string, boolean>;
  hostGlobalOptimize: string[];
  presets: Record<string, string[]>;
}

export interface EmuiNode {
  kind: 'layout' | 'widget';
  id: string;
  pascalId: string;
  type: string;
  parentId: string | null;
  order: number;
  sourceIndex: number;
  line: number;
  isContainer: boolean;
  isTemplate: boolean;
  valueType: 'none' | 'bool' | 'number' | 'string';
  isIntegerValue: boolean;
  bindingHint: string;
  children: string[];
  props: Record<string, unknown>;
}

export interface EmuiI18n {
  languages: string[];
  usedKeys: string[];
  tables: Record<string, Record<string, string>>;
}

export interface EmuiDocument {
  format: number;
  docId: string;
  defaultLang: string;
  i18nDir: string | null;
  window: Record<string, unknown>;
  nodes: EmuiNode[];
  roots: string[];
  templates: string[];
  i18n: EmuiI18n;
  usedControls: string[];
  usedSystems: string[];
}

export interface FeatureState {
  enabled: boolean;
  source: 'unset' | 'preset' | 'config' | 'project' | 'autodetect';
  explicit: boolean;
}

export interface ResolvedConfig {
  mode: 'hub-linked' | 'source-embedded';
  preset: string;
  autoDetect: boolean;
  controls: Record<string, FeatureState>;
  systems: Record<string, FeatureState>;
  optimize: Record<string, FeatureState>;
  defines: string[];
}

export interface CompatResult {
  compatible: boolean;
  reason: string | null;
}

export interface LintResponse {
  doc: EmuiDocument;
  diagnostics: EmuiDiagnostic[];
  hasErrors: boolean;
  config: ResolvedConfig | null;
  compat: CompatResult | null;
}

export interface SnippetResponse {
  code: string;
  className: string;
  modId: string;
  diagnostics: EmuiDiagnostic[];
  hasErrors: boolean;
}

export interface FormatResponse {
  formatted: string;
  diagnostics: EmuiDiagnostic[];
  hasErrors: boolean;
}

export interface ProjectFiles {
  root: string;
  emuiFiles: string[];
  confFile: string | null;
}

export interface StartupInfo {
  emuiPath: string | null;
  confPath: string | null;
  gamePath: string | null;
  cliPath: string | null;
}

export type PreviewThemeName = 'dark' | 'light' | 'overlayer';
export type SelectionTarget =
  | { kind: 'window' }
  | { kind: 'meta' }
  | { kind: 'node'; id: string };
