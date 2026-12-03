using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
        public bool triggersStoryboardMemoria01;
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
    /// Controlador de Inventario + Álbum de Recuerdos (libreta abierta de 2 páginas).
    /// Se abre/cierra con la tecla T (y cierra con Esc), pausando PlayerController3D y SanityManager,
    /// y desbloqueando/mostrando el cursor del ratón para interactuar con objetos y Polaroids.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [Header("Persistencia entre Escenas")]
        [SerializeField] private bool persistAcrossScenes = false;

        [Header("Canvas Principal (InventoryAlbumCanvas)")]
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

        [Header("Referencias de Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private IntroCutsceneManager introCutsceneManager;
        [SerializeField] private NotebookPanelUI notebookPanel;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;

        [Header("Datos del Álbum Iniciales")]
        [SerializeField] private List<AlbumMemoryEntry> memories = new List<AlbumMemoryEntry>
        {
            new AlbumMemoryEntry { memoryId = "fragmento_foto_1", title = "Fragmento 1/3", isUnlocked = false, triggersStoryboardMemoria01 = false },
            new AlbumMemoryEntry { memoryId = "fragmento_foto_2", title = "Fragmento 2/3", isUnlocked = false, triggersStoryboardMemoria01 = false },
            new AlbumMemoryEntry { memoryId = "fragmento_foto_3", title = "Fragmento 3/3", isUnlocked = false, triggersStoryboardMemoria01 = false },
            new AlbumMemoryEntry { memoryId = "memoria_01", title = "Foto con amigos", isUnlocked = false, triggersStoryboardMemoria01 = true }
        };

        private readonly List<InventoryItemEntry> items = new List<InventoryItemEntry>();
        private int selectedItemIndex = -1;
        private int currentAlbumPage = 0;
        private bool isOpen = false;
        private Coroutine toastRoutine;

        public bool IsOpen => isOpen;
        public int ItemCount => items.Count;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (persistAcrossScenes)
                {
                    DontDestroyOnLoad(gameObject);
                }
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (inventoryRoot != null)
            {
                inventoryRoot.SetActive(false);
            }

            if (toastRoot != null)
            {
                toastRoot.SetActive(false);
            }

            BindSlotButtons();
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
            RefreshUI();
        }

        private void ResolveReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (sanityManager == null) sanityManager = FindFirstObjectByType<SanityManager>();
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (introCutsceneManager == null) introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            if (notebookPanel == null) notebookPanel = FindFirstObjectByType<NotebookPanelUI>(FindObjectsInactive.Include);
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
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
            return true;
        }

        public void OpenInventory()
        {
            if (isOpen) return;
            isOpen = true;
            ResolveReferences();

            if (playerController != null) playerController.enabled = false;
            if (sanityManager != null) sanityManager.SetAutoDecay(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (inventoryRoot != null) inventoryRoot.SetActive(true);
            RefreshUI();
        }

        public void CloseInventory()
        {
            if (!isOpen) return;
            isOpen = false;

            if (inventoryRoot != null) inventoryRoot.SetActive(false);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            // Solo devolver control si no se acaba de abrir el storyboard u otro modal
            bool blocked = (storyboardPlayer != null && storyboardPlayer.IsPlaying) ||
                           (dialogueManager != null && dialogueManager.IsDialogueActive) ||
                           (notebookPanel != null && notebookPanel.IsOpen);

            if (!blocked)
            {
                if (playerController != null) playerController.enabled = true;
                if (sanityManager != null) sanityManager.SetAutoDecay(true);
            }
        }

        /// <summary>
        /// Agrega un objeto al inventario (3x3) si aún no existe.
        /// </summary>
        public void AddItem(string itemId, string itemName, string description, Sprite icon = null)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].itemId == itemId)
                {
                    // Actualizar datos por si se agregó ícono o texto mejorado
                    items[i].itemName = itemName;
                    items[i].description = description;
                    if (icon != null) items[i].icon = icon;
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
                    triggersStoryboardMemoria01 = playStoryboardOnClick
                };
                memories.Add(entry);
            }
            else
            {
                entry.isUnlocked = true;
                if (!string.IsNullOrEmpty(title)) entry.title = title;
                if (sprite != null) entry.sprite = sprite;
                if (playStoryboardOnClick) entry.triggersStoryboardMemoria01 = true;
            }

            RefreshUI();
        }

        /// <summary>
        /// Muestra una notificación temporal discreta en pantalla (ej. "Teléfono guardado en el inventario [T]").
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
            if (index < 0 || index >= items.Count)
            {
                selectedItemIndex = -1;
            }
            else
            {
                selectedItemIndex = index;
            }
            RefreshLeftPage();
        }

        private void ExamineSelectedItem()
        {
            if (selectedItemIndex < 0 || selectedItemIndex >= items.Count) return;
            var item = items[selectedItemIndex];

            // Si es la libreta, permite volver a abrir sus páginas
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
            }
        }

        private void OnPolaroidClicked(int slotIdx)
        {
            int slotsPerPage = Mathf.Max(1, polaroidSlots.Length);
            int memIndex = currentAlbumPage * slotsPerPage + slotIdx;
            if (memIndex < 0 || memIndex >= memories.Count) return;

            var mem = memories[memIndex];
            if (!mem.isUnlocked) return;

            // Si Memoria01 está desbloqueada (o se hace clic en ella), reproducir el storyboard
            bool memoria01Unlocked = memories.Exists(m => m.memoryId == "memoria_01" && m.isUnlocked);
            if ((mem.triggersStoryboardMemoria01 || memoria01Unlocked) && storyboardPlayer != null)
            {
                CloseInventory();
                storyboardPlayer.PlayMemoria01();
            }
        }

        public void PreviousAlbumPage()
        {
            if (currentAlbumPage > 0)
            {
                currentAlbumPage--;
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
                RefreshRightPage();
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
                if (selectedItemDescText != null) selectedItemDescText.text = "Explora la calle para encontrar objetos y recuerdos.";
            }

            if (leftFooterHintText != null)
            {
                leftFooterHintText.text = "[E] Examinar  /  [T] Cerrar";
            }
        }

        private void RefreshRightPage()
        {
            // Contar fragmentos desbloqueados (0/3)
            int unlockedFragments = 0;
            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i].memoryId.StartsWith("fragmento_foto_") && memories[i].isUnlocked)
                {
                    unlockedFragments++;
                }
            }

            if (albumHeaderText != null)
            {
                albumHeaderText.text = $"ÁLBUM DE RECUERDOS ({unlockedFragments}/3)";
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
