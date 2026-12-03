using System;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Unbreathe.Dialogue;
using Unbreathe.Physics;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Interaction
{
    /// <summary>
    /// Fotografía interactuable sobre bench (94) (Objeto_FotoAmigos).
    /// Se activa únicamente después de leer la libreta. Detecta al Player por distancia horizontal (<= 3.0m),
    /// muestra el aviso [E] Examinar fotografía en PromptCanvas y al pulsar E lanza el diálogo breve
    /// de Karol en DialogueManager, dejando un evento/hook listo para Memoria01.
    /// </summary>
    public class PhotoMemoryInteractable : MonoBehaviour
    {
        [Header("Detección por Distancia Horizontal")]
        [SerializeField] private float interactionDistance = 3.0f;

        [Header("Luz Guía Cálida")]
        [SerializeField] private Light guideLight;
        [SerializeField] private float baseIntensity = 1.8f;
        [SerializeField] private float pulseAmount = 0.45f;
        [SerializeField] private float pulseSpeed = 2.4f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Examinar fotografía";

        [Header("Diálogo al Examinar")]
        [SerializeField] private DialogueLine[] examineLines = new DialogueLine[]
        {
            new DialogueLine("Karol", "Esta foto... antes encontraba cualquier excusa para salir. Ahora encontraba cualquier excusa para quedarme.", KarolExpression.Triste)
        };

        [Header("Hook para Visor de Storyboard (Memoria01)")]
        [Tooltip("Se invoca justo al terminar el diálogo breve de Karol sobre la fotografía.")]
        [SerializeField] private UnityEvent onPhotoDialogueCompleted;

        [Header("Referencias")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private DialogueManager dialogueManager;

        [SerializeField] private bool isUnlocked = false;
        private Transform playerTransform;
        private bool isShowingPrompt = false;
        private bool isExamining = false;
        private bool hasBeenExamined = false;

        public bool IsUnlocked => isUnlocked;
        public bool HasBeenExamined => hasBeenExamined;

        public event Action OnPhotoDialogueFinished;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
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

            if (dialogueManager == null)
            {
                dialogueManager = DialogueManager.Instance;
                if (dialogueManager == null)
                {
                    dialogueManager = FindFirstObjectByType<DialogueManager>();
                }
            }

            if (guideLight == null)
            {
                guideLight = GetComponentInChildren<Light>(true);
            }
        }

        public void Unlock()
        {
            isUnlocked = true;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            if (guideLight != null)
            {
                guideLight.enabled = true;
            }
            ResolveReferences();
        }

        private void Update()
        {
            if (!isUnlocked) return;

            if (guideLight != null && guideLight.enabled)
            {
                guideLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            }

            if (playerTransform == null) return;

            bool canInteractNow = CanInteract();
            if (!canInteractNow)
            {
                if (isShowingPrompt)
                {
                    SetPromptVisible(false);
                }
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
                ExaminePhoto();
            }
        }

        public bool CanInteract()
        {
            if (!isUnlocked || isExamining || hasBeenExamined) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            return true;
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

        public void ExaminePhoto()
        {
            if (!CanInteract()) return;

            isExamining = true;
            hasBeenExamined = true;
            SetPromptVisible(false);

            if (dialogueManager == null)
            {
                dialogueManager = DialogueManager.Instance;
            }

            if (dialogueManager != null && examineLines != null && examineLines.Length > 0)
            {
                dialogueManager.StartDialogue(examineLines, HandlePhotoDialogueComplete);
            }
            else
            {
                HandlePhotoDialogueComplete();
            }
        }

        private void HandlePhotoDialogueComplete()
        {
            isExamining = false;
            OnPhotoDialogueFinished?.Invoke();
            onPhotoDialogueCompleted?.Invoke();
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
