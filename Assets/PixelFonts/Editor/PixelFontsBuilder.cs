using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PixelFonts.EditorTools
{
    /// <summary>
    /// Sets up the Pixel Fonts .ttf files for legacy UI Text (hinted raster, base size) and builds their TextMeshPro
    /// font assets: raster glyphs at the base size, point filtering, every character pre-baked (static atlas).
    /// The package already contains the font assets; use this if your Unity version can't read them, or after
    /// editing a .ttf. Menu: Tools > Pixel Fonts > Rebuild TextMeshPro Font Assets.
    /// Existing font assets are re-baked in place, so texts that use them keep their font.
    /// </summary>
    public static class PixelFontsBuilder
    {
        /// <summary>Font file name and base size in pixels.</summary>
        public static readonly KeyValuePair<string, int>[] Fonts =
        {
            new KeyValuePair<string, int>("PattyPixel-Regular", 12),
            new KeyValuePair<string, int>("PattyPixel-Bold", 12),
            new KeyValuePair<string, int>("PicklePixel-Regular", 10),
            new KeyValuePair<string, int>("BunPixel-Regular", 16),
        };

        const string BitmapShader = "TextMeshPro/Mobile/Bitmap";

        [MenuItem("Tools/Pixel Fonts/Rebuild TextMeshPro Font Assets")]
        static void RebuildMenu()
        {
            Build(true);
        }

        [MenuItem("Tools/Pixel Fonts/Set Up Font Import Settings")]
        static void ImportMenu()
        {
            var root = PackRoot();
            if (root == null) { Debug.LogError("[Pixel Fonts] Could not find Fonts/PattyPixel-Regular.ttf."); return; }
            foreach (var f in Fonts) SetUpImporter(root + "/Fonts/" + f.Key + ".ttf", f.Value);
            Debug.Log("[Pixel Fonts] Font import settings checked.");
        }

        /// <summary>The pack folder (the one holding Fonts/), wherever it was moved to.</summary>
        public static string PackRoot()
        {
            foreach (var guid in AssetDatabase.FindAssets("PattyPixel-Regular t:Font"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                const string tail = "/Fonts/PattyPixel-Regular.ttf";
                if (path.EndsWith(tail)) return path.Substring(0, path.Length - tail.Length);
            }
            return null;
        }

        /// <summary>Path of the TextMeshPro font asset for a font file name, e.g. "PattyPixel-Regular".</summary>
        public static string AssetPath(string root, string file)
        {
            return root + "/TextMeshPro/" + file + " TMP.asset";
        }

        /// <summary>
        /// Builds the font assets. force = false only builds the ones that are missing or can't be loaded.
        /// Returns a one-line summary per font.
        /// </summary>
        public static List<string> Build(bool force)
        {
            var report = new List<string>();
            var root = PackRoot();
            if (root == null)
            {
                Debug.LogError("[Pixel Fonts] Could not find Fonts/PattyPixel-Regular.ttf in the project.");
                return report;
            }
            if (Shader.Find(BitmapShader) == null)
            {
                Debug.LogError("[Pixel Fonts] TextMeshPro's shaders are missing. Import them with Window > TextMeshPro > "
                               + "Import TMP Essential Resources, then run this again.");
                return report;
            }
            if (!AssetDatabase.IsValidFolder(root + "/TextMeshPro")) AssetDatabase.CreateFolder(root, "TextMeshPro");
            string chars = Candidates();
            foreach (var f in Fonts)
            {
                string ttf = root + "/Fonts/" + f.Key + ".ttf";
                SetUpImporter(ttf, f.Value);
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
                if (font == null) { report.Add(f.Key + ": font file missing"); continue; }
                string path = AssetPath(root, f.Key);
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (existing != null && !force)
                {
                    report.Add(f.Key + ": kept (" + existing.characterTable.Count + " characters)");
                    continue;
                }
                string updated = existing != null ? Update(existing, chars) : null;
                if (updated != null)
                {
                    report.Add(f.Key + ": " + updated);
                    continue;
                }
                if (existing != null || AssetDatabase.LoadMainAssetAtPath(path) != null || System.IO.File.Exists(path))
                    AssetDatabase.DeleteAsset(path);
                report.Add(f.Key + ": " + Create(font, f.Key, f.Value, path, chars));
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            foreach (var line in report) Debug.Log("[Pixel Fonts] " + line);
            return report;
        }

        /// <summary>
        /// Re-bakes an existing font asset in place, so scenes and prefabs that use it keep working.
        /// Returns null if this TextMeshPro version can't do that (the asset is then made again).
        /// </summary>
        static string Update(TMP_FontAsset fa, string chars)
        {
            var clear = typeof(TMP_FontAsset).GetMethod("ClearFontAssetData",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance, null, new[] { typeof(bool) }, null);
            if (clear == null || fa.atlasTexture == null) return null;
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            if (fa.sourceFontFile == null)
            {
                fa.atlasPopulationMode = AtlasPopulationMode.Static;
                return null;
            }
            clear.Invoke(fa, new object[] { false });
            string missing;
            fa.TryAddCharacters(chars, out missing);
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            var tex = fa.atlasTexture;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return "re-baked in place, " + fa.characterTable.Count + " characters, atlas " + tex.width + "x" + tex.height;
        }

        static string Create(Font font, string name, int size, string path, string chars)
        {
            int atlas = 512;
            var fa = TMP_FontAsset.CreateFontAsset(font, size, 1, GlyphRenderMode.RASTER_HINTED, atlas, atlas,
                                                   AtlasPopulationMode.Dynamic, false);
            if (fa == null) return "FAILED to create the font asset";
            fa.name = name + " TMP";
            AssetDatabase.CreateAsset(fa, path);
            var tex = fa.atlasTexture;
            tex.name = name + " Atlas";
            tex.filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(tex, fa);
            var mat = fa.material;
            mat.name = name + " Material";
            AssetDatabase.AddObjectToAsset(mat, fa);

            string missing;
            fa.TryAddCharacters(chars, out missing);
            fa.atlasPopulationMode = AtlasPopulationMode.Static;

            tex = fa.atlasTexture;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(mat);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa.characterTable.Count + " characters, " + fa.glyphTable.Count + " glyphs, atlas "
                   + tex.width + "x" + tex.height + ", base size " + size + " px";
        }

        /// <summary>Every code point the fonts could contain; the ones a font lacks are skipped.</summary>
        static string Candidates()
        {
            var sb = new StringBuilder();
            int[][] ranges =
            {
                new[] { 0x20, 0x7E }, new[] { 0xA0, 0x2FF }, new[] { 0x2000, 0x2BFF }, new[] { 0xE000, 0xE0FF },
            };
            foreach (var r in ranges)
                for (int c = r[0]; c <= r[1]; c++)
                    sb.Append((char)c);
            return sb.ToString();
        }

        /// <summary>Hinted raster at the base size: sharp glyphs for legacy UI Text and TextMesh.</summary>
        public static void SetUpImporter(string path, int size)
        {
            var imp = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
            if (imp == null) return;
            bool changed = false;
            if (imp.fontSize != size) { imp.fontSize = size; changed = true; }
            if (imp.fontRenderingMode != FontRenderingMode.HintedRaster) { imp.fontRenderingMode = FontRenderingMode.HintedRaster; changed = true; }
            if (imp.fontTextureCase != FontTextureCase.Dynamic) { imp.fontTextureCase = FontTextureCase.Dynamic; changed = true; }
            if (imp.ascentCalculationMode != AscentCalculationMode.FaceAscender) { imp.ascentCalculationMode = AscentCalculationMode.FaceAscender; changed = true; }
            if (!imp.includeFontData) { imp.includeFontData = true; changed = true; }
            if (changed) imp.SaveAndReimport();
        }
    }
}
