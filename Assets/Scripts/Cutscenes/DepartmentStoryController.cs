using System.Collections;
using UnityEngine;
using Unbreathe.Dialogue;
using Unbreathe.Interaction;
using Unbreathe.Inventory;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.UI;

namespace Unbreathe.Cutscenes
{
    /// <summary>
    /// Orquestador narrativo lineal del Escenario 2 ("Segundo plano" — El Departamento).
    /// Secuencia:
    /// 0. Diálogo de entrada -> Objetivo: tumba_fur (Foto familiar)
    /// 1. Foto familiar (solo diálogo, sin flashback) -> Objetivo: bed1 (Carta)
    /// 2. Carta en hoja de papel -> diálogo -> Objetivo: sek4 (Cargar celular)
    /// 3. Pantalla del celular cargando con mensaje -> Storyboard Memoria02 (6 paneles)
    /// 4. Transformación lumínica cálida + diálogo final -> Objetivo: salir hacia Tercer plano.
    /// </summary>
    public class DepartmentStoryController : MonoBehaviour
    {
        [Header("Sistemas")]
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private ObjectiveIndicator objectiveIndicator;
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;

        [Header("Objetos Interactuables (Pasos 1, 2, 3)")]
        [SerializeField] private DepartmentInteractable fotoFamiliarInteractable;
        [SerializeField] private DepartmentInteractable cartaInteractable;
        [SerializeField] private DepartmentInteractable cargarCelularInteractable;
        [SerializeField] private Transform exitObjectiveTarget;

        [Header("Visores Modales (Pasos 1, 2 y 3)")]
        [SerializeField] private GameObject photoInspectPanel;
        [SerializeField] private CanvasGroup photoInspectCanvasGroup;
        [SerializeField] private float photoFadeInDuration = 0.25f;
        [SerializeField] private SimpleDocumentModalUI letterViewerPanel;
        [SerializeField] private SimpleDocumentModalUI phoneMessagesPanel;

        private Coroutine photoFadeRoutine;

        [Header("Inventario / Álbum (Opcional)")]
        [SerializeField] private Sprite fotoFamiliarSprite;
        [SerializeField] private Sprite memoria02ThumbSprite;

        [Header("Transformación Lumínica de Alivio (Cierre)")]
        [SerializeField] private Light directionalLight;
        [SerializeField] private float targetLightIntensity = 0.85f;
        [SerializeField] private Color targetLightColor = new Color(1.0f, 0.91f, 0.78f, 1f);
        [SerializeField] private Color targetAmbientColor = new Color(0.28f, 0.27f, 0.30f, 1f);
        [SerializeField] private float lightingTransitionDuration = 1.6f;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();

            // Asegurar estado inicial bloqueado hasta terminar el diálogo de entrada
            if (photoInspectPanel != null) photoInspectPanel.SetActive(false);
            if (cartaInteractable != null) cartaInteractable.gameObject.SetActive(false);
            if (cargarCelularInteractable != null) cargarCelularInteractable.gameObject.SetActive(false);

            StartCoroutine(BeginEntranceDialogueRoutine());
        }

        private void ResolveReferences()
        {
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (objectiveIndicator == null) objectiveIndicator = FindFirstObjectByType<ObjectiveIndicator>(FindObjectsInactive.Include);
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (directionalLight == null)
            {
                var dl = GameObject.Find("Directional light");
                if (dl != null) directionalLight = dl.GetComponent<Light>();
            }
        }

        private IEnumerator BeginEntranceDialogueRoutine()
        {
            yield return null; // Esperar 1 frame para que DialogueManager.Awake/Start terminen

            DialogueLine[] introLines = new DialogueLine[]
            {
                new DialogueLine("Karol", "Todo sigue igual...", KarolExpression.Neutral),
                new DialogueLine("Karol", "Pero se siente diferente.", KarolExpression.Triste)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(introLines, OnEntranceDialogueFinished);
            }
            else
            {
                OnEntranceDialogueFinished();
            }
        }

