// SPDX-License-Identifier: LGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EMUI.Format;
using EMUI.Format.Toml;

namespace EMUI.Cli {
    /// <summary>.emui 문서로부터 EMUI.Generator 규격의 C# 바인딩 보일러플레이트를 생성합니다.</summary>
    internal static class SnippetGenerator {
        public static (string Code, string ClassName, string ModId) Generate(
            EmuiDocument doc, string? emuiRelativePath, string? nsOverride, string? classNameOverride, string? modIdOverride) {

            var docId = string.IsNullOrWhiteSpace(doc.DocId) ? "com.example.mymod.settings" : doc.DocId;
            var modId = !string.IsNullOrWhiteSpace(modIdOverride)
                ? modIdOverride!
                : (docId.EndsWith(".settings", StringComparison.OrdinalIgnoreCase) && docId.Length > 9
                    ? docId.Substring(0, docId.Length - 9)
                    : docId);

            var className = !string.IsNullOrWhiteSpace(classNameOverride)
                ? classNameOverride!
                : DeriveClassName(docId);

            var ns = !string.IsNullOrWhiteSpace(nsOverride) ? nsOverride! : DeriveNamespace(modId);
            var relPath = string.IsNullOrWhiteSpace(emuiRelativePath) ? "UI/settings.emui" : emuiRelativePath!.Replace('\\', '/');
            var displayName = ResolveDefaultTitle(doc, className);

            var templateNodes = new HashSet<EmuiNode>();
            foreach (var t in doc.Templates) CollectSubtree(t, templateNodes);

            var sb = new StringBuilder();
            sb.Append("// Generated boilerplate by EMUI Studio (emui-cli snippet)\n");
            sb.Append("using EMUI.Attributes;\n");
            sb.Append("using EMUI.Bridge;\n\n");
            sb.Append("namespace ").Append(ns).Append(" {\n");
            sb.Append("    [EmuiWindow(").Append(EmuiFormatter.EscapeString(relPath))
              .Append(", ModId = ").Append(EmuiFormatter.EscapeString(modId))
              .Append(", DisplayName = ").Append(EmuiFormatter.EscapeString(displayName)).Append(")]\n");
            sb.Append("    public partial class ").Append(className).Append(" {\n");

            bool anyMember = false;
            var usedPropNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var n in doc.Nodes) {
                if (n.Kind != NodeKind.Widget || templateNodes.Contains(n)) continue;
                if (n.Type == "separator" || n.Type == "label") continue;
                if (n.Type == "card" && !n.GetBool("toggleable")) continue;

                var pascal = EmuiFormatter.ToPascal(n.Id);
                if (n.Type == "button") {
                    anyMember = true;
                    var methodName = "On" + StripPrefix(pascal, "Btn") + "Clicked";
                    sb.Append("        [EmuiAction(").Append(EmuiFormatter.EscapeString(n.Id)).Append(")]\n");
                    sb.Append("        private void ").Append(methodName).Append("() {\n");
                    if (n.Id.Contains("reset", StringComparison.OrdinalIgnoreCase))
                        sb.Append("            ResetAllToDefaults();\n");
                    else
                        sb.Append("            // TODO: handle button click\n");
                    sb.Append("        }\n\n");
                    continue;
                }

                var (csType, initExpr) = BindingTypeAndInit(n);
                if (csType == null) continue;
                var propName = MakeUnique(StripWidgetPrefix(pascal, n.Type), usedPropNames);
                anyMember = true;

                sb.Append("        [EmuiBind(").Append(EmuiFormatter.EscapeString(n.Id)).Append(", Persist = true)]\n");
                sb.Append("        public ").Append(csType).Append(' ').Append(propName).Append(" { get; set; }");
                if (initExpr != null) sb.Append(" = ").Append(initExpr).Append(';');
                sb.Append("\n\n");
            }

            if (!anyMember) {
                sb.Append("        // 바인딩 가능한 대화형 위젯을 추가하면 여기에 속성이 생성됩니다.\n\n");
            }

            sb.Append("        // 동적 툴팁·런타임 제어가 필요하면 구현하세요 (Ids.* 상수는 자동 생성).\n");
            sb.Append("        partial void OnDynamicBind(EmuiBindContext ui) {\n");
            sb.Append("        }\n");
            sb.Append("    }\n");
            sb.Append("}\n\n");
            sb.Append("// MelonMod.OnInitializeMelon()에서 등록:\n");
            sb.Append("// var settings = new ").Append(className).Append("();\n");
            sb.Append("// settings.RegisterWindow();\n");

            return (sb.ToString(), className, modId);
        }

