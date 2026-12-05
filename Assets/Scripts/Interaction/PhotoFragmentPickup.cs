using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Unbreathe.Dialogue;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.Sanity;
using Unbreathe.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Interaction
{
    /// <summary>
    /// Fragmento interactuable de la fotografía FotoAmigos colocado sobre una banca.
    /// Detecta al jugador por distancia horizontal (XZ <= 3.5m) usando PlayerController3D
    /// y la tecla E (New Input System / Legacy). Al recoger los 3 fragmentos:
    /// - Suma +1 al contador del HUD (Fragmentos: X / 3)
    /// - Recupera +15 de cordura
    /// - Muestra una línea breve en DialogueManager para los fragmentos 1 y 2 y apunta al siguiente
    /// - Al recoger el 3/3 dispara MemoryStoryboardPlayer.PlayMemoria01().
    /// </summary>
    public class PhotoFragmentPickup : MonoBehaviour
    {
        // Registro estático de los fragmentos activos en la escena actual
        private static readonly List<PhotoFragmentPickup> allFragments = new List<PhotoFragmentPickup>();
        private static int collectedCount = 0;

        [Header("Identificación del Fragmento")]
        [SerializeField] private int fragmentIndex = 1; // 1, 2 o 3

        [Header("Detección por Distancia Horizontal")]
        [SerializeField] private float interactionDistance = 3.5f;

        [Header("Luz Guía Cálida")]
        [SerializeField] private Light guideLight;
        [SerializeField] private float baseIntensity = 1.9f;
        [SerializeField] private float pulseAmount = 0.45f;
        [SerializeField] private float pulseSpeed = 2.4f;

        [Header("Aviso de Interacción (PromptCanvas)")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private string promptMessage = "[E] Recoger fragmento de foto";

        [Header("HUD de Contador de Fragmentos")]
        [SerializeField] private GameObject fragmentCounterRoot;
        [SerializeField] private TMP_Text fragmentCounterText;

        [Header("Recompensa y Diálogo")]
        [SerializeField] private float sanityReward = 15f;

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private ObjectiveIndicator objectiveIndicator;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;

        [SerializeField] private bool isUnlocked = false;
        private Transform playerTransform;
        private bool isCollected = false;
        private bool isShowingPrompt = false;

        public int FragmentIndex => fragmentIndex;
        public bool IsCollected => isCollected;
        public bool IsUnlocked => isUnlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            allFragments.Clear();
            collectedCount = 0;
        }

        private void Awake()
        {
            if (!allFragments.Contains(this))
            {
                allFragments.Add(this);
            }
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void OnDestroy()
        {
            allFragments.Remove(this);
            if (allFragments.Count == 0)
            {
                collectedCount = 0;
            }
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (playerController != null) playerTransform = playerController.transform;
            if (sanityManager == null) sanityManager = FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (objectiveIndicator == null) objectiveIndicator = FindFirstObjectByType<ObjectiveIndicator>(FindObjectsInactive.Include);
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (guideLight == null) guideLight = GetComponentInChildren<Light>(true);
        }

        /// <summary>
        /// Activa este fragmento tras leer la libreta y actualiza el contador del HUD.
        /// </summary>
        public void Unlock()
        {
            isUnlocked = true;
            if (!allFragments.Contains(this))
            {
                allFragments.Add(this);
            }
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            if (guideLight != null)
            {
                guideLight.enabled = true;
            }
            ResolveReferences();
            UpdateFragmentCounterUI();
        }

        private void Update()
        {
            if (!isUnlocked || isCollected) return;

            if (guideLight != null && guideLight.enabled)
            {
                guideLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            }

            if (playerTransform == null) return;

            bool canInteract = CanInteract();
            if (!canInteract)
            {
                if (isShowingPrompt) SetPromptVisible(false);
                return;
            }

            // Distancia horizontal XZ <= 3.5m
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
                CollectFragment();
            }
        }

        public bool CanInteract()
        {
            if (!isUnlocked || isCollected) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (storyboardPlayer != null && storyboardPlayer.IsPlaying) return false;
            if (Unbreathe.Inventory.InventoryManager.Instance != null && Unbreathe.Inventory.InventoryManager.Instance.IsOpen) return false;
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

        public void CollectFragment()
        {
            if (!CanInteract()) return;

            Unbreathe.Audio.SFXManager.PlayPickup();
            isCollected = true;
            collectedCount++;
            SetPromptVisible(false);

            // Recuperar +15 de cordura
            if (sanityManager != null)
            {
                sanityManager.RecoverSanity(sanityReward);
            }

            // Registrar fragmento en el Inventario/Álbum (página derecha)
            if (Unbreathe.Inventory.InventoryManager.Instance != null)
            {
                var sr = GetComponentInChildren<SpriteRenderer>(true);
                Sprite fragSprite = sr != null ? sr.sprite : null;
                Unbreathe.Inventory.InventoryManager.Instance.UnlockMemory(
                    $"fragmento_foto_{fragmentIndex}",
                    $"Fragmento {fragmentIndex}/3",
                    fragSprite,
                    false
                );
            }

            // Actualizar contador en el HUD
            UpdateFragmentCounterUI();

            // Desaparecer de la banca
            gameObject.SetActive(false);

            int total = Mathf.Max(3, allFragments.Count);

            if (collectedCount < total)
            {
                // Buscar el siguiente fragmento pendiente en orden
                PhotoFragmentPickup nextFrag = GetNextPendingFragment();
                string nextObjText = $"Objetivo: Busca los fragmentos de la foto ({collectedCount}/{total})";

                if (objectiveIndicator != null)
                {
                    objectiveIndicator.SetObjective(nextFrag != null ? nextFrag.transform : null, nextObjText);
                }

                // Línea breve en DialogueManager
                DialogueLine[] reaction = collectedCount == 1
                    ? new DialogueLine[] { new DialogueLine("Karol", "Es un pedazo de una foto... faltan más partes.", KarolExpression.Sorprendida) }
                    : new DialogueLine[] { new DialogueLine("Karol", "Otro pedazo de la foto... ya casi la completo, solo falta una parte.", KarolExpression.Neutral) };

                if (dialogueManager != null)
                {
                    dialogueManager.StartDialogue(reaction);
                }
            }
            else
            {
                // 3/3 recolectados: ocultar contador y lanzar el Storyboard de Memoria01
                if (fragmentCounterRoot != null)
                {
                    fragmentCounterRoot.SetActive(false);
                }

                if (storyboardPlayer == null)
                {
                    storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
                }

                if (storyboardPlayer != null)
                {
                    storyboardPlayer.PlayMemoria01();
                }
            }
        }

        private void UpdateFragmentCounterUI()
        {
            int total = Mathf.Max(3, allFragments.Count);
            if (fragmentCounterRoot != null && !fragmentCounterRoot.activeSelf && collectedCount < total)
            {
                fragmentCounterRoot.SetActive(true);
            }
            if (fragmentCounterText != null)
            {
                fragmentCounterText.text = $"Fragmentos: {collectedCount} / {total}";
            }
        }

        public static PhotoFragmentPickup GetNextPendingFragment()
        {
            PhotoFragmentPickup best = null;
            for (int i = 0; i < allFragments.Count; i++)
            {
                var f = allFragments[i];
                if (f != null && !f.isCollected)
                {
                    if (best == null || f.fragmentIndex < best.fragmentIndex)
                    {
                        best = f;
                    }
                }
            }
            return best;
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
