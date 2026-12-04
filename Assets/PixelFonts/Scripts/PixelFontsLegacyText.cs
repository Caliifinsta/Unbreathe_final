using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelFonts
{
    /// <summary>
    /// Keeps legacy UI Text and TextMesh sharp with the Pixel Fonts .ttf files. Unity draws dynamic fonts from a
    /// texture it builds at runtime, and that texture uses smooth (bilinear) filtering, which blurs pixel fonts.
    /// This switches it to point filtering, again whenever Unity rebuilds it. Nothing to set up: it starts by
    /// itself in the editor and in builds. TextMeshPro does not need it (its font assets are point-filtered).
    /// For your own pixel fonts, add their names to FontNames; for fonts loaded later (Addressables, asset
    /// bundles), call PixelFontsLegacyText.Apply(font) once after loading.
    /// </summary>
    public static class PixelFontsLegacyText
    {
        /// <summary>Font asset names that get point filtering.</summary>
        public static readonly HashSet<string> FontNames = new HashSet<string>
        {
            "PattyPixel-Regular", "PattyPixel-Bold", "PicklePixel-Regular", "BunPixel-Regular",
        };

        static readonly List<Font> Known = new List<Font>();
        static bool _started;

#if UNITY_EDITOR
        static double _nextScan;

        [UnityEditor.InitializeOnLoadMethod]
        static void StartInEditor()
        {
            Start();
            // in the editor fonts load whenever a scene or prefab opens, so look for new ones now and then
            UnityEditor.EditorApplication.update += () =>
            {
                if (UnityEditor.EditorApplication.timeSinceStartup < _nextScan) return;
                _nextScan = UnityEditor.EditorApplication.timeSinceStartup + 2.0;
                Scan();
            };
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartInPlayer()
        {
            Start();
        }

        static void Start()
        {
            if (!_started)
            {
                _started = true;
                Font.textureRebuilt += OnTextureRebuilt;
                SceneManager.sceneLoaded += (scene, mode) => Scan();
                Canvas.willRenderCanvases += CheckKnown;
            }
            Scan();
        }

        /// <summary>Point-filters one font's texture now and keeps it that way. Safe to call more than once.</summary>
        public static void Apply(Font font)
        {
            if (font == null) return;
            if (!Known.Contains(font)) Known.Add(font);
            Fix(font);
        }

        /// <summary>Looks through the loaded fonts for the ones in FontNames.</summary>
        public static void Scan()
        {
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && FontNames.Contains(f.name)) Apply(f);
        }

        static void OnTextureRebuilt(Font font)
        {
            if (font != null && (Known.Contains(font) || FontNames.Contains(font.name))) Apply(font);
        }

        static void CheckKnown()
        {
            for (int i = Known.Count - 1; i >= 0; i--)
            {
                if (Known[i] == null) Known.RemoveAt(i);
                else Fix(Known[i]);
            }
        }

        static void Fix(Font font)
        {
            var mat = font.material;
            var tex = mat != null ? mat.mainTexture : null;
            if (tex != null && tex.filterMode != FilterMode.Point) tex.filterMode = FilterMode.Point;
        }
    }
}
