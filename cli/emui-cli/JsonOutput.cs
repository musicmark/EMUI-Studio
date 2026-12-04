// SPDX-License-Identifier: LGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using EMUI.Format;
using EMUI.Format.Config;
using EMUI.Format.Toml;

namespace EMUI.Cli {
    /// <summary>리플렉션 없는 Utf8JsonWriter 직렬화 (NativeAOT 호환).</summary>
    internal static class JsonOutput {
        public static string Serialize(Action<Utf8JsonWriter> write) {
            using var ms = new MemoryStream();
            using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions {
                Indented = false,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            })) {
                write(w);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static void WriteDiagnostics(Utf8JsonWriter w, DiagnosticBag diag) {
            w.WriteStartArray();
            foreach (var d in diag.Items) {
                w.WriteStartObject();
                w.WriteString("code", d.Code);
                w.WriteString("severity", d.Severity.ToString().ToLowerInvariant());
                w.WriteString("message", d.Message);
                if (d.File != null) w.WriteString("file", d.File); else w.WriteNull("file");
                w.WriteNumber("line", d.Line);
                w.WriteNumber("column", d.Column);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }

        public static void WriteTomlValue(Utf8JsonWriter w, TomlValue v) {
            switch (v.Kind) {
                case TomlKind.String: w.WriteStringValue(v.String); break;
                case TomlKind.Integer: w.WriteNumberValue(v.Integer); break;
                case TomlKind.Float: w.WriteNumberValue(v.Float); break;
                case TomlKind.Boolean: w.WriteBooleanValue(v.Boolean); break;
                case TomlKind.Array:
                    w.WriteStartArray();
                    foreach (var item in v.Items) WriteTomlValue(w, item);
                    w.WriteEndArray();
                    break;
                default:
                    w.WriteNullValue();
                    break;
            }
        }

        public static void WriteDocument(Utf8JsonWriter w, EmuiDocument doc) {
            w.WriteStartObject();
            w.WriteNumber("format", doc.Format);
            w.WriteString("docId", doc.DocId);
            w.WriteString("defaultLang", doc.DefaultLang);
            if (doc.I18nDir != null) w.WriteString("i18nDir", doc.I18nDir); else w.WriteNull("i18nDir");

            w.WritePropertyName("window");
            w.WriteStartObject();
            foreach (var kv in doc.Window) {
                w.WritePropertyName(kv.Key);
                WriteTomlValue(w, kv.Value.Value);
            }
            w.WriteEndObject();

            w.WritePropertyName("nodes");
            w.WriteStartArray();
            foreach (var n in doc.Nodes) {
                w.WriteStartObject();
                w.WriteString("kind", n.Kind == NodeKind.Layout ? "layout" : "widget");
                w.WriteString("id", n.Id);
                w.WriteString("pascalId", EmuiFormatter.ToPascal(n.Id));
                w.WriteString("type", n.Type);
                if (n.ParentId != null) w.WriteString("parentId", n.ParentId); else w.WriteNull("parentId");
                w.WriteNumber("order", n.Order);
                w.WriteNumber("sourceIndex", n.SourceIndex);
                w.WriteNumber("line", n.Line);
                w.WriteBoolean("isContainer", n.Spec?.IsContainer ?? false);
                w.WriteBoolean("isTemplate", n.IsTemplate);
                w.WriteString("valueType", n.ValueType.ToString().ToLowerInvariant());
                w.WriteBoolean("isIntegerValue", n.IsIntegerValue);
                w.WriteString("bindingHint", SnippetGenerator.BindingTypeHint(n));

                w.WritePropertyName("children");
                w.WriteStartArray();
                foreach (var c in n.Children) w.WriteStringValue(c.Id);
                w.WriteEndArray();

                w.WritePropertyName("props");
                w.WriteStartObject();
                foreach (var kv in n.Props) {
                    w.WritePropertyName(kv.Key);
                    WriteTomlValue(w, kv.Value.Value);
                }
                w.WriteEndObject();
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WritePropertyName("roots");
            w.WriteStartArray();
            foreach (var r in doc.Roots) w.WriteStringValue(r.Id);
            w.WriteEndArray();

            w.WritePropertyName("templates");
            w.WriteStartArray();
            foreach (var t in doc.Templates) w.WriteStringValue(t.Id);
            w.WriteEndArray();

            w.WritePropertyName("i18n");
            w.WriteStartObject();
            w.WritePropertyName("languages");
            w.WriteStartArray();
            foreach (var l in doc.Languages) w.WriteStringValue(l);
            w.WriteEndArray();
            w.WritePropertyName("usedKeys");
            w.WriteStartArray();
            foreach (var k in doc.UsedKeys) w.WriteStringValue(k);
            w.WriteEndArray();
            w.WritePropertyName("tables");
            w.WriteStartObject();
            foreach (var l in doc.Languages) {
                w.WritePropertyName(l);
                w.WriteStartObject();
                foreach (var kv in doc.I18n[l]) w.WriteString(kv.Key, kv.Value);
                w.WriteEndObject();
            }
            w.WriteEndObject();
            w.WriteEndObject();

            w.WritePropertyName("usedControls");
            w.WriteStartArray();
            foreach (var c in doc.UsedControls) w.WriteStringValue(c);
            w.WriteEndArray();

            w.WritePropertyName("usedSystems");
            w.WriteStartArray();
            foreach (var s in doc.UsedSystems) w.WriteStringValue(s);
            w.WriteEndArray();

            w.WriteEndObject();
        }

        public static void WriteResolvedConfig(Utf8JsonWriter w, ResolvedConfig cfg) {
            w.WriteStartObject();
            w.WriteString("mode", cfg.Mode == BuildMode.HubLinked ? "hub-linked" : "source-embedded");
            w.WriteString("preset", cfg.Preset);
            w.WriteBoolean("autoDetect", cfg.AutoDetect);

            WriteFeatureMap(w, "controls", cfg.Controls);
            WriteFeatureMap(w, "systems", cfg.Systems);
            WriteFeatureMap(w, "optimize", cfg.Optimize);

            w.WritePropertyName("defines");
            w.WriteStartArray();
            foreach (var d in cfg.DefineConstants) w.WriteStringValue(d);
            w.WriteEndArray();
            w.WriteEndObject();
        }

        private static void WriteFeatureMap(Utf8JsonWriter w, string prop, SortedDictionary<string, FeatureState> map) {
            w.WritePropertyName(prop);
            w.WriteStartObject();
            foreach (var kv in map) {
                w.WritePropertyName(kv.Key);
                w.WriteStartObject();
                w.WriteBoolean("enabled", kv.Value.Enabled);
                w.WriteString("source", kv.Value.Source.ToString().ToLowerInvariant());
                w.WriteBoolean("explicit", kv.Value.Explicit);
                w.WriteEndObject();
            }
            w.WriteEndObject();
        }

        public static void WriteSchema(Utf8JsonWriter w) {
            w.WriteStartObject();

            WriteTypeSpecs(w, "layoutTypes", Schema.LayoutTypes);
            WriteTypeSpecs(w, "widgetTypes", Schema.WidgetTypes);
            WritePropMap(w, "metaProps", Schema.MetaProps);
            WritePropMap(w, "windowProps", Schema.WindowProps);

            w.WritePropertyName("themeTokens");
            w.WriteStartArray();
            foreach (var t in Schema.ThemeTokens) w.WriteStringValue(t);
            w.WriteEndArray();

            w.WritePropertyName("controls");
            w.WriteStartArray();
            foreach (var c in EmuiFeatures.Controls) w.WriteStringValue(c);
            w.WriteEndArray();

            w.WritePropertyName("systems");
            w.WriteStartArray();
            foreach (var s in EmuiFeatures.Systems) w.WriteStringValue(s);
            w.WriteEndArray();

            w.WritePropertyName("optimizeDefaults");
            w.WriteStartObject();
            foreach (var kv in EmuiFeatures.OptimizeDefaults) w.WriteBoolean(kv.Key, kv.Value);
            w.WriteEndObject();

            w.WritePropertyName("hostGlobalOptimize");
            w.WriteStartArray();
            foreach (var h in EmuiFeatures.HostGlobalOptimize) w.WriteStringValue(h);
            w.WriteEndArray();

            w.WritePropertyName("presets");
            w.WriteStartObject();
            foreach (var p in EmuiFeatures.Presets) {
                w.WritePropertyName(p);
                w.WriteStartArray();
                foreach (var f in EmuiFeatures.PresetFeatures(p)) w.WriteStringValue(f);
                w.WriteEndArray();
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }

        private static void WriteTypeSpecs(Utf8JsonWriter w, string name, IReadOnlyList<TypeSpec> specs) {
            w.WritePropertyName(name);
            w.WriteStartArray();
            foreach (var t in specs) {
                w.WriteStartObject();
                w.WriteString("name", t.Name);
                w.WriteString("kind", t.Kind == NodeKind.Layout ? "layout" : "widget");
                if (t.FeatureFlag != null) w.WriteString("featureFlag", t.FeatureFlag); else w.WriteNull("featureFlag");
                w.WriteBoolean("isContainer", t.IsContainer);
                w.WriteNumber("ordinal", t.Ordinal);
                WritePropMap(w, "props", t.Props);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }

        private static void WritePropMap(Utf8JsonWriter w, string name, IReadOnlyDictionary<string, PropSpec> props) {
            w.WritePropertyName(name);
            w.WriteStartArray();
            foreach (var p in props.Values) {
                w.WriteStartObject();
                w.WriteString("name", p.Name);
                w.WriteString("kind", p.Kind.ToString().ToLowerInvariant());
                w.WritePropertyName("enumValues");
                w.WriteStartArray();
                foreach (var ev in p.EnumValues) w.WriteStringValue(ev);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }
    }
}
