// SPDX-License-Identifier: LGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using EMUI.Format;
using EMUI.Format.Config;

namespace EMUI.Cli {
    /// <summary>
    /// EMUI Studio 사이드카 겸 단독 CLI.
    /// 지원 명령: schema, lint, resolve-config, format, snippet, compat.
    /// 모든 명령은 --json-stdin 으로 메모리 내 텍스트를 JSON으로 전달받을 수 있습니다.
    /// </summary>
    internal static class Program {
        public static int Main(string[] args) {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            if (args.Length == 0) {
                Console.Error.WriteLine("Usage: emui-cli <schema|lint|resolve-config|format|snippet|compat> [--json-stdin | --file <path> ...]");
                return 2;
            }

            var cmd = args[0].ToLowerInvariant();
            try {
                switch (cmd) {
                    case "schema":
                        Console.WriteLine(JsonOutput.Serialize(JsonOutput.WriteSchema));
                        return 0;
                    case "lint":
                        return RunLint(args);
                    case "resolve-config":
                        return RunResolveConfig(args);
                    case "format":
                        return RunFormat(args);
                    case "snippet":
                        return RunSnippet(args);
                    case "compat":
                        return RunCompat(args);
                    default:
                        Console.Error.WriteLine($"Unknown command: {cmd}");
                        return 2;
                }
            } catch (Exception ex) {
                Console.WriteLine(JsonOutput.Serialize(w => {
                    w.WriteStartObject();
                    w.WriteString("error", ex.Message);
                    w.WriteEndObject();
                }));
                return 1;
            }
        }

        private static JsonDocument? ReadStdinJson(string[] args) {
            if (!args.Any(a => a == "--json-stdin")) return null;
            var raw = Console.In.ReadToEnd();
            return string.IsNullOrWhiteSpace(raw) ? null : JsonDocument.Parse(raw);
        }

        private static string? GetArg(string[] args, string flag) {
            for (int i = 1; i < args.Length - 1; i++)
                if (args[i] == flag) return args[i + 1];
            return null;
        }

        private static string? GetJsonStr(JsonDocument? jd, string key) {
            if (jd == null) return null;
            return jd.RootElement.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
        }

        private static int RunLint(string[] args) {
            using var jd = ReadStdinJson(args);
            var emuiPath = GetJsonStr(jd, "emuiPath") ?? GetArg(args, "--file");
            var emuiText = GetJsonStr(jd, "emuiText") ?? (emuiPath != null ? File.ReadAllText(emuiPath, Encoding.UTF8) : "");
            var confPath = GetJsonStr(jd, "confPath") ?? GetArg(args, "--conf");
            var confText = GetJsonStr(jd, "confText") ?? (confPath != null && File.Exists(confPath) ? File.ReadAllText(confPath, Encoding.UTF8) : null);
            var baselineText = GetJsonStr(jd, "baselineText") ?? (GetArg(args, "--baseline") is string bp && File.Exists(bp) ? File.ReadAllText(bp, Encoding.UTF8) : null);

            var diag = new DiagnosticBag(emuiPath ?? "settings.emui");
            var doc = EmuiDocument.Load(emuiText, emuiPath ?? "settings.emui", diag);

            ResolvedConfig? cfg = null;
            if (confText != null) {
                var confDiag = new DiagnosticBag(confPath ?? "emui.conf");
                cfg = EmuiConfigResolver.Resolve(confText, confPath ?? "emui.conf", null, new[] { doc }, confDiag);
                foreach (var d in confDiag.Items) diag.AddAt(d.File, d.Code, d.Line, d.Column, d.Message);
            }

            string? compatReason = null;
            bool hasCompat = false;
            if (baselineText != null) {
                hasCompat = true;
                var baseDoc = EmuiDocument.Load(baselineText, null, new DiagnosticBag(null));
                compatReason = CheckHotReloadCompat(baseDoc, doc);
            }

            Console.WriteLine(JsonOutput.Serialize(w => {
                w.WriteStartObject();
                w.WritePropertyName("doc");
                JsonOutput.WriteDocument(w, doc);
                w.WritePropertyName("diagnostics");
                JsonOutput.WriteDiagnostics(w, diag);
                w.WriteBoolean("hasErrors", diag.HasErrors);
                if (cfg != null) {
                    w.WritePropertyName("config");
                    JsonOutput.WriteResolvedConfig(w, cfg);
                } else {
                    w.WriteNull("config");
                }
                if (hasCompat) {
                    w.WritePropertyName("compat");
                    w.WriteStartObject();
                    w.WriteBoolean("compatible", compatReason == null);
                    if (compatReason != null) w.WriteString("reason", compatReason); else w.WriteNull("reason");
                    w.WriteEndObject();
                } else {
                    w.WriteNull("compat");
                }
                w.WriteEndObject();
            }));
            return 0;
        }

