using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Unbreathe.Cutscenes;
using Unbreathe.Dialogue;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.Sanity;
using Unbreathe.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Inventory
{
    [Serializable]
    public class InventoryItemEntry
    {
        public string itemId;
        public string itemName;
        [TextArea(2, 4)]
        public string description;
        public Sprite icon;
    }

    [Serializable]
    public class AlbumMemoryEntry
    {
        public string memoryId;
        public string title;
        public Sprite sprite;
        public bool isUnlocked;
        public bool triggersStoryboard;
    }

    [Serializable]
    public class InventorySlotUI
    {
        public Button button;
        public Image iconImage;
        public TMP_Text labelText;
        public Image selectionFrame;
    }

    [Serializable]
    public class AlbumPolaroidSlotUI
    {
        public GameObject slotRoot;
        public Button button;
        public Image photoImage;
        public GameObject lockedOverlay;
        public TMP_Text titleText;
    }

    /// <summary>
    /// Controlador persistente (Singleton + DontDestroyOnLoad) de Inventario + Álbum de Recuerdos.
    /// Se abre/cierra con la tecla T (y cierra con Esc), pausando PlayerController3D y SanityManager,
    /// y desbloqueando/mostrando el cursor del ratón.
    /// Suscrito a SceneManager.sceneLoaded para re-vincular automáticamente las referencias de cada escena.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [Header("Canvas Principal (Hijo persistente de InventorySystem)")]
        [SerializeField] private GameObject inventoryRoot;

        [Header("Página Izquierda — Inventario (3x3)")]
        [SerializeField] private InventorySlotUI[] itemSlots = new InventorySlotUI[9];
        [SerializeField] private TMP_Text selectedItemNameText;
        [SerializeField] private TMP_Text selectedItemDescText;
        [SerializeField] private TMP_Text leftFooterHintText;

        [Header("Página Derecha — Álbum de Recuerdos")]
        [SerializeField] private TMP_Text albumHeaderText;
        [SerializeField] private AlbumPolaroidSlotUI[] polaroidSlots = new AlbumPolaroidSlotUI[4];
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private TMP_Text pageCounterText;

        [Header("Notificación Breve (Toast)")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private TMP_Text toastText;

        [Header("Audio de Inventario (SFX)")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioSource pageTurnSource;
        [SerializeField] private AudioClip openInventoryClip;
        [SerializeField] private AudioClip pageTurnClip;
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.7f;
        [Tooltip("Duración exacta en segundos del sonido de pasar página desde 0s.")]
        public float pageTurnDuration = 1.0f;

        [Header("Datos del Álbum Iniciales (Pág. 1: Escenario 1 | Pág. 2: Escenario 2)")]
        [SerializeField] private List<AlbumMemoryEntry> memories = new List<AlbumMemoryEntry>
        {
            new AlbumMemoryEntry { memoryId = "fragmento_foto_1", title = "Fragmento 1/3", isUnlocked = false, triggersStoryboard = false },
            new AlbumMemoryEntry { memoryId = "fragmento_foto_2", title = "Fragmento 2/3", isUnlocked = false, triggersStoryboard = false },
            new AlbumMemoryEntry { memoryId = "fragmento_foto_3", title = "Fragmento 3/3", isUnlocked = false, triggersStoryboard = false },
            new AlbumMemoryEntry { memoryId = "memoria_01", title = "Memoria 01: Amigos", isUnlocked = false, triggersStoryboard = true },
            new AlbumMemoryEntry { memoryId = "foto_familiar", title = "Foto familiar", isUnlocked = false, triggersStoryboard = false },
            new AlbumMemoryEntry { memoryId = "memoria_02", title = "Memoria 02: Aislamiento", isUnlocked = false, triggersStoryboard = true },
            new AlbumMemoryEntry { memoryId = "memoria_03", title = "Memoria 03: Pedir ayuda", isUnlocked = false, triggersStoryboard = true }
        };

        // Referencias de la escena activa (se resuelven automáticamente en Awake y SceneManager.sceneLoaded)
        private PlayerController3D playerController;
        private SanityManager sanityManager;
        private DialogueManager dialogueManager;
        private IntroCutsceneManager introCutsceneManager;
        private NotebookPanelUI notebookPanel;
        private MemoryStoryboardPlayer storyboardPlayer;
        private SimpleDocumentModalUI[] documentModals = Array.Empty<SimpleDocumentModalUI>();

        private readonly List<InventoryItemEntry> items = new List<InventoryItemEntry>();
        private int selectedItemIndex = -1;
        private int currentAlbumPage = 0;
        private bool isOpen = false;
        private Coroutine toastRoutine;
        private Coroutine pageTurnRoutine;

        public bool IsOpen => isOpen;
        public int ItemCount => items.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);

            if (inventoryRoot != null)
            {
                inventoryRoot.SetActive(false);
            }

            if (toastRoot != null)
            {
                toastRoot.SetActive(false);
            }

            if (sfxAudioSource == null)
            {
                sfxAudioSource = GetComponent<AudioSource>();
            }
            if (sfxAudioSource != null)
            {
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.spatialBlend = 0f;
            }

            if (pageTurnSource != null)
            {
                pageTurnSource.loop = false;
                pageTurnSource.playOnAwake = false;
                pageTurnSource.spatialBlend = 0f;
            }

            BindSlotButtons();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;

            ResolveSceneReferences();
        }

        private void Start()
        {
            ResolveSceneReferences();
            RefreshUI();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                Instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Cerrar inventario al cambiar de escena para no quedar abierto durante transiciones
            if (isOpen)
            {
                isOpen = false;
                if (inventoryRoot != null) inventoryRoot.SetActive(false);
            }

            if (toastRoutine != null)
            {
                StopCoroutine(toastRoutine);
                toastRoutine = null;
            }
            if (toastRoot != null) toastRoot.SetActive(false);

            // Re-vincular automáticamente las referencias de la nueva escena
            playerController = null;
            sanityManager = null;
            dialogueManager = null;
            introCutsceneManager = null;
            notebookPanel = null;
            storyboardPlayer = null;
            documentModals = Array.Empty<SimpleDocumentModalUI>();

            ResolveSceneReferences();
            RefreshUI();
        }

        /// <summary>
        /// Busca y almacena en caché las referencias de la escena activa (cero Find en Update).
        /// </summary>
        public void ResolveSceneReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (sanityManager == null) sanityManager = FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (introCutsceneManager == null) introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            if (notebookPanel == null) notebookPanel = FindFirstObjectByType<NotebookPanelUI>(FindObjectsInactive.Include);
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            documentModals = FindObjectsByType<SimpleDocumentModalUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void BindSlotButtons()
        {
            for (int i = 0; i < itemSlots.Length; i++)
            {
                int idx = i;
                if (itemSlots[idx] != null && itemSlots[idx].button != null)
                {
                    itemSlots[idx].button.onClick.RemoveAllListeners();
                    itemSlots[idx].button.onClick.AddListener(() => SelectItem(idx));
                }
            }

            for (int i = 0; i < polaroidSlots.Length; i++)
            {
                int idx = i;
                if (polaroidSlots[idx] != null && polaroidSlots[idx].button != null)
                {
                    polaroidSlots[idx].button.onClick.RemoveAllListeners();
                    polaroidSlots[idx].button.onClick.AddListener(() => OnPolaroidClicked(idx));
                }
            }

            if (prevPageButton != null)
            {
                prevPageButton.onClick.RemoveAllListeners();
                prevPageButton.onClick.AddListener(PreviousAlbumPage);
            }

            if (nextPageButton != null)
            {
                nextPageButton.onClick.RemoveAllListeners();
                nextPageButton.onClick.AddListener(NextAlbumPage);
            }
        }

        private void Update()
        {
            if (CheckToggleKeyPressed())
            {
                if (isOpen)
                {
                    CloseInventory();
                }
                else if (CanOpenInventory())
                {
                    OpenInventory();
                }
            }
            else if (isOpen && CheckEscapeKeyPressed())
            {
                CloseInventory();
            }
            else if (isOpen && CheckExamineKeyPressed())
            {
                ExamineSelectedItem();
            }
        }

        private bool CanOpenInventory()
        {
            if (introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished) return false;
            if (dialogueManager != null && dialogueManager.IsDialogueActive) return false;
            if (notebookPanel != null && notebookPanel.IsOpen) return false;
            if (storyboardPlayer != null && storyboardPlayer.IsPlaying) return false;

            if (documentModals != null)
            {
                for (int i = 0; i < documentModals.Length; i++)
                {
                    if (documentModals[i] != null && documentModals[i].IsOpen) return false;
                }
            }

            return true;
        }

        public void OpenInventory()
        {
            if (isOpen) return;
            isOpen = true;
            ResolveSceneReferences();

            if (playerController != null) playerController.enabled = false;
            if (sanityManager != null) sanityManager.SetAutoDecay(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (inventoryRoot != null) inventoryRoot.SetActive(true);
            PlayInventorySfx(openInventoryClip);
            RefreshUI();
        }

        public void CloseInventory()
        {
            if (!isOpen) return;
            isOpen = false;

            if (inventoryRoot != null) inventoryRoot.SetActive(false);
            PlayInventorySfx(openInventoryClip);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            bool blocked = (storyboardPlayer != null && storyboardPlayer.IsPlaying) ||
                           (dialogueManager != null && dialogueManager.IsDialogueActive) ||
                           (notebookPanel != null && notebookPanel.IsOpen);

            if (!blocked && documentModals != null)
            {
                for (int i = 0; i < documentModals.Length; i++)
                {
                    if (documentModals[i] != null && documentModals[i].IsOpen)
                    {
                        blocked = true;
                        break;
                    }
                }
            }

            if (!blocked)
            {
                if (playerController != null) playerController.enabled = true;
                if (sanityManager != null) sanityManager.SetAutoDecay(true);
            }
        }

        /// <summary>
        /// Agrega un objeto al inventario o actualiza sus datos si el itemId ya existe
        /// (ej. actualizar "telefono_apagado" a "Teléfono encendido — 1 mensaje sin leer").
        /// </summary>
        public void AddItem(string itemId, string itemName, string description, Sprite icon = null)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].itemId == itemId)
                {
                    items[i].itemName = itemName;
                    items[i].description = description;
                    if (icon != null) items[i].icon = icon;
                    selectedItemIndex = i;
                    RefreshUI();
                    return;
                }
            }

            items.Add(new InventoryItemEntry
            {
                itemId = itemId,
                itemName = itemName,
                description = description,
                icon = icon
            });

            selectedItemIndex = items.Count - 1;
            RefreshUI();
        }

        /// <summary>
        /// Comprueba si un objeto está registrado en el inventario.
        /// </summary>
        public bool HasItem(string itemId)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].itemId == itemId) return true;
            }
            return false;
        }

        /// <summary>
        /// Desbloquea un fragmento o recuerdo completo en la página derecha del álbum.
        /// </summary>
        public void UnlockMemory(string memoryId, string title, Sprite sprite, bool playStoryboardOnClick = false)
        {
            if (string.IsNullOrEmpty(memoryId)) return;

            AlbumMemoryEntry entry = memories.Find(m => m.memoryId == memoryId);
            if (entry == null)
            {
                entry = new AlbumMemoryEntry
                {
                    memoryId = memoryId,
                    title = title,
                    sprite = sprite,
                    isUnlocked = true,
                    triggersStoryboard = playStoryboardOnClick
                };
                memories.Add(entry);
            }
            else
            {
                entry.isUnlocked = true;
                if (!string.IsNullOrEmpty(title)) entry.title = title;
                if (sprite != null) entry.sprite = sprite;
                if (playStoryboardOnClick) entry.triggersStoryboard = true;
            }

            RefreshUI();
        }

        /// <summary>
        /// Muestra una notificación temporal discreta en pantalla.
        /// </summary>
        public void ShowToast(string message, float duration = 3.2f)
        {
            if (toastRoot == null || toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message, duration));
        }

        private IEnumerator ToastRoutine(string message, float duration)
        {
            toastText.text = message;
            toastRoot.SetActive(true);
            yield return new WaitForSeconds(duration);
            toastRoot.SetActive(false);
            toastRoutine = null;
        }

        public void SelectItem(int index)
        {
            int nextIndex = (index < 0 || index >= items.Count) ? -1 : index;
            if (nextIndex != selectedItemIndex && nextIndex >= 0)
            {
                PlayPageTurnSfx();
            }
            selectedItemIndex = nextIndex;
            RefreshLeftPage();
        }

        private void ExamineSelectedItem()
        {
            if (selectedItemIndex < 0 || selectedItemIndex >= items.Count) return;
            var item = items[selectedItemIndex];

            // Releer la libreta si está en Primer plano
            if (item.itemId == "libreta_karol" && notebookPanel != null)
            {
                CloseInventory();
                if (playerController != null) playerController.enabled = false;
                if (sanityManager != null) sanityManager.SetAutoDecay(false);
                notebookPanel.Open(() =>
                {
                    if (playerController != null) playerController.enabled = true;
                    if (sanityManager != null) sanityManager.SetAutoDecay(true);
                });
                return;
            }

            // Releer la carta si estamos en Segundo plano y existe LetterViewerPanel
            if (item.itemId == "carta_sin_responder" && documentModals != null)
            {
                for (int i = 0; i < documentModals.Length; i++)
                {
                    if (documentModals[i] != null && documentModals[i].gameObject.name == "LetterViewerPanel")
                    {
                        var letterModal = documentModals[i];
                        CloseInventory();
                        letterModal.Open(() =>
                        {
                            if (playerController != null) playerController.enabled = true;
                        });
                        return;
                    }
                }
            }
        }

        private void OnPolaroidClicked(int slotIdx)
        {
            int slotsPerPage = Mathf.Max(1, polaroidSlots.Length);
            int memIndex = currentAlbumPage * slotsPerPage + slotIdx;
            if (memIndex < 0 || memIndex >= memories.Count) return;

            var mem = memories[memIndex];
            if (!mem.isUnlocked) return;

            ResolveSceneReferences();
            if (storyboardPlayer == null) return;

            string activeSceneName = SceneManager.GetActiveScene().name;
            bool canReplayHere =
                (mem.memoryId == "memoria_01" && activeSceneName == "Primer Plano") ||
                (mem.memoryId.StartsWith("fragmento_foto_") && activeSceneName == "Primer Plano" && memories.Exists(m => m.memoryId == "memoria_01" && m.isUnlocked)) ||
                (mem.memoryId == "memoria_02" && activeSceneName == "Segundo plano") ||
                (mem.memoryId == "memoria_03" && activeSceneName == "Tercer Plano");

            if (canReplayHere)
            {
                CloseInventory();
                // Repetir el storyboard devolviendo simplemente el control al terminar
                storyboardPlayer.PlayStoryboard(() =>
                {
                    if (playerController != null) playerController.enabled = true;
                    if (sanityManager != null) sanityManager.SetAutoDecay(true);
                });
            }
        }

        public void PreviousAlbumPage()
        {
            if (currentAlbumPage > 0)
            {
                currentAlbumPage--;
                PlayPageTurnSfx();
                RefreshRightPage();
            }
        }

        public void NextAlbumPage()
        {
            int slotsPerPage = Mathf.Max(1, polaroidSlots.Length);
            int maxPage = Mathf.Max(0, (memories.Count - 1) / slotsPerPage);
            if (currentAlbumPage < maxPage)
            {
                currentAlbumPage++;
                PlayPageTurnSfx();
                RefreshRightPage();
            }
        }

        public void PlayPageTurnSfx()
        {
            if (pageTurnSource == null || pageTurnClip == null) return;

            if (pageTurnRoutine != null)
            {
                StopCoroutine(pageTurnRoutine);
                pageTurnRoutine = null;
            }

            pageTurnSource.Stop();
            pageTurnSource.clip = pageTurnClip;
            pageTurnSource.loop = false;
            pageTurnSource.volume = sfxVolume;
            pageTurnSource.time = 0f;
            pageTurnSource.Play();

            pageTurnRoutine = StartCoroutine(StopPageTurnAfterDurationRoutine());
        }

        private IEnumerator StopPageTurnAfterDurationRoutine()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, pageTurnDuration));

            if (pageTurnSource != null)
            {
                pageTurnSource.Stop();
            }
            pageTurnRoutine = null;
        }

        private void PlayInventorySfx(AudioClip clip)
        {
            if (sfxAudioSource != null && clip != null)
            {
                sfxAudioSource.PlayOneShot(clip, sfxVolume);
            }
        }

        public void RefreshUI()
        {
            RefreshLeftPage();
            RefreshRightPage();
        }

        private void RefreshLeftPage()
        {
            for (int i = 0; i < itemSlots.Length; i++)
            {
                var slot = itemSlots[i];
                if (slot == null) continue;

                bool hasItem = i < items.Count;
                if (hasItem)
                {
                    var item = items[i];
                    if (slot.iconImage != null)
                    {
                        slot.iconImage.sprite = item.icon;
                        slot.iconImage.enabled = item.icon != null;
                    }
                    if (slot.labelText != null)
                    {
                        slot.labelText.text = item.itemName;
                        slot.labelText.gameObject.SetActive(true);
                    }
                    if (slot.button != null) slot.button.interactable = true;
                }
                else
                {
                    if (slot.iconImage != null)
                    {
                        slot.iconImage.sprite = null;
                        slot.iconImage.enabled = false;
                    }
                    if (slot.labelText != null)
                    {
                        slot.labelText.text = "";
                        slot.labelText.gameObject.SetActive(false);
                    }
                    if (slot.button != null) slot.button.interactable = false;
                }

                if (slot.selectionFrame != null)
                {
                    slot.selectionFrame.enabled = hasItem && (i == selectedItemIndex);
                }
            }

            if (selectedItemIndex >= 0 && selectedItemIndex < items.Count)
            {
                var sel = items[selectedItemIndex];
                if (selectedItemNameText != null) selectedItemNameText.text = sel.itemName;
                if (selectedItemDescText != null) selectedItemDescText.text = sel.description;
            }
            else
            {
                if (selectedItemNameText != null) selectedItemNameText.text = "SIN SELECCIÓN";
                if (selectedItemDescText != null) selectedItemDescText.text = "Explora el entorno para encontrar objetos y recuerdos.";
            }

            if (leftFooterHintText != null)
            {
                leftFooterHintText.text = "[E] Examinar  /  [T] Cerrar";
            }
        }

        private void RefreshRightPage()
        {
            int unlockedTotal = 0;
            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i].isUnlocked) unlockedTotal++;
            }

            if (albumHeaderText != null)
            {
                albumHeaderText.text = $"ÁLBUM DE RECUERDOS ({unlockedTotal}/{memories.Count})";
            }

            int slotsPerPage = Mathf.Max(1, polaroidSlots.Length);
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)memories.Count / slotsPerPage));
            currentAlbumPage = Mathf.Clamp(currentAlbumPage, 0, totalPages - 1);

            for (int i = 0; i < polaroidSlots.Length; i++)
            {
                var slot = polaroidSlots[i];
                if (slot == null || slot.slotRoot == null) continue;

                int memIndex = currentAlbumPage * slotsPerPage + i;
                if (memIndex >= memories.Count)
                {
                    slot.slotRoot.SetActive(false);
                    continue;
                }

                slot.slotRoot.SetActive(true);
                var mem = memories[memIndex];

                if (mem.isUnlocked)
                {
                    if (slot.lockedOverlay != null) slot.lockedOverlay.SetActive(false);
                    if (slot.photoImage != null)
                    {
                        slot.photoImage.sprite = mem.sprite;
                        slot.photoImage.color = mem.sprite != null ? Color.white : new Color(0.32f, 0.36f, 0.42f, 1f);
                        slot.photoImage.preserveAspect = true;
                    }
                    if (slot.titleText != null) slot.titleText.text = mem.title;
                    if (slot.button != null) slot.button.interactable = true;
                }
                else
                {
                    if (slot.lockedOverlay != null) slot.lockedOverlay.SetActive(true);
                    if (slot.photoImage != null)
                    {
                        slot.photoImage.sprite = null;
                        slot.photoImage.color = new Color(0.16f, 0.14f, 0.12f, 1f);
                    }
                    if (slot.titleText != null) slot.titleText.text = "???";
                    if (slot.button != null) slot.button.interactable = false;
                }
            }

            if (pageCounterText != null)
            {
                pageCounterText.text = $"Pág. {currentAlbumPage + 1} / {totalPages}";
            }

            if (prevPageButton != null) prevPageButton.interactable = currentAlbumPage > 0;
            if (nextPageButton != null) nextPageButton.interactable = currentAlbumPage < totalPages - 1;
        }

        private bool CheckToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.T);
#endif
        }

        private bool CheckEscapeKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private bool CheckExamineKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}
