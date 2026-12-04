using UnityEngine;
using UnityEngine.UI;

namespace PixelFonts
{
    /// <summary>
    /// Scales a Canvas by whole numbers only (1x, 2x, 3x ...), the biggest that fits the screen, so pixel fonts and
    /// pixel-art UI stay sharp at every resolution. Lay out your UI for the reference resolution (for example
    /// 320x180); on a 1920x1080 screen it is drawn at 6x. Put it on the Canvas (it drives the Canvas Scaler).
    /// Font sizes then stay at the fonts' base sizes: 12 for Patty Pixel, 10 for Pickle Pixel, 16 for Bun Pixel.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    [AddComponentMenu("Pixel Fonts/Pixel Canvas Scaler")]
    public class PixelCanvasScaler : MonoBehaviour
    {
        [Tooltip("The size your UI is laid out for, in UI pixels.")]
        public Vector2Int referenceResolution = new Vector2Int(320, 180);
        [Tooltip("Never scale above this (0 = no limit).")]
        public int maxScale;

        Canvas _canvas;
        CanvasScaler _scaler;

        /// <summary>The whole-number scale in use.</summary>
        public int Scale { get; private set; } = 1;

        void OnEnable() { Apply(); }
        void Update() { Apply(); }

        /// <summary>Works out the scale for the current screen size and applies it.</summary>
        public void Apply()
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_canvas == null || !_canvas.isRootCanvas) return;
            Vector2 size = PixelSize(_canvas);
            float fx = size.x / Mathf.Max(1, referenceResolution.x), fy = size.y / Mathf.Max(1, referenceResolution.y);
            int s = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(fx, fy) + 0.0001f));
            if (maxScale > 0) s = Mathf.Min(s, maxScale);
            Scale = s;
            if (_scaler != null)
            {
                if (_scaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize)
                    _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                if (!Mathf.Approximately(_scaler.scaleFactor, s)) _scaler.scaleFactor = s;
            }
            else if (!Mathf.Approximately(_canvas.scaleFactor, s))
            {
                _canvas.scaleFactor = s;
            }
        }

        static Vector2 PixelSize(Canvas canvas)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != null)
                return new Vector2(canvas.worldCamera.pixelWidth, canvas.worldCamera.pixelHeight);
            Vector2 size = canvas.renderingDisplaySize;
            if (size.x < 1f || size.y < 1f) size = new Vector2(Screen.width, Screen.height);
            return size;
        }
    }
}