        private static int RunResolveConfig(string[] args) {
            using var jd = ReadStdinJson(args);
            var confPath = GetJsonStr(jd, "confPath") ?? GetArg(args, "--conf");
            var confText = GetJsonStr(jd, "confText") ?? (confPath != null && File.Exists(confPath) ? File.ReadAllText(confPath, Encoding.UTF8) : null);

            var docs = new List<EmuiDocument>();
            var emuiText = GetJsonStr(jd, "emuiText");
            var emuiPath = GetJsonStr(jd, "emuiPath") ?? GetArg(args, "--file");
            if (emuiText != null) {
                docs.Add(EmuiDocument.Load(emuiText, emuiPath ?? "settings.emui", new DiagnosticBag(emuiPath)));
            } else if (emuiPath != null && File.Exists(emuiPath)) {
                docs.Add(EmuiDocument.Load(File.ReadAllText(emuiPath, Encoding.UTF8), emuiPath, new DiagnosticBag(emuiPath)));
            }

            var diag = new DiagnosticBag(confPath ?? "emui.conf");
            var cfg = EmuiConfigResolver.Resolve(confText, confPath ?? "emui.conf", null, docs, diag);

            Console.WriteLine(JsonOutput.Serialize(w => {
                w.WriteStartObject();
                w.WritePropertyName("config");
                JsonOutput.WriteResolvedConfig(w, cfg);
                w.WritePropertyName("diagnostics");
                JsonOutput.WriteDiagnostics(w, diag);
                w.WriteBoolean("hasErrors", diag.HasErrors);
                w.WriteEndObject();
            }));
            return 0;
        }

        private static int RunFormat(string[] args) {
            using var jd = ReadStdinJson(args);
            var emuiPath = GetJsonStr(jd, "emuiPath") ?? GetArg(args, "--file");
            var emuiText = GetJsonStr(jd, "emuiText") ?? (emuiPath != null ? File.ReadAllText(emuiPath, Encoding.UTF8) : "");

            var formatted = EmuiFormatter.FormatEmui(emuiText, out var diag);
            Console.WriteLine(JsonOutput.Serialize(w => {
                w.WriteStartObject();
                w.WriteString("formatted", formatted);
                w.WritePropertyName("diagnostics");
                JsonOutput.WriteDiagnostics(w, diag);
                w.WriteBoolean("hasErrors", diag.HasErrors);
                w.WriteEndObject();
            }));
            return 0;
        }

        private static int RunSnippet(string[] args) {
            using var jd = ReadStdinJson(args);
            var emuiPath = GetJsonStr(jd, "emuiPath") ?? GetArg(args, "--file");
            var emuiText = GetJsonStr(jd, "emuiText") ?? (emuiPath != null ? File.ReadAllText(emuiPath, Encoding.UTF8) : "");
            var relPath = GetJsonStr(jd, "relativePath") ?? (emuiPath != null ? Path.GetFileName(emuiPath) : "UI/settings.emui");
            var ns = GetJsonStr(jd, "namespace");
            var className = GetJsonStr(jd, "className");
            var modId = GetJsonStr(jd, "modId");

            var diag = new DiagnosticBag(emuiPath ?? "settings.emui");
            var doc = EmuiDocument.Load(emuiText, emuiPath ?? "settings.emui", diag);
            var (code, cls, resolvedModId) = SnippetGenerator.Generate(doc, relPath, ns, className, modId);

            Console.WriteLine(JsonOutput.Serialize(w => {
                w.WriteStartObject();
                w.WriteString("code", code);
                w.WriteString("className", cls);
                w.WriteString("modId", resolvedModId);
                w.WritePropertyName("diagnostics");
                JsonOutput.WriteDiagnostics(w, diag);
                w.WriteBoolean("hasErrors", diag.HasErrors);
                w.WriteEndObject();
            }));
            return 0;
        }

        private static int RunCompat(string[] args) {
            using var jd = ReadStdinJson(args);
            var basePath = GetArg(args, "--baseline");
            var nextPath = GetArg(args, "--file");
            var baseText = GetJsonStr(jd, "baselineText") ?? (basePath != null ? File.ReadAllText(basePath, Encoding.UTF8) : "");
            var nextText = GetJsonStr(jd, "emuiText") ?? (nextPath != null ? File.ReadAllText(nextPath, Encoding.UTF8) : "");

            var baseDoc = EmuiDocument.Load(baseText, null, new DiagnosticBag(null));
            var nextDoc = EmuiDocument.Load(nextText, null, new DiagnosticBag(null));
            var reason = CheckHotReloadCompat(baseDoc, nextDoc);

            Console.WriteLine(JsonOutput.Serialize(w => {
                w.WriteStartObject();
                w.WriteBoolean("compatible", reason == null);
                if (reason != null) w.WriteString("reason", reason); else w.WriteNull("reason");
                w.WriteEndObject();
            }));
            return 0;
        }

        /// <summary>EMUI.Host.Logic.HotReloadCompat과 동일한 호환성 규칙.</summary>
        private static string? CheckHotReloadCompat(EmuiDocument current, EmuiDocument next) {
            var a = current.Nodes.ToDictionary(n => n.Id, n => n.Kind + ":" + n.Type);
            var b = next.Nodes.ToDictionary(n => n.Id, n => n.Kind + ":" + n.Type);
            var added = b.Keys.Except(a.Keys).ToList();
            var removed = a.Keys.Except(b.Keys).ToList();
            var retyped = a.Keys.Intersect(b.Keys).Where(k => a[k] != b[k]).ToList();
            if (added.Count == 0 && removed.Count == 0 && retyped.Count == 0) {
                var orderA = current.Nodes.Select(n => n.Id).ToList();
                var orderB = next.Nodes.Select(n => n.Id).ToList();
                return orderA.SequenceEqual(orderB) ? null : "섹션 정의 순서가 바뀌어 Ids 슬롯이 달라집니다 (형제 순서는 order 속성으로 바꾸세요)";
            }
            var parts = new List<string>();
            if (added.Count > 0) parts.Add("추가: " + string.Join(", ", added));
            if (removed.Count > 0) parts.Add("삭제: " + string.Join(", ", removed));
            if (retyped.Count > 0) parts.Add("타입 변경: " + string.Join(", ", retyped));
            return string.Join(" / ", parts);
        }
    }
}
