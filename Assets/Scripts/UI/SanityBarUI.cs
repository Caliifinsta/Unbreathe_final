using UnityEngine;
using TMPro;
using Unbreathe.Cutscenes;
using Unbreathe.Sanity;

namespace Unbreathe.UI
{
    /// <summary>
    /// Controlador pixel art de la barra de cordura en el HUD (uGUI).
    /// Muestra el nivel actual de cordura en tiempo real con transiciones suaves,
    /// cambio de sprites/tonos por umbral (>60% alto, 30%-60% advertencia, <30% crítico)
    /// y parpadeo animado de alerta en estado crítico.
    /// Cumple AGENTS.md: referencias cacheadas en Awake()/Start(), cero Find/GetComponent en Update().
    /// </summary>
    public class SanityBarUI : MonoBehaviour
    {
        [Header("Referencias UI")]
        [Tooltip("Slider opcional (respaldo si no se usa fillImage).")]
        [SerializeField] private UnityEngine.UI.Slider sanitySlider;

        [Tooltip("Imagen con tipo Filled (Horizontal) para el relleno pixel art de la barra.")]
        [SerializeField] private UnityEngine.UI.Image fillImage;

        [Tooltip("Marco circular pixel art del badge del ojo.")]
        [SerializeField] private UnityEngine.UI.Image badgeFrameImage;

        [Tooltip("Indicador de alerta alrededor del badge que parpadea cuando la cordura < 30%.")]
        [SerializeField] private UnityEngine.UI.Image alertPulseImage;

        [Tooltip("Texto indicador de cordura con fuente Patty Pixel.")]
        [SerializeField] private TMP_Text labelText;

        [Header("Sprites Pixel Art por Estado")]
        [SerializeField] private Sprite highFillSprite;
        [SerializeField] private Sprite warningFillSprite;
        [SerializeField] private Sprite criticalFillSprite;

        [SerializeField] private Sprite normalBadgeSprite;
        [SerializeField] private Sprite warningBadgeSprite;
        [SerializeField] private Sprite criticalBadgeSprite;

        [SerializeField] private Sprite[] alertPulseFrames;

        [Header("Umbrales y Colores")]
        [Range(0f, 1f)]
        [SerializeField] private float highThreshold = 0.60f;

        [Range(0f, 1f)]
        [SerializeField] private float criticalThreshold = 0.30f;

        [Tooltip("Tinte aplicado al relleno en estado alto (>60%). Blanco conserva el color del sprite pixel art.")]
        [SerializeField] private Color highTint = Color.white;

        [Tooltip("Tinte aplicado al relleno en estado medio (30%-60%).")]
        [SerializeField] private Color warningTint = new Color(0.95f, 0.85f, 0.72f, 1f);

        [Tooltip("Tinte aplicado al relleno en estado crítico (<30%).")]
        [SerializeField] private Color criticalTint = Color.white;

        [Tooltip("Color del texto en estado normal/alto.")]
        [SerializeField] private Color labelNormalColor = new Color(0.92f, 0.90f, 0.87f, 1f);

        [Tooltip("Color del texto en estado advertencia.")]
        [SerializeField] private Color labelWarningColor = new Color(0.96f, 0.78f, 0.42f, 1f);

        [Tooltip("Color del texto en estado crítico.")]
        [SerializeField] private Color labelCriticalColor = new Color(0.95f, 0.36f, 0.36f, 1f);

        [Header("Animación y Suavizado")]
        [SerializeField] private float smoothSpeed = 8f;
        [SerializeField] private float alertPulseSpeed = 4.5f;
        [SerializeField] private float alertFrameRate = 8f;

        private SanityManager sanityManager;
        private IntroCutsceneManager introCutsceneManager;
        private CanvasGroup barCanvasGroup;
        private UnityEngine.UI.Image sliderFillImage;
        private float displayedNormalized = 1f;
        private int lastDisplayedPercent = -1;
        private int currentTier = -1; // 2 = high, 1 = warning, 0 = critical

        private void Awake()
        {
            barCanvasGroup = GetComponent<CanvasGroup>();
            if (barCanvasGroup == null) barCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();

            if (sanitySlider == null) sanitySlider = GetComponentInChildren<UnityEngine.UI.Slider>();
            if (sanitySlider != null && sanitySlider.fillRect != null)
            {
                sliderFillImage = sanitySlider.fillRect.GetComponent<UnityEngine.UI.Image>();
            }

            if (fillImage == null && sanitySlider == null)
            {
                var images = GetComponentsInChildren<UnityEngine.UI.Image>(true);
                for (int i = 0; i < images.Length; i++)
                {
                    if (images[i].type == UnityEngine.UI.Image.Type.Filled)
                    {
                        fillImage = images[i];
                        break;
                    }
                }
            }

            if (alertPulseImage != null)
            {
                alertPulseImage.enabled = false;
            }
        }

