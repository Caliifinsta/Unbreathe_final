using UnityEngine;

namespace Unbreathe.Cutscenes
{
    /// <summary>
    /// Controla la proyección cinematográfica sobre el MeshRenderer 'Screen' de GwangjuTheater_Interior
    /// y la Spot Light del proyector desde el fondo de la sala.
    /// Soporta tanto Texture2D completas como sub-sprites recortados (Memoria03_Panel1..5) mediante UV tiling/offset.
    /// </summary>
    public class TheaterProjectorController : MonoBehaviour
    {
        [Header("Pantalla y Proyector")]
        [SerializeField] private MeshRenderer screenRenderer;
        [SerializeField] private Light projectorSpotLight;

        [Header("Intensidades")]
        [SerializeField] private float dimSpotIntensity = 12f;
        [SerializeField] private float fullSpotIntensity = 38f;
        [SerializeField] private Color dimEmissionColor = new Color(0.42f, 0.48f, 0.62f, 1f);
        [SerializeField] private Color fullEmissionColor = new Color(0.95f, 0.92f, 0.86f, 1f);

        private Material screenMatInstance;

        private void Awake()
        {
            if (screenRenderer == null)
            {
                var screenGo = GameObject.Find("Screen");
                if (screenGo != null) screenRenderer = screenGo.GetComponent<MeshRenderer>();
            }

            if (screenRenderer != null)
            {
                // Crear instancia segura para no modificar el material compartido en disco durante Play Mode
                screenMatInstance = screenRenderer.material;
            }

            if (projectorSpotLight != null)
            {
                projectorSpotLight.enabled = false;
            }
        }

        /// <summary>
        /// Enciende el proyector con una vista tenue sobre Screen al encontrar la fotografía personal.
        /// </summary>
        public void TurnOnDimPreview(Texture2D previewTexture)
        {
            if (projectorSpotLight != null)
            {
                projectorSpotLight.enabled = true;
                projectorSpotLight.intensity = dimSpotIntensity;
            }

            ApplyTexture(previewTexture, Vector2.one, Vector2.zero, dimEmissionColor);
        }

        /// <summary>
        /// Proyecta una viñeta Sprite (ej. Memoria03_Panel1..5) ajustando el rect UV sobre Screen.
        /// </summary>
        public void ProjectSprite(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;

            if (projectorSpotLight != null)
            {
                projectorSpotLight.enabled = true;
                projectorSpotLight.intensity = fullSpotIntensity;
            }

            Texture2D tex = sprite.texture;
            Rect r = sprite.textureRect;
            Vector2 scale = new Vector2(r.width / tex.width, r.height / tex.height);
            Vector2 offset = new Vector2(r.x / tex.width, r.y / tex.height);

            ApplyTexture(tex, scale, offset, fullEmissionColor);
        }

        /// <summary>
        /// Proyecta una textura completa en Screen.
        /// </summary>
        public void ProjectTexture(Texture2D texture)
        {
            if (projectorSpotLight != null)
            {
                projectorSpotLight.enabled = true;
                projectorSpotLight.intensity = fullSpotIntensity;
            }

            ApplyTexture(texture, Vector2.one, Vector2.zero, fullEmissionColor);
        }

        public void TurnOff()
        {
            if (projectorSpotLight != null)
            {
                projectorSpotLight.enabled = false;
            }

            if (screenMatInstance != null)
            {
                screenMatInstance.DisableKeyword("_EMISSION");
                screenMatInstance.SetColor("_EmissionColor", Color.black);
            }
        }

        private void ApplyTexture(Texture2D tex, Vector2 scale, Vector2 offset, Color emission)
        {
            if (screenMatInstance == null && screenRenderer != null)
            {
                screenMatInstance = screenRenderer.material;
            }
            if (screenMatInstance == null) return;

            if (tex != null)
            {
                if (screenMatInstance.HasProperty("_BaseMap"))
                {
                    screenMatInstance.SetTexture("_BaseMap", tex);
                    screenMatInstance.SetTextureScale("_BaseMap", scale);
                    screenMatInstance.SetTextureOffset("_BaseMap", offset);
                }
                screenMatInstance.mainTexture = tex;
                screenMatInstance.mainTextureScale = scale;
                screenMatInstance.mainTextureOffset = offset;

                if (screenMatInstance.HasProperty("_EmissionMap"))
                {
                    screenMatInstance.SetTexture("_EmissionMap", tex);
                    screenMatInstance.SetTextureScale("_EmissionMap", scale);
                    screenMatInstance.SetTextureOffset("_EmissionMap", offset);
                }
            }

            screenMatInstance.EnableKeyword("_EMISSION");
            if (screenMatInstance.HasProperty("_EmissionColor"))
            {
                screenMatInstance.SetColor("_EmissionColor", emission);
            }
        }
    }
}
