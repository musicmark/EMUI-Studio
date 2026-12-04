export const DEFAULT_EMUI_TEXT = `# EMUI Layout File
[meta]
format = 1
id = "com.example.speedmod.settings"
default_lang = "en"

[window]
title = "@title"
size = [520, 440]
min_size = [380, 300]
resizable = true
scroll = true
padding = [12, 12, 12, 12]
spacing = 8
bg = "@color.window_bg"

[layout.row_header]
parent = "root"
type = "row"
spacing = 8

[widget.tgl_enabled]
parent = "row_header"
type = "toggle"
label = "@opt.enabled"
default = true

[widget.btn_reset]
parent = "row_header"
type = "button"
label = "@btn.reset"
tooltip = "@tip.reset"
accent = "@color.danger"

[widget.sep_main]
parent = "root"
type = "separator"
color = "@color.border"

[widget.sld_speed]
parent = "root"
type = "slider"
label = "@opt.speed"
min = 0.5
max = 2.0
step = 0.05
format = "F2"
default = 1.0
math_eval = true
enable_if = "tgl_enabled"
visible_if = "tgl_enabled"

[widget.dd_mode]
parent = "root"
type = "dropdown"
label = "@opt.mode"
options = ["@mode.normal", "@mode.strict", "@mode.custom"]
default = 0
enable_if = "tgl_enabled"

[widget.card_advanced]
parent = "root"
type = "card"
title = "@sec.advanced"
collapsible = true
default_open = false
visible_if = "tgl_enabled && dd_mode == 2"

[widget.inp_tag]
parent = "card_advanced"
type = "input_field"
label = "@opt.custom_tag"
placeholder = "@opt.custom_tag_ph"
default = "custom"

[i18n.en]
title = "Speed Mod Settings"
opt.enabled = "Enable Mod"
opt.speed = "Playback Speed"
opt.mode = "Mode"
mode.normal = "Normal"
mode.strict = "Strict"
mode.custom = "Custom"
sec.advanced = "Advanced"
opt.custom_tag = "Profile Tag"
opt.custom_tag_ph = "Enter tag..."
btn.reset = "Reset"
tip.reset = "Restore all defaults"

[i18n.ko]
title = "배속 모드 설정"
opt.enabled = "모드 활성화"
opt.speed = "재생 배속"
opt.mode = "모드"
mode.normal = "일반"
mode.strict = "엄격"
mode.custom = "사용자 지정"
sec.advanced = "고급 설정"
opt.custom_tag = "프로필 태그"
opt.custom_tag_ph = "태그 입력..."
btn.reset = "초기화"
tip.reset = "모든 설정을 기본값으로 되돌립니다"
`;

export const DEFAULT_CONF_TEXT = `# EMUI Compile-Time Configuration (emui.conf)
[emui]
format = 1
mode = "hub-linked"
auto_detect_from_emui = true

[preset]
use = "standard"

[features.controls]
card = true
virtual_list = false
color_picker = false

[features.systems]
tween = false
i18n = true
math_eval = true
profiles = false
undo_redo = false

[optimize]
lazy_mount = true
unmount_on_close = true
static_codegen = true
binary_layout = false
object_pool = true
sub_canvas_per_window = true
`;

export function createNewEmuiText(): string {
  return `[meta]
format = 1
id = "com.example.mymod.settings"
default_lang = "en"

[window]
title = "@title"
size = [480, 360]
min_size = [340, 240]
resizable = true
scroll = true
padding = [12, 12, 12, 12]
spacing = 8
bg = "@color.window_bg"

[widget.lbl_intro]
parent = "root"
type = "label"
text = "@intro"
style = "h2"

[widget.tgl_enabled]
parent = "root"
type = "toggle"
label = "@enabled"
default = true

[i18n.en]
title = "My Mod Settings"
intro = "General"
enabled = "Enable Mod"

[i18n.ko]
title = "내 모드 설정"
intro = "일반"
enabled = "모드 활성화"
`;
}

export function defaultPropsForNode(
  kind: 'layout' | 'widget',
  type: string,
  parentId: string
): Record<string, unknown> {
  const base: Record<string, unknown> = { parent: parentId, type };
  if (kind === 'layout') {
    switch (type) {
      case 'row':
      case 'column':
        return { ...base, spacing: 8 };
      case 'grid':
        return { ...base, columns: 2, spacing: 8 };
      case 'scroll':
        return { ...base, spacing: 8, height: 160 };
      default:
        return base;
    }
  }
  switch (type) {
    case 'label':
      return { ...base, text: 'Label Text', style: 'body' };
    case 'button':
      return { ...base, label: 'Button' };
    case 'toggle':
      return { ...base, label: 'Toggle Option', default: false };
    case 'slider':
      return { ...base, label: 'Value', min: 0.0, max: 100.0, step: 1.0, format: 'F1', default: 50.0 };
    case 'input_field':
      return { ...base, label: 'Text', placeholder: 'Enter value...', default: '' };
    case 'dropdown':
      return { ...base, label: 'Choice', options: ['Option A', 'Option B', 'Option C'], default: 0 };
    case 'multi_dropdown':
      return { ...base, label: 'Flags', options: ['Flag A', 'Flag B', 'Flag C'], default: 1 };
    case 'segmented':
      return { ...base, label: 'Mode', options: ['Low', 'Med', 'High'], default: 1 };
    case 'color_picker':
      return { ...base, label: 'Accent Color', default: '#5B8CFFFF', alpha: true };
    case 'virtual_list':
      return { ...base, item_height: 36, height: 180 };
    case 'separator':
      return { ...base, thickness: 1, color: '@color.border' };
    case 'card':
      return { ...base, title: 'Section', collapsible: true, default_open: true };
    default:
      return base;
  }
}

export function prefixForType(kind: 'layout' | 'widget', type: string): string {
  if (kind === 'layout') return type;
  const map: Record<string, string> = {
    label: 'lbl',
    button: 'btn',
    toggle: 'tgl',
    slider: 'sld',
    input_field: 'inp',
    dropdown: 'dd',
    multi_dropdown: 'mdd',
    segmented: 'seg',
    color_picker: 'clr',
    virtual_list: 'lst',
    separator: 'sep',
    card: 'card',
  };
  return map[type] ?? 'wgt';
}