        private void Start()
        {
            ResolveSanityManager();
        }

        private void ResolveSanityManager()
        {
            sanityManager = SanityManager.Instance;
            if (sanityManager == null)
            {
                sanityManager = GetComponentInParent<SanityManager>();
            }
            if (sanityManager == null)
            {
                sanityManager = FindFirstObjectByType<SanityManager>();
            }

            if (sanityManager != null)
            {
                sanityManager.OnSanityChanged -= OnSanityChanged;
                sanityManager.OnSanityChanged += OnSanityChanged;
                UpdateDisplayInstant(sanityManager.CurrentSanity, sanityManager.MaxSanity);
            }
        }

        private void OnDestroy()
        {
            if (sanityManager != null)
            {
                sanityManager.OnSanityChanged -= OnSanityChanged;
            }
        }

        private void Update()
        {
            if (sanityManager == null && SanityManager.Instance != null)
            {
                sanityManager = SanityManager.Instance;
                sanityManager.OnSanityChanged -= OnSanityChanged;
                sanityManager.OnSanityChanged += OnSanityChanged;
                UpdateDisplayInstant(sanityManager.CurrentSanity, sanityManager.MaxSanity);
            }

            if (barCanvasGroup != null)
            {
                bool hideForIntro = introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished;
                barCanvasGroup.alpha = hideForIntro ? 0f : 1f;
            }

            if (sanityManager != null)
            {
                float targetNorm = sanityManager.NormalizedSanity;
                displayedNormalized = Mathf.Lerp(displayedNormalized, targetNorm, smoothSpeed * Time.deltaTime);
                ApplyNormalizedValue(displayedNormalized);
            }

            UpdateCriticalAlertAnimation();
        }

        private void OnSanityChanged(float current, float max)
        {
            // El suavizado y la actualización visual se procesan en Update
        }

        private void UpdateDisplayInstant(float current, float max)
        {
            displayedNormalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            currentTier = -1;
            lastDisplayedPercent = -1;
            ApplyNormalizedValue(displayedNormalized);
        }

        private void ApplyNormalizedValue(float norm)
        {
            int tier = norm > highThreshold ? 2 : (norm >= criticalThreshold ? 1 : 0);

            if (sanitySlider != null)
            {
                sanitySlider.value = norm;
                if (sliderFillImage != null)
                {
                    sliderFillImage.color = tier == 2 ? highTint : (tier == 1 ? warningTint : criticalTint);
                }
            }

            if (fillImage != null)
            {
                fillImage.fillAmount = norm;
            }

            if (tier != currentTier)
            {
                currentTier = tier;
                ApplyTierVisuals(tier);
            }

            if (labelText != null && sanityManager != null)
            {
                int percent = Mathf.RoundToInt(sanityManager.CurrentSanity);
                if (percent != lastDisplayedPercent)
                {
                    lastDisplayedPercent = percent;
                    labelText.text = $"CORDURA  {percent}%";
                }
            }
        }

        private void ApplyTierVisuals(int tier)
        {
            if (fillImage != null)
            {
                if (tier == 2)
                {
                    if (highFillSprite != null) fillImage.sprite = highFillSprite;
                    fillImage.color = highTint;
                }
                else if (tier == 1)
                {
                    if (warningFillSprite != null) fillImage.sprite = warningFillSprite;
                    fillImage.color = warningTint;
                }
                else
                {
                    if (criticalFillSprite != null) fillImage.sprite = criticalFillSprite;
                    fillImage.color = criticalTint;
                }
            }

            if (badgeFrameImage != null)
            {
                Sprite badgeSprite = tier == 2 ? normalBadgeSprite : (tier == 1 ? warningBadgeSprite : criticalBadgeSprite);
                if (badgeSprite != null)
                {
                    badgeFrameImage.sprite = badgeSprite;
                }
            }

            if (labelText != null)
            {
                labelText.color = tier == 2 ? labelNormalColor : (tier == 1 ? labelWarningColor : labelCriticalColor);
            }

            if (alertPulseImage != null)
            {
                alertPulseImage.enabled = (tier == 0);
            }
        }

        private void UpdateCriticalAlertAnimation()
        {
            if (alertPulseImage == null || currentTier != 0) return;

            if (!alertPulseImage.enabled) alertPulseImage.enabled = true;

            if (alertPulseFrames != null && alertPulseFrames.Length > 0)
            {
                int frameIndex = Mathf.FloorToInt(Time.unscaledTime * alertFrameRate) % alertPulseFrames.Length;
                if (alertPulseFrames[frameIndex] != null)
                {
                    alertPulseImage.sprite = alertPulseFrames[frameIndex];
                }
            }

            float alpha = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * alertPulseSpeed));
            Color c = alertPulseImage.color;
            c.a = alpha;
            alertPulseImage.color = c;
        }
    }
}
