using UnityEngine;
using TMPro;
using Unbreathe.Cutscenes;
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
    /// Objeto interactuable del Teléfono apagado (phone1k) en "Primer plano".
    /// Detecta al Player por distancia horizontal (XZ <= 3.5m), muestra [E] Examinar teléfono,
    /// agrega el teléfono al InventoryManager, recupera +15 de cordura, lanza el diálogo de Karol
    /// y muestra la notificación "Teléfono guardado en el inventario [T]".
    /// </summary>
    public class PhonePickup : MonoBehaviour
    {
        [Header("Detección por Distancia Horizontal")]
        [SerializeField] private float interactionDistance = 3.5f;

        [Header("Luz Fría Azul")]
        [SerializeField] private Light guideLight;
        [SerializeField] private float baseIntensity = 1.4f;
        [SerializeField] private float pulseAmount = 0.35f;
        [SerializeField] private float pulseSpeed = 2.2f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Examinar teléfono";

        [Header("Datos para Inventario")]
        [SerializeField] private string itemId = "telefono_apagado";
        [SerializeField] private string itemName = "TELÉFONO APAGADO";
        [TextArea(2, 4)]
        [SerializeField] private string itemDescription = "TELÉFONO APAGADO — Sin batería. Es el eco de los mensajes y llamadas que Karol dejó de atender.";
        [SerializeField] private Sprite itemIcon;
        [SerializeField] private float sanityReward = 15f;

        [Header("Diálogo al Recoger")]
        [SerializeField] private DialogueLine[] pickupLines = new DialogueLine[]
        {
            new DialogueLine("Karol", "Es mi teléfono... está completamente sin batería.", KarolExpression.Sorprendida),
            new DialogueLine("Karol", "Cuántas llamadas y mensajes dejé sin responder... Solo lo apagué y guardé silencio.", KarolExpression.Triste)
        };

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private InventoryManager inventoryManager;
        [SerializeField] private IntroCutsceneManager introCutsceneManager;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;

        private Transform playerTransform;
        private bool isCollected = false;
        private bool isShowingPrompt = false;

        public bool IsCollected => isCollected;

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
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (playerController != null) playerTransform = playerController.transform;
            if (sanityManager == null) sanityManager = FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (inventoryManager == null) inventoryManager = InventoryManager.Instance ?? FindFirstObjectByType<InventoryManager>();
            if (introCutsceneManager == null) introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (guideLight == null) guideLight = GetComponentInChildren<Light>(true);
        }

        private void Update()
        {
            if (isCollected) return;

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
                CollectPhone();
            }
        }

        public bool CanInteract()
        {
            if (isCollected) return false;
            if (introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (inventoryManager != null && inventoryManager.IsOpen) return false;
            if (storyboardPlayer != null && storyboardPlayer.IsPlaying) return false;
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

        public void CollectPhone()
        {
            if (!CanInteract()) return;

            Unbreathe.Audio.SFXManager.PlayPickup();
            isCollected = true;
            SetPromptVisible(false);

            // 1. Agregar al InventoryManager
            if (inventoryManager == null) inventoryManager = InventoryManager.Instance;
            if (inventoryManager != null)
            {
                inventoryManager.AddItem(itemId, itemName, itemDescription, itemIcon);
            }

            // 2. Recuperar +15 de cordura
            if (sanityManager != null)
            {
                sanityManager.RecoverSanity(sanityReward);
            }

            // 3. Desactivar el modelo del escenario (recogido)
            gameObject.SetActive(false);

            // 4. Lanzar diálogo de Karol y luego mostrar el toast "Teléfono guardado en el inventario [T]"
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance;
            if (dialogueManager != null && pickupLines != null && pickupLines.Length > 0)
            {
                dialogueManager.StartDialogue(pickupLines, () =>
                {
                    if (inventoryManager != null)
                    {
                        inventoryManager.ShowToast("Teléfono guardado en el inventario [T]");
                    }
                });
            }
            else if (inventoryManager != null)
            {
                inventoryManager.ShowToast("Teléfono guardado en el inventario [T]");
            }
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