        private static (string? csType, string? initExpr) BindingTypeAndInit(EmuiNode n) {
            var def = n.Get("default");
            switch (n.Type) {
                case "toggle":
                case "card":
                    return ("bool", def != null && def.Kind == TomlKind.Boolean ? (def.Boolean ? "true" : "false") : "false");
                case "slider":
                    if (n.IsIntegerValue) {
                        var iv = def != null && def.Kind == TomlKind.Integer ? def.Integer : (long)(n.GetNumber("min") ?? 0);
                        return ("int", iv.ToString(CultureInfo.InvariantCulture));
                    } else {
                        var fv = def != null && def.IsNumber ? def.AsDouble : (n.GetNumber("min") ?? 0.0);
                        var s = fv.ToString("0.0###", CultureInfo.InvariantCulture);
                        return ("float", s + "f");
                    }
                case "input_field":
                    if (n.ValueType == EMUI.Format.ValueType.Number) {
                        if (n.IsIntegerValue) {
                            var iv = def != null && def.Kind == TomlKind.Integer ? def.Integer : 0;
                            return ("int", iv.ToString(CultureInfo.InvariantCulture));
                        }
                        var fv = def != null && def.IsNumber ? def.AsDouble : 0.0;
                        return ("float", fv.ToString("0.0###", CultureInfo.InvariantCulture) + "f");
                    }
                    return ("string", EmuiFormatter.EscapeString(def != null && def.Kind == TomlKind.String ? def.String : ""));
                case "dropdown":
                case "segmented":
                case "multi_dropdown":
                    return ("int", def != null && def.Kind == TomlKind.Integer ? def.Integer.ToString(CultureInfo.InvariantCulture) : "0");
                case "color_picker": {
                    uint rgba = ParseHexRgba(def != null && def.Kind == TomlKind.String ? def.String : "#FFFFFFFF");
                    return ("uint", "0x" + rgba.ToString("X8", CultureInfo.InvariantCulture) + "u");
                }
                case "virtual_list":
                    return ("object", null);
                default:
                    return (null, null);
            }
        }

        public static string BindingTypeHint(EmuiNode n) {
            if (n.Kind == NodeKind.Layout) return "layout";
            switch (n.Type) {
                case "button": return "[EmuiAction] void()";
                case "toggle": return "bool";
                case "card": return n.GetBool("toggleable") ? "bool" : "container";
                case "slider": return n.IsIntegerValue ? "int / float / double" : "float / double";
                case "input_field": return n.ValueType == EMUI.Format.ValueType.Number ? "float / double / int" : "string";
                case "dropdown": return "int / Enum / string";
                case "segmented": return "int / Enum";
                case "multi_dropdown": return "int / [Flags] Enum";
                case "color_picker": return "uint (RGBA) / Color";
                case "virtual_list": return "IEmuiListSource<T>";
                case "label": return "string (optional)";
                default: return "none";
            }
        }

        private static uint ParseHexRgba(string hex) {
            if (hex.StartsWith("#", StringComparison.Ordinal)) hex = hex.Substring(1);
            if (hex.Length == 6) hex += "FF";
            return uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) ? v : 0xFFFFFFFFu;
        }

        private static void CollectSubtree(EmuiNode n, HashSet<EmuiNode> set) {
            set.Add(n);
            foreach (var c in n.Children) CollectSubtree(c, set);
        }

        private static string ResolveDefaultTitle(EmuiDocument doc, string fallback) {
            if (!doc.Window.TryGetValue("title", out var e) || e.Value.Kind != TomlKind.String) return fallback;
            var raw = e.Value.String;
            if (raw.StartsWith("@@", StringComparison.Ordinal)) return raw.Substring(1);
            if (raw.StartsWith("@", StringComparison.Ordinal) && !raw.StartsWith("@color.", StringComparison.Ordinal)) {
                var key = raw.Substring(1);
                if (doc.I18n.TryGetValue(doc.DefaultLang, out var t) && t.TryGetValue(key, out var val)) return val;
            }
            return raw;
        }

        private static string DeriveClassName(string docId) {
            var parts = docId.Split(new[] { '.', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "ModSettings";
            var last = parts[parts.Length - 1];
            var prev = parts.Length >= 2 ? parts[parts.Length - 2] : "";
            var name = last.Equals("settings", StringComparison.OrdinalIgnoreCase) && prev.Length > 0
                ? Cap(prev) + "Settings"
                : Cap(last) + "Window";
            return char.IsDigit(name[0]) ? "Emui" + name : name;
        }

        private static string DeriveNamespace(string modId) {
            var parts = modId.Split(new[] { '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "MyMod";
            var clean = parts.Where(p => p != "com" && p != "org" && p != "net").Select(Cap).ToList();
            if (clean.Count == 0) clean.Add("MyMod");
            return string.Join(".", clean);
        }

        private static string Cap(string s) => s.Length == 0 ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string StripPrefix(string pascal, string prefix) =>
            pascal.StartsWith(prefix, StringComparison.Ordinal) && pascal.Length > prefix.Length
                ? pascal.Substring(prefix.Length)
                : pascal;

        private static string StripWidgetPrefix(string pascal, string type) {
            var prefix = type switch {
                "toggle" => "Tgl",
                "slider" => "Sld",
                "input_field" => "Inp",
                "dropdown" => "Dd",
                "multi_dropdown" => "Mdd",
                "segmented" => "Seg",
                "color_picker" => "Clr",
                "card" => "Card",
                "virtual_list" => "List",
                _ => ""
            };
            return prefix.Length > 0 ? StripPrefix(pascal, prefix) : pascal;
        }

        private static string MakeUnique(string baseName, HashSet<string> used) {
            if (baseName.Length == 0 || char.IsDigit(baseName[0])) baseName = "Value" + baseName;
            if (used.Add(baseName)) return baseName;
            for (int i = 2; ; i++) {
                var candidate = baseName + i;
                if (used.Add(candidate)) return candidate;
            }
        }
    }
}
