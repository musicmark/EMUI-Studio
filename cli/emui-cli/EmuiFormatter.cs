// SPDX-License-Identifier: LGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using EMUI.Format;
using EMUI.Format.Toml;

namespace EMUI.Cli {
    /// <summary>EMUI.Generator와 동일한 PascalCase 이름 변환 및 포맷터.</summary>
    internal static class EmuiFormatter {
        public static string ToPascal(string id) {
            if (string.IsNullOrEmpty(id)) return "";
            var sb = new StringBuilder(id.Length);
            bool upper = true;
            foreach (var ch in id) {
                if (ch == '_') { upper = true; continue; }
                sb.Append(upper ? char.ToUpperInvariant(ch) : ch);
                upper = false;
            }
            return sb.ToString();
        }

        public static string EscapeString(string s) {
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (var ch in s) {
                switch (ch) {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\r': break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        public static string FormatValue(TomlValue v) {
            switch (v.Kind) {
                case TomlKind.String: return EscapeString(v.String);
                case TomlKind.Integer: return v.Integer.ToString(CultureInfo.InvariantCulture);
                case TomlKind.Float: {
                    var s = v.Float.ToString("R", CultureInfo.InvariantCulture);
                    if (!s.Contains('.') && !s.Contains('e') && !s.Contains('E')) s += ".0";
                    return s;
                }
                case TomlKind.Boolean: return v.Boolean ? "true" : "false";
                case TomlKind.Array: {
                    var parts = new List<string>(v.Items.Count);
                    foreach (var item in v.Items) parts.Add(FormatValue(item));
                    return "[" + string.Join(", ", parts) + "]";
                }
                default: return "\"\"";
            }
        }

        /// <summary>
        /// TOML 1.0 서브셋 규격에 맞춰 .emui 텍스트를 정규 포맷팅합니다.
        /// 노드([layout.*]/[widget.*])의 소스 등장 순서를 정확히 보존합니다.
        /// </summary>
        public static string FormatEmui(string text, out DiagnosticBag diag) {
            diag = new DiagnosticBag(null);
            var toml = TomlParser.Parse(text, diag);
            if (diag.HasErrors) return text;

            var sb = new StringBuilder(text.Length + 64);
            bool firstTable = true;
            foreach (var t in toml.Tables) {
                if (t.Path.Count == 0 && t.Entries.Count == 0) continue;
                if (!firstTable) sb.Append('\n');
                firstTable = false;
                if (t.Path.Count > 0) sb.Append('[').Append(t.Name).Append("]\n");
                foreach (var e in t.Entries) {
                    sb.Append(e.Key).Append(" = ").Append(FormatValue(e.Value)).Append('\n');
                }
            }
            return sb.ToString();
        }
    }
}
