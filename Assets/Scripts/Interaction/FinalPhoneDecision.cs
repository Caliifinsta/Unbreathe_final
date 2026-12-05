using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Unbreathe.Dialogue;
using Unbreathe.Inventory;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.Sanity;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Interaction
{
    /// <summary>
    /// Paso 3 del Escenario 3: El Teléfono Final en el centro del escenario y la decisión ENVIAR MENSAJE.
    /// Detecta al jugador por distancia horizontal (<= 3.2m), abre FinalDecisionPanel liberando el cursor,
    /// dispara el diálogo final al enviar el mensaje y ejecuta el cierre de UNBREATHE con retorno a MainMenu.
    /// </summary>
    public class FinalPhoneDecision : MonoBehaviour
    {
        [Header("Detección por Distancia Horizontal")]
        [SerializeField] private float interactionDistance = 3.2f;

        [Header("Luz Dorada Suave")]
        [SerializeField] private Light goldenLight;
        [SerializeField] private float baseIntensity = 2.0f;
        [SerializeField] private float pulseAmount = 0.45f;
        [SerializeField] private float pulseSpeed = 2.0f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Revisar teléfono";

        [Header("Interfaz de Decisión (FinalDecisionPanel)")]
        [SerializeField] private GameObject decisionPanelRoot;
        [SerializeField] private Button sendMessageButton;

        [Header("Pantalla de Cierre de UNBREATHE (EndingCanvas)")]
        [SerializeField] private GameObject endingCanvasRoot;
        [SerializeField] private CanvasGroup endingFadeGroup;
        [SerializeField] private CanvasGroup endingContentGroup;
        [SerializeField] private Button returnToMenuButton;
        [SerializeField] private float fadeToBlackDuration = 2.2f;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;

        [SerializeField] private bool isUnlocked = false;
        private Transform playerTransform;
        private bool isShowingPrompt = false;
        private bool isDecisionOpen = false;
        private bool hasCompletedDecision = false;

        public bool IsUnlocked => isUnlocked;
        public bool IsDecisionOpen => isDecisionOpen;
        public bool HasCompletedDecision => hasCompletedDecision;

        private void Awake()
        {
            ResolveReferences();

            if (decisionPanelRoot != null) decisionPanelRoot.SetActive(false);
            if (endingCanvasRoot != null) endingCanvasRoot.SetActive(false);

            if (sendMessageButton != null)
            {
                sendMessageButton.onClick.RemoveAllListeners();
                sendMessageButton.onClick.AddListener(OnSendMessageClicked);
            }

            if (returnToMenuButton != null)
            {
                returnToMenuButton.onClick.RemoveAllListeners();
                returnToMenuButton.onClick.AddListener(ReturnToMainMenu);
            }
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (playerController != null) playerTransform = playerController.transform;
            if (sanityManager == null) sanityManager = SanityManager.Instance ?? FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (goldenLight == null) goldenLight = GetComponentInChildren<Light>(true);
        }

        public void Unlock()
        {
            isUnlocked = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (goldenLight != null) goldenLight.enabled = true;
            ResolveReferences();
        }

        private void Update()
        {
            if (!isUnlocked || hasCompletedDecision) return;

            if (goldenLight != null && goldenLight.enabled)
            {
                goldenLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            }

            if (isDecisionOpen || playerTransform == null) return;

            if (!CanInteract())
            {
                if (isShowingPrompt) SetPromptVisible(false);
                return;
            }

            Vector3 a = transform.position;
            Vector3 b = playerTransform.position;
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            bool inRange = (dx * dx + dz * dz) <= (interactionDistance * interactionDistance);

            if (inRange != isShowingPrompt)
            {
                SetPromptVisible(inRange);
            }

            if (inRange && CheckInteractKeyPressed())
            {
                OpenDecisionPanel();
            }
        }

        public bool CanInteract()
        {
            if (!isUnlocked || isDecisionOpen || hasCompletedDecision) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (storyboardPlayer != null && storyboardPlayer.IsPlaying) return false;
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen) return false;
            return true;
        }

        private void SetPromptVisible(bool visible)
        {
            isShowingPrompt = visible;
            if (promptRoot != null)
            {
                if (visible && promptLabel != null) promptLabel.text = promptMessage;
                promptRoot.SetActive(visible);
            }
        }

        public void OpenDecisionPanel()
        {
            if (!CanInteract()) return;

            Unbreathe.Audio.SFXManager.PlayPickup();
            isDecisionOpen = true;
            SetPromptVisible(false);

            if (playerController != null) playerController.enabled = false;
            if (sanityManager != null) sanityManager.SetAutoDecay(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (decisionPanelRoot != null) decisionPanelRoot.SetActive(true);
        }

        /// <summary>
        /// Ejecutado al hacer clic en el botón principal "ENVIAR MENSAJE".
        /// </summary>
        public void OnSendMessageClicked()
        {
            if (hasCompletedDecision) return;
            hasCompletedDecision = true;
            isDecisionOpen = false;

            if (decisionPanelRoot != null) decisionPanelRoot.SetActive(false);

            DialogueLine[] endingLines = new DialogueLine[]
            {
                new DialogueLine("Karol", "No sé qué pasará después...", KarolExpression.Neutral),
                new DialogueLine("Karol", "Pero esta vez no quiero quedarme en silencio.", KarolExpression.Feliz)
            };

            if (dialogueManager == null) dialogueManager = DialogueManager.Instance;
            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(endingLines, OnFinalDialogueEnded);
            }
            else
            {
                OnFinalDialogueEnded();
            }
        }

        private void OnFinalDialogueEnded()
        {
            if (playerController != null) playerController.enabled = false;
            StartCoroutine(EndingSequenceRoutine());
        }

        private IEnumerator EndingSequenceRoutine()
        {
            if (endingCanvasRoot != null) endingCanvasRoot.SetActive(true);
            if (endingFadeGroup != null)
            {
                endingFadeGroup.alpha = 0f;
                endingFadeGroup.blocksRaycasts = true;
            }
            if (endingContentGroup != null)
            {
                endingContentGroup.alpha = 0f;
                endingContentGroup.interactable = false;
            }

            // 1. Fade lento a negro
            float elapsed = 0f;
            while (elapsed < fadeToBlackDuration)
            {
                elapsed += Time.deltaTime;
                if (endingFadeGroup != null)
                {
                    endingFadeGroup.alpha = Mathf.Clamp01(elapsed / fadeToBlackDuration);
                }
                yield return null;
            }
            if (endingFadeGroup != null) endingFadeGroup.alpha = 1f;

            // 2. Mostrar mensaje de cierre y botón para volver a MainMenu
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            float textElapsed = 0f;
            float textFade = 1.2f;
            while (textElapsed < textFade)
            {
                textElapsed += Time.deltaTime;
                if (endingContentGroup != null)
                {
                    endingContentGroup.alpha = Mathf.Clamp01(textElapsed / textFade);
                }
                yield return null;
            }

            if (endingContentGroup != null)
            {
                endingContentGroup.alpha = 1f;
                endingContentGroup.interactable = true;
            }
        }

        public void ReturnToMainMenu()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private bool CheckInteractKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}
