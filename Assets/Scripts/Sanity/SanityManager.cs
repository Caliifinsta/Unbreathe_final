using System;
using UnityEngine;
using Unbreathe.Cutscenes;
using Unbreathe.Dialogue;
using Unbreathe.Inventory;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.UI;

namespace Unbreathe.Sanity
{
    /// <summary>
    /// Gestiona la cordura del protagonista en UNBREATHE (estandarizado para los 3 escenarios).
    /// Auto-resuelve PlayerController3D al iniciar y pausa automáticamente el descenso durante:
    /// - Diálogos (DialogueManager)
    /// - Lectura de libreta o cartas/mensajes (NotebookPanelUI, SimpleDocumentModalUI)
    /// - Storyboards (MemoryStoryboardPlayer)
    /// - Inventario / Álbum abierto con tecla T (InventoryManager)
    /// - Cinemática inicial (IntroCutsceneManager)
    /// </summary>
    public class SanityManager : MonoBehaviour
    {
        public static SanityManager Instance { get; private set; }

        [Header("Referencia de Jugador (auto-resuelta si está vacía)")]
        [SerializeField] private PlayerController3D playerController;

        [Header("Configuración de Cordura")]
        [Tooltip("Cordura máxima del personaje.")]
        [SerializeField] private float maxSanity = 100f;

        [Tooltip("Cordura actual del personaje (0 - 100).")]
        [SerializeField] private float currentSanity = 100f;

        [Tooltip("Velocidad de pérdida de cordura por segundo.")]
        [SerializeField] private float decayRate = 0.4f;

        [Tooltip("¿Permitir que la cordura disminuya automáticamente con el tiempo?")]
        [SerializeField] private bool autoDecay = true;

        [Tooltip("Pausar automáticamente durante diálogos, lectura, storyboards e inventario.")]
        [SerializeField] private bool pauseDuringDialogue = true;

        // Referencias cacheadas en Awake/Start (regla AGENTS.md: cero Find/GetComponent en Update)
        private NotebookPanelUI notebookPanel;
        private SimpleDocumentModalUI[] documentModals = Array.Empty<SimpleDocumentModalUI>();
        private IntroCutsceneManager introCutsceneManager;

        public delegate void SanityChangedHandler(float current, float max);
        public event SanityChangedHandler OnSanityChanged;

        public float CurrentSanity => currentSanity;
        public float MaxSanity => maxSanity;
        public float NormalizedSanity => maxSanity > 0f ? Mathf.Clamp01(currentSanity / maxSanity) : 0f;
        public float DecayRate => decayRate;
        public PlayerController3D Player => playerController;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D>();
            }
            if (notebookPanel == null)
            {
                notebookPanel = FindFirstObjectByType<NotebookPanelUI>(FindObjectsInactive.Include);
            }
            if (introCutsceneManager == null)
            {
                introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            }
            documentModals = FindObjectsByType<SimpleDocumentModalUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void Update()
        {
            HandleSanityDecay();
        }

        private bool IsDecayPausedByUI()
        {
            if (!pauseDuringDialogue) return false;

            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return true;
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen) return true;
            if (MemoryStoryboardPlayer.Instance != null && MemoryStoryboardPlayer.Instance.IsPlaying) return true;
            if (notebookPanel != null && notebookPanel.IsOpen) return true;
            if (introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished) return true;

            if (documentModals != null)
            {
                for (int i = 0; i < documentModals.Length; i++)
                {
                    if (documentModals[i] != null && documentModals[i].IsOpen) return true;
                }
            }

            return false;
        }

        private void HandleSanityDecay()
        {
            if (!autoDecay || decayRate <= 0f) return;
            if (IsDecayPausedByUI()) return;

            if (currentSanity > 0f)
            {
                currentSanity -= decayRate * Time.deltaTime;
                if (currentSanity < 0f) currentSanity = 0f;

                OnSanityChanged?.Invoke(currentSanity, maxSanity);
            }
        }

        public void RecoverSanity(float amount)
        {
            if (amount <= 0f) return;

            currentSanity = Mathf.Clamp(currentSanity + amount, 0f, maxSanity);
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }

        public void ReduceSanity(float amount)
        {
            if (amount <= 0f) return;

            currentSanity = Mathf.Clamp(currentSanity - amount, 0f, maxSanity);
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }

        public void SetSanity(float value)
        {
            currentSanity = Mathf.Clamp(value, 0f, maxSanity);
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }

        public void SetAutoDecay(bool enabled)
        {
            autoDecay = enabled;
        }

        /// <summary>
        /// Restaura la cordura al 100% y detiene definitivamente la pérdida de cordura (desenlace final).
        /// </summary>
        public void DisableDecayAndRestoreFull()
        {
            decayRate = 0f;
            autoDecay = false;
            currentSanity = maxSanity;
            OnSanityChanged?.Invoke(currentSanity, maxSanity);
        }
    }
}
