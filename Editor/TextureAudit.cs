using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MobileOptimizer.Editor
{
    internal sealed class TextureAudit : EditorWindow
    {
        internal sealed class Row
        {
            public string Path, Format, Advice;
            public int Width, Height, Cap;
            public bool Readable, Mips, Override;
            public long Bytes, Smaller;
            public long? Encoded, Reduced;
            public bool Automatic;
        }

        private const int PageSize = 30;
        private static readonly string[] Targets = { "Android", "iOS" };
        private static readonly int[] Limits = { 512, 1024, 2048, 4096 };
        private static readonly string[] SizeLabels = { "512", "1024", "2048", "4096" };
        private List<Row> rows = new List<Row>();
        private List<Row> visible = new List<Row>();
        private int target, limit = 1, page, skipped;
        private bool scanned, findings = true;
        private long estimated, reduced;
        private int modeled;
        private string query = "";
        private Vector2 scroll;

        [MenuItem("Tools/Mobile Optimizer/Texture Audit")]
        private static void Open()
        {
            var window = GetWindow<TextureAudit>("Mobile Optimizer");
            window.minSize = new Vector2(430, 360);
            window.Show();
        }

        internal static Row Read(string path, string platform, int threshold)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureShape != TextureImporterShape.Texture2D) return null;
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            var settings = importer.GetPlatformTextureSettings(platform);
            bool overridden = settings.overridden;
            if (!overridden) settings = importer.GetDefaultPlatformTextureSettings();
            int cap = settings.maxTextureSize;
            bool automatic = settings.format == TextureImporterFormat.Automatic;
            string format = settings.format.ToString();
            if (automatic)
            {
                // A missing platform module must not discard the entire texture.
                try { format = importer.GetAutomaticFormat(platform).ToString(); }
                catch (ArgumentException) { format = "Automatic"; }
                catch (InvalidOperationException) { format = "Automatic"; }
                catch (UnityException) { format = "Automatic"; }
                catch (NotSupportedException) { format = "Automatic"; }
            }
            bool mips = importer.mipmapEnabled;
            var advice = new List<string>();
            if (Math.Min(cap, Math.Max(w, h)) > threshold)
                advice.Add("Compare Max Size " + threshold + " on device");
            if (importer.isReadable)
                advice.Add("Check CPU pixel access before disabling Read/Write");
            if (settings.format == TextureImporterFormat.Automatic &&
                settings.textureCompression == TextureImporterCompression.Uncompressed)
                advice.Add("Review uncompressed import on target");
            return new Row {
                Path = path, Width = w, Height = h, Cap = cap, Override = overridden,
                Format = format, Automatic = automatic,
                Encoded = TextureEstimate.Bytes(format, w, h, cap, mips),
                Reduced = TextureEstimate.Bytes(format, w, h, Math.Min(cap, threshold), mips),
                Readable = importer.isReadable, Mips = mips,
                Bytes = Metrics.RgbaBytes(w, h, cap, mips),
                Smaller = Metrics.RgbaBytes(w, h, Math.Min(cap, threshold), mips),
                Advice = string.Join(" • ", advice)
            };
        }

        private void Scan()
        {
            string[] ids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
            var next = new List<Row>();
            int missed = 0;
            try
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(ids[i]);
                    if (i % 25 == 0 && EditorUtility.DisplayCancelableProgressBar(
                        "Checking textures", path, (float)i / ids.Length)) return;
                    try
                    {
                        var row = Read(path, target == 0 ? "Android" : "iPhone", Limits[limit]);
                        if (row != null) next.Add(row);
                        else missed++;
                    }
                    catch (Exception ex)
                    {
                        missed++;
                        Debug.LogWarning("Texture skipped: " + path + " — " + ex.Message);
                    }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            next.Sort((a, b) => a.Bytes == b.Bytes ? string.CompareOrdinal(a.Path, b.Path) : b.Bytes.CompareTo(a.Bytes));
            rows = next;
            skipped = missed;
            scanned = true;
            Filter();
        }

        private void Filter()
        {
            visible = rows.FindAll(r => (!findings || r.Advice.Length != 0) &&
                r.Path.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            estimated = reduced = 0;
            modeled = 0;
            foreach (var r in visible)
            {
                if (!r.Encoded.HasValue || !r.Reduced.HasValue) continue;
                estimated += r.Encoded.Value;
                reduced += r.Reduced.Value;
                modeled++;
            }
            page = 0;
            scroll = Vector2.zero;
        }

        private void Export()
        {
            string file = EditorUtility.SaveFilePanel("Export filtered rows", "",
                "TextureAudit-" + Targets[target], "csv");
            if (string.IsNullOrEmpty(file)) return;
            try
            {
                using (var output = new StreamWriter(file, false, new UTF8Encoding(true)))
                {
                    WriteCsv(output, Targets[target], Limits[limit], visible);
                }
            }
            catch (Exception ex) { EditorUtility.DisplayDialog("Export failed", ex.Message, "OK"); }
        }

        internal static void WriteCsv(TextWriter output, string platform, int threshold, IEnumerable<Row> items)
        {
            output.WriteLine("Platform,Path,SourceWidth,SourceHeight,MaxSize,Override,Format,ReadWrite,Mips," +
                "RGBA32_MiB,TestCap,Test_RGBA32_MiB,Review,Automatic,EncodedBytes,TestEncodedBytes,ReductionBytes");
            foreach (var r in items)
                output.WriteLine(string.Join(",", new[] { platform, Metrics.Csv(r.Path),
                    r.Width.ToString(), r.Height.ToString(), r.Cap.ToString(), r.Override.ToString(),
                    r.Format, r.Readable.ToString(), r.Mips.ToString(), Metrics.MiB(r.Bytes),
                    Math.Min(threshold, r.Cap).ToString(), Metrics.MiB(r.Smaller), Metrics.Csv(r.Advice),
                    r.Automatic.ToString(), r.Encoded.ToString(), r.Reduced.ToString(),
                    (r.Encoded - r.Reduced).ToString() }));
        }

        private void OnGUI()
        {
            GUILayout.Space(6);
            EditorGUILayout.LabelField("Texture audit", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            target = GUILayout.Toolbar(target, Targets);
            limit = EditorGUILayout.Popup("Compare Max Size", limit, SizeLabels);
            if (EditorGUI.EndChangeCheck())
            {
                scanned = false;
                rows.Clear();
                visible.Clear();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.HelpBox("Estimates include enabled mipmaps. Encoded sizes exclude unknown formats and device fallback. RGBA32 is a reference.", MessageType.Info);
            if (GUILayout.Button("Scan Assets", GUILayout.Height(26)))
            {
                Scan();
                GUIUtility.ExitGUI();
            }
            if (!scanned) return;
            EditorGUI.BeginChangeCheck();
            query = EditorGUILayout.TextField("Filter by path", query);
            findings = EditorGUILayout.Toggle("Review items only", findings);
            if (EditorGUI.EndChangeCheck())
            {
                Filter();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(visible.Count + " of " + rows.Count + " textures  •  skipped " + skipped);
            using (new EditorGUI.DisabledScope(visible.Count == 0))
                if (GUILayout.Button("Export filtered CSV", GUILayout.Width(150))) Export();
            EditorGUILayout.EndHorizontal();
            if (modeled != 0)
                GUILayout.Label("Encoded estimate (" + modeled + "/" + visible.Count + " filtered): " +
                    Metrics.MiB(estimated) + " → " + Metrics.MiB(reduced) + " MiB  •  reduction " +
                    Metrics.MiB(estimated - reduced) + " MiB", EditorStyles.wordWrappedLabel);
            else if (visible.Count != 0)
                GUILayout.Label("No supported formats in this selection. Showing RGBA32 only.", EditorStyles.wordWrappedLabel);
            int pages = Math.Max(1, (visible.Count + PageSize - 1) / PageSize);
            if (pages > 1)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Previous") && page > 0) { page--; scroll = Vector2.zero; }
                GUILayout.Label((page + 1) + " / " + pages);
                if (GUILayout.Button("Next") && page + 1 < pages) { page++; scroll = Vector2.zero; }
                EditorGUILayout.EndHorizontal();
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = page * PageSize; i < Math.Min(visible.Count, (page + 1) * PageSize); i++)
            {
                var r = visible[i];
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                if (GUILayout.Button(new GUIContent(Path.GetFileName(r.Path), r.Path), EditorStyles.linkLabel))
                {
                    var obj = AssetDatabase.LoadMainAssetAtPath(r.Path);
                    if (obj != null) { Selection.activeObject = obj; EditorGUIUtility.PingObject(obj); }
                }
                GUILayout.Label(r.Width + " × " + r.Height + "  |  Max " + r.Cap +
                    (r.Override ? " (override)" : " (default)") + "  |  " + r.Format +
                    (r.Automatic ? " (auto)" : ""), EditorStyles.wordWrappedLabel);
                GUILayout.Label(r.Encoded.HasValue
                    ? "Encoded   " + Metrics.MiB(r.Encoded.Value) + " → " + Metrics.MiB(r.Reduced.Value) + " MiB"
                    : "Encoded   n/a", EditorStyles.wordWrappedLabel);
                GUILayout.Label("RGBA32   " + Metrics.MiB(r.Bytes) + " → " + Metrics.MiB(r.Smaller) +
                    " MiB   |   Mips " + (r.Mips ? "on" : "off") + "   |   Read/Write " + (r.Readable ? "on" : "off"),
                    EditorStyles.wordWrappedLabel);
                if (r.Advice.Length != 0) GUILayout.Label(r.Advice, EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
