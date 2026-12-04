using System.Collections;
using UnityEngine;
using Unbreathe.Dialogue;
using Unbreathe.Interaction;
using Unbreathe.Inventory;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.Sanity;
using Unbreathe.UI;

namespace Unbreathe.Cutscenes
{
    /// <summary>
    /// Orquestador del desenlace completo del Escenario 3 ("Tercer Plano" — El Teatro en el Espacio).
    /// Secuencia:
    /// 0. Diálogo inicial sobre la pasarela espacial -> Objetivo: entrar al teatro.
    /// 1. Objeto_FotoFinal en el pasillo -> registra foto, enciende proyector tenue -> Objetivo: acercarse a Screen.
    /// 2. Trigger_ProyectorMemoria03 -> proyecta cada panel en Screen + Storyboard Memoria03 (5 paneles).
    /// 3. Transformación final: cordura 100%, decayRate=0, niebla=0, sin maniquíes, luz cálida, Memoria03 en álbum -> Objetivo: teléfono en el escenario.
    /// 4. FinalPhoneDecision -> pantalla de chat ENVIAR MENSAJE -> diálogo final -> cierre de UNBREATHE y retorno a MainMenu.
    /// </summary>
    public class TheaterStoryController : MonoBehaviour
    {
        [Header("Sistemas")]
        [SerializeField] private DialogueManager dialogueManager;
        [SerializeField] private ObjectiveIndicator objectiveIndicator;
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private MemoryStoryboardPlayer storyboardPlayer;
        [SerializeField] private TheaterProjectorController projectorController;
        [SerializeField] private SanityManager sanityManager;
        [SerializeField] private SanityFogController sanityFogController;
        [SerializeField] private ApparitionSpawner apparitionSpawner;

        [Header("Objetos Interactuables del Teatro")]
        [SerializeField] private DepartmentInteractable fotoFinalInteractable;
        [SerializeField] private DepartmentInteractable proyectorTriggerInteractable;
        [SerializeField] private FinalPhoneDecision finalPhoneDecision;

        [Header("Recursos Visuales")]
        [SerializeField] private Sprite fotoPersonalSprite;
        [SerializeField] private Texture2D previewProjectionTexture;
        [SerializeField] private Sprite memoria03ThumbSprite;

        [Header("Transformación Lumínica Final")]
        [SerializeField] private Light warmHopeLight;
        [SerializeField] private Color warmAmbientColor = new Color(0.32f, 0.28f, 0.26f, 1f);
        [SerializeField] private float warmTransitionDuration = 2.0f;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();

            if (proyectorTriggerInteractable != null) proyectorTriggerInteractable.gameObject.SetActive(false);
            if (finalPhoneDecision != null) finalPhoneDecision.gameObject.SetActive(false);
            if (warmHopeLight != null) warmHopeLight.enabled = false;

            StartCoroutine(BeginSpaceWalkwayDialogueRoutine());
        }

        private void ResolveReferences()
        {
            if (dialogueManager == null) dialogueManager = DialogueManager.Instance ?? FindFirstObjectByType<DialogueManager>();
            if (objectiveIndicator == null) objectiveIndicator = FindFirstObjectByType<ObjectiveIndicator>(FindObjectsInactive.Include);
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController3D>();
            if (storyboardPlayer == null) storyboardPlayer = MemoryStoryboardPlayer.Instance ?? FindFirstObjectByType<MemoryStoryboardPlayer>(FindObjectsInactive.Include);
            if (projectorController == null) projectorController = FindFirstObjectByType<TheaterProjectorController>();
            if (sanityManager == null) sanityManager = SanityManager.Instance ?? FindFirstObjectByType<SanityManager>();
            if (sanityFogController == null) sanityFogController = FindFirstObjectByType<SanityFogController>();
            if (apparitionSpawner == null) apparitionSpawner = FindFirstObjectByType<ApparitionSpawner>();
        }

        private IEnumerator BeginSpaceWalkwayDialogueRoutine()
        {
            yield return null;

            DialogueLine[] introLines = new DialogueLine[]
            {
                new DialogueLine("Karol", "Desde aquí todo parece tan pequeño...", KarolExpression.Sorprendida),
                new DialogueLine("Karol", "Y yo pensé que estaba sola en todo esto.", KarolExpression.Triste)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(introLines, OnWalkwayDialogueFinished);
            }
            else
            {
                OnWalkwayDialogueFinished();
            }
        }

        private void OnWalkwayDialogueFinished()
        {
            if (fotoFinalInteractable != null)
            {
                fotoFinalInteractable.Unlock();
            }
            if (objectiveIndicator != null)
            {
                Transform target = fotoFinalInteractable != null ? fotoFinalInteractable.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Entra al teatro y explora la sala");
            }
        }

