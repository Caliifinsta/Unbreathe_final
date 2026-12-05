using UnityEngine;
using TMPro;
using Unbreathe.Cutscenes;
using Unbreathe.Dialogue;
using Unbreathe.Physics;
using Unbreathe.Sanity;
using Unbreathe.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Interaction
{
    /// <summary>
    /// Objeto interactivo de la libreta en la banca (Magic Book).
    /// Detecta al jugador por distancia horizontal (XZ <= 3.5m) usando PlayerController3D,
    /// sin depender de OnTriggerEnter ni del Tag "Player".
    /// Muestra directamente el aviso [E] Examinar libreta en un Canvas Overlay de alto Sort Order,
    /// abre el panel de la libreta al pulsar E y encadena las 2 líneas en DialogueManager al cerrar.
    /// </summary>
    public class NotebookInteractable : MonoBehaviour
    {
        [Header("Detección por Distancia Horizontal")]
        [Tooltip("Distancia horizontal máxima (en metros, plano XZ) para examinar la libreta.")]
        [SerializeField] private float interactionDistance = 3.5f;

        [Header("Luz Guía Diegética")]
        [SerializeField] private Light guideLight;
        [SerializeField] private float baseIntensity = 2.0f;
        [SerializeField] private float pulseAmount = 0.5f;
        [SerializeField] private float pulseSpeed = 2.5f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Examinar libreta";

        [Header("Referencias de Interfaz")]
        [SerializeField] private NotebookPanelUI notebookPanel;
        [SerializeField] private ObjectiveIndicator objectiveIndicator;

        [Header("Referencias de Jugador y Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private IntroCutsceneManager introCutsceneManager;

        [Header("Flujo Lineal (Post-Lectura)")]
        [SerializeField] private PhotoFragmentPickup[] photoFragments;
        [SerializeField] private string nextObjectiveText = "Objetivo: Busca los fragmentos de la foto (0/3)";
        [SerializeField] private DialogueLine[] postReadLines = new DialogueLine[]
        {
            new DialogueLine("Karol", "¿Yo escribí esto?", KarolExpression.Sorprendida),
            new DialogueLine("Karol", "¿En qué momento terminé así?", KarolExpression.Triste)
        };

        [Header("Ajustes")]
        [SerializeField] private float sanityRecovery = 15f;

        private Transform playerTransform;
        private bool isShowingPrompt = false;
        private bool isReading = false;
        private bool hasRecoveredSanity = false;
        private bool hasCompletedFirstRead = false;

        private void Awake()
        {
            ResolveReferences();
            SetPromptVisible(false);
        }

        private void Start()
        {
            ResolveReferences();
            SetPromptVisible(false);
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D>();
            }

            if (playerController != null)
            {
                playerTransform = playerController.transform;
            }

            if (sanityManager == null)
            {
                sanityManager = FindFirstObjectByType<SanityManager>();
            }

            if (objectiveIndicator == null)
            {
                objectiveIndicator = FindFirstObjectByType<ObjectiveIndicator>(FindObjectsInactive.Include);
            }

            if (notebookPanel == null)
            {
                notebookPanel = FindFirstObjectByType<NotebookPanelUI>(FindObjectsInactive.Include);
            }

            if (dialogueManager == null)
            {
                dialogueManager = DialogueManager.Instance;
                if (dialogueManager == null)
                {
                    dialogueManager = FindFirstObjectByType<DialogueManager>();
                }
            }

            if (introCutsceneManager == null)
            {
                introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            }

            if (guideLight == null)
            {
                guideLight = GetComponentInChildren<Light>(true);
            }
        }

        private void Update()
        {
            // 1. Pulso suave de la luz guía cálida
            if (guideLight != null)
            {
                guideLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            }

            if (playerTransform == null) return;

            // 2. Comprobar si alguna cinemática, diálogo o lectura bloquea la interacción
            bool canInteractNow = CanInteract();
            if (!canInteractNow)
            {
                if (isShowingPrompt)
                {
                    SetPromptVisible(false);
                }
                return;
            }

            // 3. Detección por distancia horizontal (plano XZ)
            Vector3 a = transform.position;
            Vector3 b = playerTransform.position;
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            bool inRange = (dx * dx + dz * dz) <= (interactionDistance * interactionDistance);

            if (inRange != isShowingPrompt)
            {
                SetPromptVisible(inRange);
            }

            // 4. Detectar tecla E (compatible con New Input System y Legacy)
            if (inRange && CheckInteractKeyPressed())
            {
                OpenNotebook();
            }
        }

        public bool CanInteract()
        {
            if (isReading) return false;
            if (introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (Unbreathe.Inventory.InventoryManager.Instance != null && Unbreathe.Inventory.InventoryManager.Instance.IsOpen) return false;
            return true;
        }

        private bool CheckInteractKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.E);
#endif
        }

        private void SetPromptVisible(bool visible)
        {
            isShowingPrompt = visible;
            if (promptRoot != null)
            {
                if (visible && promptLabel != null)
                {
                    promptLabel.text = promptMessage;
                }
                promptRoot.SetActive(visible);
            }
        }

        public void OpenNotebook()
        {
            if (!CanInteract()) return;

            Unbreathe.Audio.SFXManager.PlayPickup();
            isReading = true;
            SetPromptVisible(false);

            if (playerController != null)
            {
                playerController.enabled = false;
            }

            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(false);
            }

            if (notebookPanel != null)
            {
                notebookPanel.Open(OnNotebookClosed);
            }
            else
            {
                Debug.LogWarning("[NotebookInteractable] NotebookPanelUI no asignado.");
                OnNotebookClosed();
            }
        }

        private void OnNotebookClosed()
        {
            isReading = false;

            if (sanityManager != null && !hasRecoveredSanity)
            {
                hasRecoveredSanity = true;
                sanityManager.RecoverSanity(sanityRecovery);
            }

            // Primera lectura: registrar libreta en inventario, desbloquear fragmentos y lanzar diálogo
            if (!hasCompletedFirstRead)
            {
                hasCompletedFirstRead = true;

                if (Unbreathe.Inventory.InventoryManager.Instance != null)
                {
                    Unbreathe.Inventory.InventoryManager.Instance.AddItem(
                        "libreta_karol",
                        "LIBRETA DE KAROL",
                        "LIBRETA DE KAROL — Páginas escritas antes de que el silencio cubriera la calle. Guarda las pistas de lo que ocurrió.",
                        null
                    );
                }

                if (photoFragments != null)
                {
                    for (int i = 0; i < photoFragments.Length; i++)
                    {
                        if (photoFragments[i] != null)
                        {
                            photoFragments[i].Unlock();
                        }
                    }
                }

                if (dialogueManager == null)
                {
                    dialogueManager = DialogueManager.Instance;
                }

                if (dialogueManager != null && postReadLines != null && postReadLines.Length > 0)
                {
                    dialogueManager.StartDialogue(postReadLines, OnPostReadDialogueFinished);
                    return;
                }

                OnPostReadDialogueFinished();
            }

            if (playerController != null)
            {
                playerController.enabled = true;
            }

            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(true);
            }
        }

        private void OnPostReadDialogueFinished()
        {
            if (objectiveIndicator != null)
            {
                PhotoFragmentPickup firstPending = PhotoFragmentPickup.GetNextPendingFragment();
                Transform target = firstPending != null
                    ? firstPending.transform
                    : (photoFragments != null && photoFragments.Length > 0 && photoFragments[0] != null ? photoFragments[0].transform : null);
                objectiveIndicator.SetObjective(target, nextObjectiveText);
            }
        }
    }
}
