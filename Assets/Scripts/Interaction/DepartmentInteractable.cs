using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Unbreathe.Dialogue;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Interaction
{
    /// <summary>
    /// Punto interactuable reutilizable por distancia horizontal (plano XZ) para el Escenario 2 (El Departamento).
    /// Usa el mismo sistema de entrada compatible con Unity 6 (tecla E) que la libreta de Primer plano.
    /// </summary>
    public class DepartmentInteractable : MonoBehaviour
    {
        [Header("Detección por Distancia Horizontal")]
        [SerializeField] private float interactionDistance = 3.0f;

        [Header("Luz Guía")]
        [SerializeField] private Light guideLight;
        [SerializeField] private float baseIntensity = 1.6f;
        [SerializeField] private float pulseAmount = 0.35f;
        [SerializeField] private float pulseSpeed = 2.2f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Examinar";

        [Header("Estado y Evento")]
        [SerializeField] private bool isUnlocked = false;
        [SerializeField] private bool oneShot = true;
        [SerializeField] private UnityEvent onInteracted;

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;
        [SerializeField] private SimpleDocumentModalUI blockingModalA;
        [SerializeField] private SimpleDocumentModalUI blockingModalB;

        private Transform playerTransform;
        private bool hasInteracted = false;
        private bool isShowingPrompt = false;

        public bool IsUnlocked => isUnlocked;
        public bool HasInteracted => hasInteracted;

        private void Awake()
        {
            ResolveReferences();
            if (guideLight != null) guideLight.enabled = isUnlocked;
        }

        private void Start()
        {
            ResolveReferences();
            if (guideLight != null) guideLight.enabled = isUnlocked;
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (playerController != null) playerTransform = playerController.transform;
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (guideLight == null) guideLight = GetComponentInChildren<Light>(true);
        }

        public void Unlock()
        {
            isUnlocked = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (guideLight != null) guideLight.enabled = true;
            ResolveReferences();
        }

        private void Update()
        {
            if (!isUnlocked) return;
            if (oneShot && hasInteracted) return;

            if (guideLight != null && guideLight.enabled)
            {
                guideLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            }

            if (playerTransform == null) return;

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
                TriggerInteraction();
            }
        }

        public bool CanInteract()
        {
            if (!isUnlocked) return false;
            if (oneShot && hasInteracted) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (storyboardPlayer != null && storyboardPlayer.IsPlaying) return false;
            if (blockingModalA != null && blockingModalA.IsOpen) return false;
            if (blockingModalB != null && blockingModalB.IsOpen) return false;
            if (Unbreathe.Inventory.InventoryManager.Instance != null && Unbreathe.Inventory.InventoryManager.Instance.IsOpen) return false;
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

        public void TriggerInteraction()
        {
            if (!CanInteract()) return;
            Unbreathe.Audio.SFXManager.PlayPickup();
            if (oneShot)
            {
                hasInteracted = true;
                if (guideLight != null) guideLight.enabled = false;
            }
            SetPromptVisible(false);
            onInteracted?.Invoke();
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
