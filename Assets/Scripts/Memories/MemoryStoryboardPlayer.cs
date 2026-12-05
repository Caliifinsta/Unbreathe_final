using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unbreathe.Audio;
using Unbreathe.Dialogue;
using Unbreathe.Physics;
using Unbreathe.Sanity;
using Unbreathe.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Memories
{
    /// <summary>
    /// Visor de Storyboard hoja por hoja para Memoria01 (Escenario 1).
    /// Muestra primero la fotografía FotoAmigos reconstruida completa y luego avanza
    /// viñeta por viñeta (Panel 1 al Panel 6) con transición suave de fade + zoom sutil.
    /// Al terminar, recupera +30 de cordura, registra Memoria01 en el álbum,
    /// lanza el diálogo final en DialogueManager y apunta ObjectiveIndicator a la puerta.
    /// </summary>
    public class MemoryStoryboardPlayer : MonoBehaviour
    {
        public static MemoryStoryboardPlayer Instance { get; private set; }

        [Header("Interfaz (StoryboardCanvas)")]
        [SerializeField] private GameObject storyboardRoot;
        [SerializeField] private CanvasGroup rootCanvasGroup;
        [SerializeField] private RawImage reconstructedPhotoImage;
        [SerializeField] private Image panelImage;
        [SerializeField] private CanvasGroup imageCanvasGroup;
        [SerializeField] private TMP_Text captionText;
        [SerializeField] private TMP_Text pageIndicatorText;

        [Header("Contenido de FotoAmigos y Memoria01")]
        [SerializeField] private Texture2D reconstructedPhotoTexture;
        [SerializeField] private Sprite[] storyboardPanels = new Sprite[6];
        [TextArea(2, 3)]
        [SerializeField] private string[] panelCaptions = new string[]
        {
            "",
            "",
            "",
            "",
            "",
            "«Antes encontraba cualquier excusa para salir. Ahora encontraba cualquier excusa para quedarme.»"
        };

        [Header("Transiciones")]
        [SerializeField] private bool skipReconstructedPhoto = false;
        [SerializeField] private float photoRevealDuration = 2.6f;
        [SerializeField] private float fadeDuration = 0.45f;
        [SerializeField] private float subtleZoomMax = 1.045f;

        [Header("Cierre del Escenario 1")]
        [SerializeField] private float sanityCompletionReward = 30f;
        [SerializeField] private MemoryData memoria01Asset;
        [SerializeField] private Transform exitDoorTarget;
        [SerializeField] private string finalObjectiveText = "Objetivo: Dirígete al edificio del departamento";
        [SerializeField] private DialogueLine[] finalDialogueLines = new DialogueLine[]
        {
            new DialogueLine("Karol", "Ese lugar... lo conozco.", KarolExpression.Sorprendida),
            new DialogueLine("Karol", "Creo que ahí vivía.", KarolExpression.Neutral)
        };

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private ObjectiveIndicator objectiveIndicator;
        [SerializeField] private MemoryAlbumManager albumManager;

        [Header("Música de Recuerdos")]
        [SerializeField] private AudioSource memoryAudioSource;
        [SerializeField] private AudioClip memoryMusicClip;
        [Range(0f, 1f)]
        [SerializeField] private float memoryMusicVolume = 0.45f;
        [SerializeField] private float musicFadeDuration = 1.2f;
        [SerializeField] private AmbientMusicPlayer ambientMusicPlayer;

        private bool isPlaying = false;
        private Coroutine playRoutine;
        private Coroutine memoryMusicFadeRoutine;
        private Action onCustomCompleteCallback;

        public bool IsPlaying => isPlaying;

        /// <summary>
        /// Se invoca cada vez que el storyboard muestra un panel (índice 0-based y sprite).
        /// Permite sincronizar la proyección 3D en el Screen del teatro.
        /// </summary>
        public event Action<int, Sprite> OnPanelDisplayed;

        /// <summary>
        /// Inicia la secuencia del storyboard con un callback opcional al terminar.
        /// </summary>
        public void PlayStoryboard(Action onComplete)
        {
            onCustomCompleteCallback = onComplete;
            PlayMemoria01();
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (!isPlaying && storyboardRoot != null)
            {
                storyboardRoot.SetActive(false);
            }

            if (memoryAudioSource == null)
            {
                memoryAudioSource = GetComponent<AudioSource>();
            }
            if (memoryAudioSource != null)
            {
                memoryAudioSource.loop = true;
                memoryAudioSource.playOnAwake = false;
                memoryAudioSource.spatialBlend = 0f;
                memoryAudioSource.volume = 0f;
                if (memoryMusicClip != null)
                {
                    memoryAudioSource.clip = memoryMusicClip;
                }
            }

            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (sanityManager == null) sanityManager = FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (objectiveIndicator == null) objectiveIndicator = FindFirstObjectByType<ObjectiveIndicator>(FindObjectsInactive.Include);
            if (albumManager == null) albumManager = MemoryAlbumManager.Instance ?? FindFirstObjectByType<MemoryAlbumManager>();
            if (ambientMusicPlayer == null) ambientMusicPlayer = FindFirstObjectByType<AmbientMusicPlayer>();
            if (exitDoorTarget == null)
            {
                var door = GameObject.Find("Puerta_Transicion_SegundoPlano");
                if (door != null) exitDoorTarget = door.transform;
            }
        }

        /// <summary>
        /// Inicia la secuencia: FotoAmigos completa -> 6 viñetas de Memoria01 -> cierre del Escenario 1.
        /// </summary>
        public void PlayMemoria01()
        {
            if (isPlaying) return;
            ResolveReferences();

            if (playRoutine != null) StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(StoryboardSequenceRoutine());
        }

        private IEnumerator StoryboardSequenceRoutine()
        {
            isPlaying = true;

            // Transición musical: bajar música de fondo y subir Musica de Recuerdos
            BeginMemoryMusicTransition();

            // 1. Pausar jugador y bajada de cordura
            if (playerController != null) playerController.enabled = false;
            if (sanityManager != null) sanityManager.SetAutoDecay(false);

            // 2. Activar StoryboardCanvas
            if (storyboardRoot != null) storyboardRoot.SetActive(true);
            if (rootCanvasGroup != null)
            {
                rootCanvasGroup.alpha = 0f;
                rootCanvasGroup.blocksRaycasts = true;
            }

            if (!skipReconstructedPhoto && reconstructedPhotoTexture != null)
            {
                // Preparar foto reconstruida
                if (reconstructedPhotoImage != null)
                {
                    reconstructedPhotoImage.texture = reconstructedPhotoTexture;
                    reconstructedPhotoImage.gameObject.SetActive(true);
                    reconstructedPhotoImage.transform.localScale = Vector3.one;
                }
                if (panelImage != null) panelImage.gameObject.SetActive(false);
                if (imageCanvasGroup != null) imageCanvasGroup.alpha = 1f;
                if (captionText != null) captionText.text = "Fotografía reconstruida...";
                if (pageIndicatorText != null) pageIndicatorText.text = "[Espacio / Clic] Ver recuerdo";

                // Fade in general
                yield return StartCoroutine(FadeCanvasGroup(rootCanvasGroup, 0f, 1f, fadeDuration));
                yield return null;

                float photoTimer = 0f;
                while (photoTimer < photoRevealDuration)
                {
                    photoTimer += Time.deltaTime;
                    if (reconstructedPhotoImage != null)
                    {
                        float t = Mathf.Clamp01(photoTimer / photoRevealDuration);
                        reconstructedPhotoImage.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.03f, t);
                    }
                    if (CheckAdvanceInput()) break;
                    yield return null;
                }

                yield return StartCoroutine(FadeCanvasGroup(imageCanvasGroup, 1f, 0f, fadeDuration * 0.7f));
                if (reconstructedPhotoImage != null) reconstructedPhotoImage.gameObject.SetActive(false);
            }
            else
            {
                if (reconstructedPhotoImage != null) reconstructedPhotoImage.gameObject.SetActive(false);
                if (imageCanvasGroup != null) imageCanvasGroup.alpha = 0f;
                yield return StartCoroutine(FadeCanvasGroup(rootCanvasGroup, 0f, 1f, fadeDuration));
                yield return null;
            }

            if (panelImage != null) panelImage.gameObject.SetActive(true);

            // 3. Recorrer las 6 viñetas (Panel 1 al Panel 6)
            int totalPanels = storyboardPanels != null ? storyboardPanels.Length : 0;
            for (int i = 0; i < totalPanels; i++)
            {
                Sprite currentSprite = storyboardPanels[i];
                OnPanelDisplayed?.Invoke(i, currentSprite);

                if (panelImage != null)
                {
                    panelImage.sprite = currentSprite;
                    panelImage.preserveAspect = true;
                    panelImage.transform.localScale = Vector3.one;
                }

                string caption = (panelCaptions != null && i < panelCaptions.Length) ? panelCaptions[i] : "";
                if (captionText != null) captionText.text = caption;

                if (pageIndicatorText != null)
                {
                    string actionLabel = (i < totalPanels - 1) ? "Siguiente página" : "Finalizar";
                    pageIndicatorText.text = $"[Espacio / Clic] {actionLabel} ({i + 1}/{totalPanels})";
                }

                // Fade In de la viñeta
                yield return StartCoroutine(FadeCanvasGroup(imageCanvasGroup, 0f, 1f, fadeDuration));

                // Esperar a que el jugador presione Espacio, E o Clic izquierdo con zoom sutil continuo
                float panelTimer = 0f;
                while (true)
                {
                    panelTimer += Time.deltaTime;
                    if (panelImage != null)
                    {
                        float zoomT = Mathf.Clamp01(panelTimer / 6f);
                        panelImage.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * subtleZoomMax, zoomT);
                    }

                    if (CheckAdvanceInput())
                    {
                        break;
                    }
                    yield return null;
                }

                // Fade Out antes de la siguiente viñeta
                yield return StartCoroutine(FadeCanvasGroup(imageCanvasGroup, 1f, 0f, fadeDuration * 0.6f));
                yield return null;
            }

            // 4. Cerrar visor con Fade Out suave y restaurar música ambiental de la escena
            EndMemoryMusicTransition();
            yield return StartCoroutine(FadeCanvasGroup(rootCanvasGroup, 1f, 0f, fadeDuration));
            if (rootCanvasGroup != null) rootCanvasGroup.blocksRaycasts = false;
            if (storyboardRoot != null) storyboardRoot.SetActive(false);

            isPlaying = false;
            playRoutine = null;

            // Si se pasó un callback personalizado (ej. Escenario 2 o 3), delegarle el cierre sin sobreescribir Memoria01
            if (onCustomCompleteCallback != null)
            {
                Action cb = onCustomCompleteCallback;
                onCustomCompleteCallback = null;
                cb.Invoke();
                yield break;
            }

            // 5. Recompensa de cierre del Escenario 1
            if (sanityManager != null)
            {
                sanityManager.RecoverSanity(sanityCompletionReward);
            }

            // Registrar Memoria01 como desbloqueada en el álbum de recuerdos y en InventoryManager
            if (albumManager != null && memoria01Asset != null)
            {
                albumManager.UnlockMemorySilent(memoria01Asset);
            }
            if (Unbreathe.Inventory.InventoryManager.Instance != null)
            {
                Sprite thumb = memoria01Asset != null && memoria01Asset.photo != null
                    ? memoria01Asset.photo
                    : (storyboardPanels != null && storyboardPanels.Length >= 5 ? storyboardPanels[4] : null);
                Unbreathe.Inventory.InventoryManager.Instance.UnlockMemory(
                    "memoria_01",
                    "Foto con amigos",
                    thumb,
                    true
                );
            }

            // 6. Lanzar diálogo final en DialogueManager (Escenario 1)
            if (dialogueManager != null && finalDialogueLines != null && finalDialogueLines.Length > 0)
            {
                dialogueManager.StartDialogue(finalDialogueLines, OnFinalDialogueCompleted);
            }
            else
            {
                OnFinalDialogueCompleted();
            }
        }

        private void OnFinalDialogueCompleted()
        {
            if (playerController != null) playerController.enabled = true;
            if (sanityManager != null) sanityManager.SetAutoDecay(true);

            if (objectiveIndicator != null && exitDoorTarget != null)
            {
                objectiveIndicator.SetObjective(exitDoorTarget, finalObjectiveText);
            }
        }

        private void BeginMemoryMusicTransition()
        {
            if (ambientMusicPlayer != null)
            {
                ambientMusicPlayer.FadeOut(musicFadeDuration);
            }

            if (memoryAudioSource != null)
            {
                if (memoryMusicClip != null && memoryAudioSource.clip != memoryMusicClip)
                {
                    memoryAudioSource.clip = memoryMusicClip;
                }

                if (memoryAudioSource.clip != null)
                {
                    memoryAudioSource.loop = true;
                    if (!memoryAudioSource.isPlaying)
                    {
                        memoryAudioSource.volume = 0f;
                        memoryAudioSource.Play();
                    }
                    StartMemoryAudioFade(memoryMusicVolume, musicFadeDuration, false);
                }
            }
        }

        private void EndMemoryMusicTransition()
        {
            if (memoryAudioSource != null && memoryAudioSource.isPlaying)
            {
                StartMemoryAudioFade(0f, musicFadeDuration, true);
            }

            if (ambientMusicPlayer != null)
            {
                ambientMusicPlayer.RestoreVolume(musicFadeDuration);
            }
        }

        private void StartMemoryAudioFade(float targetVolume, float duration, bool stopWhenZero)
        {
            if (memoryMusicFadeRoutine != null)
            {
                StopCoroutine(memoryMusicFadeRoutine);
            }
            memoryMusicFadeRoutine = StartCoroutine(FadeMemoryAudioRoutine(targetVolume, duration, stopWhenZero));
        }

        private IEnumerator FadeMemoryAudioRoutine(float targetVolume, float duration, bool stopWhenZero)
        {
            if (memoryAudioSource == null)
            {
                memoryMusicFadeRoutine = null;
                yield break;
            }

            float startVol = memoryAudioSource.volume;
            if (duration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    memoryAudioSource.volume = Mathf.Lerp(startVol, targetVolume, Mathf.Clamp01(elapsed / duration));
                    yield return null;
                }
            }

            memoryAudioSource.volume = targetVolume;
            if (stopWhenZero && targetVolume <= 0.001f)
            {
                memoryAudioSource.Stop();
            }
            memoryMusicFadeRoutine = null;
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float elapsed = 0f;
            group.alpha = from;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            group.alpha = to;
        }

        private bool CheckAdvanceInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }
            return false;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Space) ||
                   UnityEngine.Input.GetKeyDown(KeyCode.E) ||
                   UnityEngine.Input.GetMouseButtonDown(0);
#endif
        }
    }
}