        private void OnEntranceDialogueFinished()
        {
            if (fotoFamiliarInteractable != null)
            {
                fotoFamiliarInteractable.Unlock();
            }
            if (objectiveIndicator != null)
            {
                Transform target = fotoFamiliarInteractable != null ? fotoFamiliarInteractable.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Examina la fotografía familiar");
            }
        }

        /// <summary>
        /// Paso 1: Llamado al interactuar con Objeto_FotoFamiliar en tumba_fur.
        /// Muestra PhotoInspectPanel con FotoFamiliar en pantalla mientras corre el diálogo en DialogueManager.
        /// </summary>
        public void HandleFamilyPhotoInteracted()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(
                    "foto_familiar",
                    "FOTOGRAFÍA FAMILIAR",
                    "FOTOGRAFÍA FAMILIAR — Siempre estaban ahí... ¿por qué empecé a alejarme?",
                    fotoFamiliarSprite
                );
                InventoryManager.Instance.UnlockMemory(
                    "foto_familiar",
                    "Foto familiar",
                    fotoFamiliarSprite,
                    false
                );
            }

            // Activar PhotoInspectPanel con Fade In rápido (~0.25s)
            ShowPhotoInspectPanel();

            DialogueLine[] lines = new DialogueLine[]
            {
                new DialogueLine("Karol", "Siempre estaban ahí... ¿por qué empecé a alejarme?", KarolExpression.Triste)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(lines, OnFamilyPhotoDialogueFinished);
            }
            else
            {
                OnFamilyPhotoDialogueFinished();
            }
        }

        private void ShowPhotoInspectPanel()
        {
            if (photoInspectPanel == null) return;

            if (photoFadeRoutine != null)
            {
                StopCoroutine(photoFadeRoutine);
                photoFadeRoutine = null;
            }

            photoInspectPanel.SetActive(true);
            if (photoInspectCanvasGroup != null)
            {
                photoFadeRoutine = StartCoroutine(FadePhotoInRoutine());
            }
        }

        private IEnumerator FadePhotoInRoutine()
        {
            float elapsed = 0f;
            photoInspectCanvasGroup.alpha = 0f;
            while (elapsed < photoFadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                photoInspectCanvasGroup.alpha = Mathf.Clamp01(elapsed / photoFadeInDuration);
                yield return null;
            }
            photoInspectCanvasGroup.alpha = 1f;
            photoFadeRoutine = null;
        }

        private void HidePhotoInspectPanel()
        {
            if (photoFadeRoutine != null)
            {
                StopCoroutine(photoFadeRoutine);
                photoFadeRoutine = null;
            }
            if (photoInspectCanvasGroup != null)
            {
                photoInspectCanvasGroup.alpha = 0f;
            }
            if (photoInspectPanel != null)
            {
                photoInspectPanel.SetActive(false);
            }
        }

        private void OnFamilyPhotoDialogueFinished()
        {
            HidePhotoInspectPanel();

            if (playerController != null)
            {
                playerController.enabled = true;
            }

            if (cartaInteractable != null)
            {
                cartaInteractable.Unlock();
            }
            if (objectiveIndicator != null)
            {
                Transform target = cartaInteractable != null ? cartaInteractable.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Revisa la carta sobre el sofá");
            }
        }

        /// <summary>
        /// Paso 2: Llamado al interactuar con Objeto_CartaDepartamento en bed1.
        /// Abre el panel estilo hoja de papel (LetterViewerPanel).
        /// </summary>
        public void HandleLetterInteracted()
        {
            if (letterViewerPanel != null)
            {
                letterViewerPanel.Open(OnLetterClosed);
            }
            else
            {
                OnLetterClosed();
            }
        }

        private void OnLetterClosed()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(
                    "carta_sin_responder",
                    "Carta sin responder",
                    "«Karol, hace semanas que no respondes ni sales con nosotros. No sé si estás pasando por un mal momento, pero quiero que sepas que seguimos aquí. No tienes que esconderte cuando algo duele.»",
                    null
                );
            }

            DialogueLine[] lines = new DialogueLine[]
            {
                new DialogueLine("Karol", "No era que no quisiera hablar... simplemente no sabía qué decir.", KarolExpression.Triste)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(lines, OnLetterDialogueFinished);
            }
            else
            {
                OnLetterDialogueFinished();
            }
        }

        private void OnLetterDialogueFinished()
        {
            if (cargarCelularInteractable != null)
            {
                cargarCelularInteractable.Unlock();
            }
            if (objectiveIndicator != null)
            {
                Transform target = cargarCelularInteractable != null ? cargarCelularInteractable.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Carga tu celular en el escritorio de la PC");
            }
        }

        /// <summary>
        /// Paso 3: Llamado al interactuar con Objeto_CargarCelular en sek4.
        /// Abre la pantalla del celular cargando (PhoneMessagesPanel).
        /// </summary>
        public void HandlePhoneChargeInteracted()
        {
            // Actualizar "Teléfono apagado" (o agregarlo si se prueba directo en Segundo plano)
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(
                    "telefono_apagado",
                    "Teléfono encendido — 1 mensaje sin leer",
                    "TELÉFONO ENCENDIDO — 1 mensaje sin leer:\n«Karol, hace tiempo que no sabemos de ti. ¿Estás bien?»",
                    null
                );
            }

            if (phoneMessagesPanel != null)
            {
                phoneMessagesPanel.Open(OnPhoneMessagesClosed);
            }
            else
            {
                OnPhoneMessagesClosed();
            }
        }

        private void OnPhoneMessagesClosed()
        {
            // Paso 4: Disparar automáticamente el Storyboard de Memoria02 (6 paneles)
            if (storyboardPlayer != null)
            {
                storyboardPlayer.PlayStoryboard(OnMemoria02Completed);
            }
            else
            {
                OnMemoria02Completed();
            }
        }

        /// <summary>
        /// Cierre del Escenario 2: Transformación cálida del departamento y diálogo final.
        /// </summary>
        public void OnMemoria02Completed()
        {
            StartCoroutine(WarmUpApartmentLightingRoutine());

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.UnlockMemory("memoria_02", "Memoria 02: Aislamiento", memoria02ThumbSprite, true);
            }

            DialogueLine[] finalLines = new DialogueLine[]
            {
                new DialogueLine("Karol", "No puedo seguir escondiéndome.", KarolExpression.Neutral),
                new DialogueLine("Karol", "Tengo que salir de aquí... necesito ir a la antigua estación del teleférico.", KarolExpression.Neutral)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(finalLines, OnFinalDialogueCompleted);
            }
            else
            {
                OnFinalDialogueCompleted();
            }
        }

        private void OnFinalDialogueCompleted()
        {
            if (playerController != null)
            {
                playerController.enabled = true;
            }

            if (objectiveIndicator != null)
            {
                objectiveIndicator.SetObjective(exitObjectiveTarget, "Objetivo: Sal hacia la antigua estación del teleférico");
            }
        }

        private IEnumerator WarmUpApartmentLightingRoutine()
        {
            float startIntensity = directionalLight != null ? directionalLight.intensity : 0.35f;
            Color startColor = directionalLight != null ? directionalLight.color : Color.white;
            Color startAmbient = RenderSettings.ambientLight;

            float elapsed = 0f;
            while (elapsed < lightingTransitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / lightingTransitionDuration);
                if (directionalLight != null)
                {
                    directionalLight.intensity = Mathf.Lerp(startIntensity, targetLightIntensity, t);
                    directionalLight.color = Color.Lerp(startColor, targetLightColor, t);
                }
                RenderSettings.ambientLight = Color.Lerp(startAmbient, targetAmbientColor, t);
                yield return null;
            }

            if (directionalLight != null)
            {
                directionalLight.intensity = targetLightIntensity;
                directionalLight.color = targetLightColor;
            }
            RenderSettings.ambientLight = targetAmbientColor;
        }
    }
}
