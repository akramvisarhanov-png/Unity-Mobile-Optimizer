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
        private class Row
        {
            public string Path, Format, Advice;
            public int Width, Height, Cap;
            public bool Readable, Mips, Override;
            public long Bytes, Smaller;
        }

        private const int PageSize = 30;
        private static readonly string[] Targets = { "Android", "iOS" };
        private static readonly int[] Limits = { 512, 1024, 2048, 4096 };
        private static readonly string[] SizeLabels = { "512", "1024", "2048", "4096" };
        private List<Row> rows = new List<Row>();
        private List<Row> visible = new List<Row>();
        private int target, limit = 1, page, skipped;
        private bool scanned, findings = true;
        private string query = "";
        private Vector2 scroll;

        [MenuItem("Tools/Mobile Optimizer/Texture Audit")]
        private static void Open()
        {
            var window = GetWindow<TextureAudit>("Mobile Optimizer");
            window.minSize = new Vector2(430, 360);
            window.Show();
        }

        private static Row Read(string path, string platform, int threshold)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureShape != TextureImporterShape.Texture2D) return null;
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            var settings = importer.GetPlatformTextureSettings(platform);
            bool overridden = settings.overridden;
            if (!overridden) settings = importer.GetDefaultPlatformTextureSettings();
            int cap = settings.maxTextureSize;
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
                Format = settings.format.ToString(), Readable = importer.isReadable, Mips = mips,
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
                    output.WriteLine("Platform,Path,SourceWidth,SourceHeight,MaxSize,Override,Format,ReadWrite,Mips,RGBA32_MiB,TestCap,Test_RGBA32_MiB,Review");
                    foreach (var r in visible)
                        output.WriteLine(string.Join(",", new[] { Targets[target], Metrics.Csv(r.Path),
                            r.Width.ToString(), r.Height.ToString(), r.Cap.ToString(), r.Override.ToString(),
                            r.Format, r.Readable.ToString(), r.Mips.ToString(), Metrics.MiB(r.Bytes),
                            Math.Min(Limits[limit], r.Cap).ToString(), Metrics.MiB(r.Smaller), Metrics.Csv(r.Advice) }));
                }
            }
            catch (Exception ex) { EditorUtility.DisplayDialog("Export failed", ex.Message, "OK"); }
        }

        private void OnGUI()
        {
            GUILayout.Space(6);
            EditorGUILayout.LabelField("Texture audit", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            target = GUILayout.Toolbar(target, Targets);
            limit = EditorGUILayout.Popup("Compare Max Size", limit, SizeLabels);
            if (EditorGUI.EndChangeCheck()) { scanned = false; rows.Clear(); visible.Clear(); }
            EditorGUILayout.HelpBox("RGBA32 comparison includes enabled mipmaps. Actual device memory varies with compression, streaming and format.", MessageType.Info);
            if (GUILayout.Button("Scan Assets", GUILayout.Height(26))) Scan();
            if (!scanned) return;
            EditorGUI.BeginChangeCheck();
            query = EditorGUILayout.TextField("Filter by path", query);
            findings = EditorGUILayout.Toggle("Review items only", findings);
            if (EditorGUI.EndChangeCheck()) Filter();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(visible.Count + " of " + rows.Count + " textures  •  skipped " + skipped);
            using (new EditorGUI.DisabledScope(visible.Count == 0))
                if (GUILayout.Button("Export filtered CSV", GUILayout.Width(150))) Export();
            EditorGUILayout.EndHorizontal();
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
                    (r.Override ? " (override)" : " (default)") + "  |  " + r.Format, EditorStyles.wordWrappedLabel);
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
