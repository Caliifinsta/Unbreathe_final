using System;
using TMPro;
using UnityEngine;

namespace PixelFonts
{
    /// <summary>
    /// A hard 1-pixel drop shadow or outline for pixel fonts in TextMeshPro, measured in font pixels, so it stays
    /// pixel-exact at 1x, 2x, 3x ... (TextMeshPro's own outline and underlay need SDF fonts and come out soft).
    /// Add it next to a TextMeshPro - Text (UI) or TextMeshPro component. Works with rich text colours,
    /// PixelTypewriter and every alignment. Shadows are drawn in the same mesh, behind the letters.
    /// Note: it re-orders the text's vertices (shadows first), so scripts that move letters through
    /// textInfo.characterInfo[i].vertexIndex should not be combined with it on the same text.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Pixel Fonts/Pixel Text Shadow")]
    public class PixelTextShadow : MonoBehaviour
    {
        public enum Style
        {
            Shadow,            // one copy at the offset (default: 1 px right, 1 px down)
            Outline,           // a 1 px outline all around
            OutlineAndShadow,  // outline plus a 2 px deep shadow underneath, for big titles
        }

        public Style style = Style.Shadow;
        public Color32 color = new Color32(14, 14, 26, 255);
        [Tooltip("Shadow offset in font pixels (x right, y up). Used by the Shadow style.")]
        public Vector2Int offset = new Vector2Int(1, -1);

        static readonly Vector2Int[] OutlineOffsets =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };

        static readonly Vector2Int[] OutlineShadowOffsets =
        {
            new Vector2Int(-1, -2), new Vector2Int(0, -2), new Vector2Int(1, -2),
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };

        readonly Vector2Int[] _single = new Vector2Int[1];
        TMP_Text _text;

        void OnEnable()
        {
            _text = GetComponent<TMP_Text>();
            _text.OnPreRenderText += AddShadow;
            Refresh();
        }

        void OnDisable()
        {
            if (_text == null) return;
            _text.OnPreRenderText -= AddShadow;
            Refresh();
        }

        void OnValidate()
        {
            if (isActiveAndEnabled) Refresh();
        }

        /// <summary>Rebuilds the text mesh (call after changing the fields from code).</summary>
        public void Refresh()
        {
            if (_text != null && _text.isActiveAndEnabled) _text.havePropertiesChanged = true;
        }

        Vector2Int[] Offsets()
        {
            switch (style)
            {
                case Style.Outline: return OutlineOffsets;
                case Style.OutlineAndShadow: return OutlineShadowOffsets;
                default:
                    _single[0] = offset;
                    return _single;
            }
        }

        void AddShadow(TMP_TextInfo info)
        {
            if (!isActiveAndEnabled || info == null || info.meshInfo == null || info.meshInfo.Length == 0) return;
            float unit = 0f;   // one font pixel in mesh units
            for (int i = 0; i < info.characterCount; i++)
            {
                if (!info.characterInfo[i].isVisible) continue;
                unit = info.characterInfo[i].scale;
                break;
            }
            ref TMP_MeshInfo mesh = ref info.meshInfo[0];
            if (mesh.vertices == null) return;
            int count = mesh.vertexCount;
            if (unit <= 0f || count == 0)
            {
                if (mesh.vertices.Length > count) Array.Clear(mesh.vertices, count, mesh.vertices.Length - count);
                return;
            }
            var offsets = Offsets();
            int copies = offsets.Length;
            int total = count * (copies + 1);
            if (total / 4 > 16383) return;   // TextMeshPro's per-mesh limit
            if (mesh.vertices.Length < total) mesh.ResizeMeshInfo(total / 4);

            // letters go last so they draw on top; shadows fill the space before them
            int top = count * copies;
            Array.Copy(mesh.vertices, 0, mesh.vertices, top, count);
            Array.Copy(mesh.uvs0, 0, mesh.uvs0, top, count);
            Array.Copy(mesh.uvs2, 0, mesh.uvs2, top, count);
            Array.Copy(mesh.colors32, 0, mesh.colors32, top, count);
            for (int c = 0; c < copies; c++)
            {
                int start = c * count;
                var shift = new Vector3(offsets[c].x * unit, offsets[c].y * unit, 0f);
                Array.Copy(mesh.uvs0, top, mesh.uvs0, start, count);
                Array.Copy(mesh.uvs2, top, mesh.uvs2, start, count);
                for (int v = 0; v < count; v++)
                {
                    mesh.vertices[start + v] = mesh.vertices[top + v] + shift;
                    var src = mesh.colors32[top + v];
                    mesh.colors32[start + v] = new Color32(color.r, color.g, color.b, (byte)(color.a * src.a / 255));
                }
            }
            // a longer text drawn earlier can leave old quads after the new end
            if (mesh.vertices.Length > total) Array.Clear(mesh.vertices, total, mesh.vertices.Length - total);
            mesh.vertexCount = total;
        }
    }
}