        /// <summary>
        /// Paso 1: Encontrar Objeto_FotoFinal dentro del teatro.
        /// </summary>
        public void HandleFinalPhotoInteracted()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(
                    "foto_personal_final",
                    "Fotografía personal",
                    "FOTOGRAFÍA PERSONAL — Siempre llevé esto conmigo... el proyector se encendió en cuanto la sostuve.",
                    fotoPersonalSprite
                );
            }

            if (projectorController != null)
            {
                projectorController.TurnOnDimPreview(previewProjectionTexture);
            }

            DialogueLine[] lines = new DialogueLine[]
            {
                new DialogueLine("Karol", "Siempre llevé esto conmigo... el proyector se acaba de encender.", KarolExpression.Sorprendida)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(lines, OnFinalPhotoDialogueFinished);
            }
            else
            {
                OnFinalPhotoDialogueFinished();
            }
        }

        private void OnFinalPhotoDialogueFinished()
        {
            if (proyectorTriggerInteractable != null)
            {
                proyectorTriggerInteractable.Unlock();
            }
            if (objectiveIndicator != null)
            {
                Transform target = proyectorTriggerInteractable != null ? proyectorTriggerInteractable.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Acércate a la pantalla para ver el último recuerdo");
            }
        }

        /// <summary>
        /// Paso 2: Activar Trigger_ProyectorMemoria03 frente al escenario mirando a Screen.
        /// </summary>
        public void HandleProjectorMemoryInteracted()
        {
            if (storyboardPlayer != null)
            {
                storyboardPlayer.OnPanelDisplayed -= HandleStoryboardPanelDisplayed;
                storyboardPlayer.OnPanelDisplayed += HandleStoryboardPanelDisplayed;
                storyboardPlayer.PlayStoryboard(OnMemoria03Completed);
            }
            else
            {
                OnMemoria03Completed();
            }
        }

        private void HandleStoryboardPanelDisplayed(int panelIndex, Sprite panelSprite)
        {
            if (projectorController != null && panelSprite != null)
            {
                projectorController.ProjectSprite(panelSprite);
            }
        }

        /// <summary>
        /// Transformación final tras completar Memoria03 (Panel 1 al Panel 5).
        /// </summary>
        public void OnMemoria03Completed()
        {
            if (storyboardPlayer != null)
            {
                storyboardPlayer.OnPanelDisplayed -= HandleStoryboardPanelDisplayed;
            }

            // 1. Cordura al 100%, decayRate = 0, sin niebla y sin maniquíes de Burak Uzun
            if (sanityManager == null) sanityManager = SanityManager.Instance;
            if (sanityManager != null) sanityManager.DisableDecayAndRestoreFull();

            if (sanityFogController == null) sanityFogController = FindFirstObjectByType<SanityFogController>();
            if (sanityFogController != null) sanityFogController.ClearFogCompletely();

            if (apparitionSpawner == null) apparitionSpawner = FindFirstObjectByType<ApparitionSpawner>();
            if (apparitionSpawner != null) apparitionSpawner.ClearAllApparitions();

            // 2. Iluminación cálida y esperanzadora del teatro
            StartCoroutine(WarmTheaterLightingRoutine());

            // 3. Guardar Memoria03 en el álbum de InventoryManager
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.UnlockMemory("memoria_03", "Memoria 03: Pedir ayuda", memoria03ThumbSprite, true);
            }

            // 4. Diálogo de catarsis
            DialogueLine[] lines = new DialogueLine[]
            {
                new DialogueLine("Karol", "Siempre pensé que tenía que resolverlo todo por mi cuenta.", KarolExpression.Triste),
                new DialogueLine("Karol", "Pero no quiero seguir fingiendo que estoy bien.", KarolExpression.Feliz)
            };

            if (dialogueManager != null)
            {
                dialogueManager.StartDialogue(lines, OnCatharsisDialogueFinished);
            }
            else
            {
                OnCatharsisDialogueFinished();
            }
        }

        private void OnCatharsisDialogueFinished()
        {
            if (playerController != null) playerController.enabled = true;

            if (finalPhoneDecision != null)
            {
                finalPhoneDecision.Unlock();
            }

            if (objectiveIndicator != null)
            {
                Transform target = finalPhoneDecision != null ? finalPhoneDecision.transform : null;
                objectiveIndicator.SetObjective(target, "Objetivo: Revisa el teléfono en el escenario");
            }
        }

        private IEnumerator WarmTheaterLightingRoutine()
        {
            Color startAmbient = RenderSettings.ambientLight;
            if (warmHopeLight != null)
            {
                warmHopeLight.enabled = true;
                warmHopeLight.intensity = 0f;
            }

            float elapsed = 0f;
            while (elapsed < warmTransitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / warmTransitionDuration);
                RenderSettings.ambientLight = Color.Lerp(startAmbient, warmAmbientColor, t);
                if (warmHopeLight != null)
                {
                    warmHopeLight.intensity = Mathf.Lerp(0f, 3.2f, t);
                }
                yield return null;
            }

            RenderSettings.ambientLight = warmAmbientColor;
            if (warmHopeLight != null) warmHopeLight.intensity = 3.2f;
        }
    }
}
