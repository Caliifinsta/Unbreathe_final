using System.Collections;
using UnityEngine;
using TMPro;
using Unbreathe.Dialogue;
using Unbreathe.Physics;
using Unbreathe.Sanity;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Cutscenes
{
    /// <summary>
    /// Gestiona la cinemática de apertura en "Primer plano".
    /// Muestra la frase de apertura sobre fondo negro (4s o Espacio),
    /// realiza el fade-out hacia la calle y dispara el diálogo inicial en DialogueManager.
    /// Al terminar, desvanece el letterbox, devuelve el control a Karol y activa el objetivo de la libreta.
    /// </summary>
    public class IntroCutsceneManager : MonoBehaviour
    {
        [Header("Referencias de Jugador y Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private GameObject sanityHUDCanvas;
        [SerializeField] private DialogueManager dialogueManager;

        [Header("Objetivos")]
        [SerializeField] private Unbreathe.UI.ObjectiveIndicator objectiveIndicator;
        [SerializeField] private Transform initialObjectiveTarget;
        [SerializeField] private string initialObjectiveText = "Objetivo: Examina la libreta en la banca";

        [Header("Referencias de Interfaz Cinemática")]
        [Tooltip("Panel negro de pantalla completa para la frase de apertura y el fade hacia la calle.")]
        [SerializeField] private CanvasGroup fadePanelGroup;

        [Tooltip("Texto centrado de la frase de apertura sobre el fondo negro.")]
        [SerializeField] private TMP_Text openingQuoteText;

        [Tooltip("Grupo que contiene las barras de cine superior e inferior.")]
        [SerializeField] private CanvasGroup letterboxGroup;

        [Header("Configuración Cinemática")]
        [TextArea(2, 4)]
        [SerializeField] private string openingQuote = "«A veces, el silencio no llega cuando no hay nadie alrededor. Llega cuando dejamos de escuchar a los demás.»";

        [Tooltip("Segundos que permanece la frase de apertura en pantalla antes de avanzar automáticamente.")]
        [SerializeField] private float openingQuoteDuration = 4.0f;

        [Tooltip("Duración del Fade Out desde negro hacia la calle (segundos).")]
        [SerializeField] private float fadeDuration = 2.0f;

        [Tooltip("Duración del desvanecimiento final de las barras Letterbox.")]
        [SerializeField] private float exitFadeDuration = 0.8f;

        [Header("Diálogo Inicial (DialogueManager)")]
        [SerializeField] private DialogueLine[] introDialogueLines = new DialogueLine[]
        {
            new DialogueLine("Karol", "¿Otra vez este silencio...? Todo parece igual, pero no hay nadie.", KarolExpression.Neutral),
            new DialogueLine("Karol", "Espera... hay una libreta sobre aquella banca. Debería revisarla.", KarolExpression.Sorprendida)
        };

        private bool isCutsceneFinished = false;
        private bool waitingForDialogue = false;
        private Coroutine cutsceneRoutine;

        public bool IsCutsceneFinished => isCutsceneFinished;

        private void Awake()
        {
            ResolveReferences();

            if (fadePanelGroup != null)
            {
                fadePanelGroup.gameObject.SetActive(true);
                fadePanelGroup.alpha = 1f;
                fadePanelGroup.blocksRaycasts = true;
            }

            if (openingQuoteText != null)
            {
                openingQuoteText.text = openingQuote;
                openingQuoteText.gameObject.SetActive(true);
            }

            if (letterboxGroup != null)
            {
                letterboxGroup.gameObject.SetActive(true);
                letterboxGroup.alpha = 1f;
                letterboxGroup.blocksRaycasts = false;
            }

            if (sanityHUDCanvas != null)
            {
                sanityHUDCanvas.SetActive(false);
            }

            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(false);
            }

            if (playerController != null)
            {
                playerController.enabled = false;
            }
        }

        private void Start()
        {
            ResolveReferences();
            cutsceneRoutine = StartCoroutine(PlayCutscene());
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                var playerObj = GameObject.FindWithTag("Player");
                if (playerObj == null) playerObj = GameObject.Find("Player");
                if (playerObj != null) playerController = playerObj.GetComponent<PlayerController3D>();
            }

            if (sanityManager == null)
            {
                sanityManager = SanityManager.Instance;
                if (sanityManager == null)
                {
                    var sObj = GameObject.Find("SanitySystem");
                    if (sObj != null) sanityManager = sObj.GetComponent<SanityManager>();
                }
            }

            if (sanityHUDCanvas == null)
            {
                sanityHUDCanvas = GameObject.Find("SanityHUD");
            }

            if (dialogueManager == null)
            {
                dialogueManager = DialogueManager.Instance;
                if (dialogueManager == null)
                {
                    dialogueManager = FindFirstObjectByType<DialogueManager>();
                }
            }

            if (objectiveIndicator == null)
            {
                objectiveIndicator = FindFirstObjectByType<Unbreathe.UI.ObjectiveIndicator>();
            }

            if (initialObjectiveTarget == null)
            {
                var magicBook = GameObject.Find("Magic Book");
                if (magicBook != null) initialObjectiveTarget = magicBook.transform;
            }
        }

        private void Update()
        {
            if (isCutsceneFinished) return;

            if (CheckSkipInput())
            {
                SkipCutscene();
            }
        }

        private bool CheckAdvanceInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            return false;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetMouseButtonDown(0);
#endif
        }

        private bool CheckSkipInput()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private IEnumerator PlayCutscene()
        {
            // 1. Pantalla negra con frase de apertura centrada (avanza con Espacio o tras 4 segundos)
            yield return null; // Evita leer inputs residuales del frame 0

            float quoteElapsed = 0f;
            while (quoteElapsed < openingQuoteDuration && !isCutsceneFinished)
            {
                if (CheckAdvanceInput())
                {
                    break;
                }
                quoteElapsed += Time.deltaTime;
                yield return null;
            }

            if (isCutsceneFinished) yield break;

            // 2. Fade Out suave desde negro hacia la calle mostrando a Karol
            float elapsed = 0f;
            while (elapsed < fadeDuration && !isCutsceneFinished)
            {
                elapsed += Time.deltaTime;
                if (fadePanelGroup != null)
                {
                    fadePanelGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                }
                yield return null;
            }

            if (fadePanelGroup != null)
            {
                fadePanelGroup.alpha = 0f;
                fadePanelGroup.blocksRaycasts = false;
                fadePanelGroup.gameObject.SetActive(false);
            }

            if (isCutsceneFinished) yield break;

            // 3. Lanzar diálogo inicial usando el nuevo DialogueManager
            if (dialogueManager != null && introDialogueLines != null && introDialogueLines.Length > 0)
            {
                waitingForDialogue = true;
                dialogueManager.StartDialogue(introDialogueLines, OnIntroDialogueCompleted);
            }
            else
            {
                StartCoroutine(EndCutsceneRoutine());
            }
        }

        private void OnIntroDialogueCompleted()
        {
            waitingForDialogue = false;
            if (!isCutsceneFinished)
            {
                StartCoroutine(EndCutsceneRoutine());
            }
        }

        /// <summary>
        /// Salta inmediatamente la cinemática y devuelve el control al jugador.
        /// </summary>
        public void SkipCutscene()
        {
            if (isCutsceneFinished) return;
            isCutsceneFinished = true;

            if (cutsceneRoutine != null)
            {
                StopCoroutine(cutsceneRoutine);
                cutsceneRoutine = null;
            }

            if (waitingForDialogue && dialogueManager != null && dialogueManager.IsDialogueActive)
            {
                waitingForDialogue = false;
                dialogueManager.EndDialogue();
            }

            StartCoroutine(EndCutsceneRoutine());
        }

        private IEnumerator EndCutsceneRoutine()
        {
            isCutsceneFinished = true;

            if (fadePanelGroup != null)
            {
                fadePanelGroup.alpha = 0f;
                fadePanelGroup.blocksRaycasts = false;
                fadePanelGroup.gameObject.SetActive(false);
            }

            // Desvanecer barras Letterbox suavemente
            float elapsed = 0f;
            float startLetterboxAlpha = letterboxGroup != null ? letterboxGroup.alpha : 1f;

            while (elapsed < exitFadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / exitFadeDuration);
                if (letterboxGroup != null)
                {
                    letterboxGroup.alpha = Mathf.Lerp(startLetterboxAlpha, 0f, t);
                }
                yield return null;
            }

            if (letterboxGroup != null)
            {
                letterboxGroup.alpha = 0f;
                letterboxGroup.gameObject.SetActive(false);
            }

            // Reactivar HUD de cordura
            if (sanityHUDCanvas != null)
            {
                sanityHUDCanvas.SetActive(true);
            }

            // Reanudar pérdida de cordura
            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(true);
            }

            // Devolver control de movimiento y giro a Karol
            if (playerController != null)
            {
                playerController.enabled = true;
            }

            // Apuntar ObjectiveIndicator hacia la libreta en la banca
            if (objectiveIndicator != null && initialObjectiveTarget != null)
            {
                objectiveIndicator.SetObjective(initialObjectiveTarget, initialObjectiveText);
            }
        }
    }
}
