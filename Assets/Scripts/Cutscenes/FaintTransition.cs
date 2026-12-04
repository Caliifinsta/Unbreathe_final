using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;
using Unbreathe.Physics;

namespace Unbreathe.Cutscenes
{
    /// <summary>
    /// Efecto cinematográfico de desmayo al cerrar el Escenario 2 ("Segundo plano").
    /// Desactiva el control del jugador, balancea e inclina la cámara (Z roll suave),
    /// ejecuta un parpadeo lento a negro (cierra -> abre un poco -> negro total en ~3.5s),
    /// atenúa el volumen ambiental y carga automáticamente la escena "Tercer Plano".
    /// Cumple AGENTS.md: referencias cacheadas en Awake(), resolución segura de cámara.
    /// </summary>
    public class FaintTransition : MonoBehaviour
    {
        [Header("Escena Destino")]
        [Tooltip("Nombre exacto de la escena registrada en Build Settings.")]
        [SerializeField] private string targetSceneName = "Tercer Plano";

        [Header("Interfaz de Parpadeo (FaintCanvas)")]
        [SerializeField] private GameObject fadeCanvasRoot;
        [SerializeField] private CanvasGroup fadePanelGroup;

        [Header("Configuración de Desmayo (~3.5s)")]
        [SerializeField] private float totalDuration = 3.5f;
        [SerializeField] private float maxRollDegrees = -20f;
        [SerializeField] private float cameraSinkAmount = 0.65f;
        [SerializeField] private float swayAmplitude = 5.5f;
        [SerializeField] private float swayFrequency = 3.2f;

        [Header("Referencias")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private AudioSource ambientAudioSource;

        private Camera mainCamera;
        private CinemachineBrain cinemachineBrain;
        private bool isFainting = false;

        public bool IsFainting => isFainting;

        private void Awake()
        {
            ResolveReferences();

            if (!isFainting)
            {
                if (fadePanelGroup != null)
                {
                    fadePanelGroup.alpha = 0f;
                    fadePanelGroup.blocksRaycasts = false;
                }
                if (fadeCanvasRoot != null)
                {
                    fadeCanvasRoot.SetActive(false);
                }
            }
        }

        private void ResolveReferences()
        {
            // Regla AGENTS.md: resolución segura de cámara con respaldo FindFirstObjectByType
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = FindFirstObjectByType<Camera>();
            }

            if (mainCamera != null)
            {
                cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
            }

            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D>();
            }

            if (ambientAudioSource == null)
            {
                var ambObj = GameObject.Find("Ambience_Music_Manager");
                if (ambObj != null) ambientAudioSource = ambObj.GetComponent<AudioSource>();
            }
        }

        /// <summary>
        /// Dispara la secuencia de desmayo y la carga automática de Tercer Plano.
        /// </summary>
        public void TriggerFaint()
        {
            if (isFainting) return;
            ResolveReferences();
            StartCoroutine(FaintSequenceRoutine());
        }

        private IEnumerator FaintSequenceRoutine()
        {
            isFainting = true;

            // 1. Desactivar control del jugador
            if (playerController != null)
            {
                playerController.enabled = false;
            }

            // Pausar CinemachineBrain para poder balancear e inclinar libremente la cámara principal
            if (cinemachineBrain != null)
            {
                cinemachineBrain.enabled = false;
            }

            // Activar FadePanel
            if (fadeCanvasRoot != null)
            {
                fadeCanvasRoot.SetActive(true);
            }
            if (fadePanelGroup != null)
            {
                fadePanelGroup.alpha = 0f;
                fadePanelGroup.blocksRaycasts = true;
            }

            Vector3 startCamPos = mainCamera != null ? mainCamera.transform.position : Vector3.zero;
            Quaternion startCamRot = mainCamera != null ? mainCamera.transform.rotation : Quaternion.identity;

            float originalListenerVol = AudioListener.volume;
            float originalAmbientVol = ambientAudioSource != null ? ambientAudioSource.volume : 1f;

            // Fases del parpadeo en 3.5s:
            // [0.00 -> 1.15s]: cierra a oscuro (0 -> 0.88)
            // [1.15 -> 1.95s]: abre un poco (0.88 -> 0.30)
            // [1.95 -> 3.50s]: cierra completamente a negro (0.30 -> 1.00)
            float phase1End = totalDuration * 0.33f; // ~1.15s
            float phase2End = totalDuration * 0.56f; // ~1.96s

            float elapsed = 0f;
            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / totalDuration);

                // Curva de parpadeo lento
                float alpha;
                if (elapsed < phase1End)
                {
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / phase1End);
                    alpha = Mathf.Lerp(0f, 0.88f, t);
                }
                else if (elapsed < phase2End)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (elapsed - phase1End) / (phase2End - phase1End));
                    alpha = Mathf.Lerp(0.88f, 0.30f, t);
                }
                else
                {
                    float t = Mathf.SmoothStep(0f, 1f, (elapsed - phase2End) / (totalDuration - phase2End));
                    alpha = Mathf.Lerp(0.30f, 1f, t);
                }

                if (fadePanelGroup != null)
                {
                    fadePanelGroup.alpha = alpha;
                }

                // Balanceo e inclinación gradual de cámara (Z roll suave + caída leve)
                if (mainCamera != null)
                {
                    float eased = norm * norm;
                    float sway = Mathf.Sin(elapsed * swayFrequency) * swayAmplitude * (1f - norm * 0.35f);
                    float rollZ = Mathf.Lerp(0f, maxRollDegrees, eased) + sway;
                    float pitchX = Mathf.Lerp(0f, 10f, eased);

                    mainCamera.transform.rotation = startCamRot * Quaternion.Euler(pitchX, 0f, rollZ);
                    mainCamera.transform.position = startCamPos + Vector3.down * (cameraSinkAmount * eased);
                }

                // Atenuación progresiva del audio ambiental
                float volFactor = 1f - Mathf.SmoothStep(0f, 1f, norm);
                AudioListener.volume = originalListenerVol * volFactor;
                if (ambientAudioSource != null)
                {
                    ambientAudioSource.volume = originalAmbientVol * volFactor;
                }

                yield return null;
            }

            if (fadePanelGroup != null)
            {
                fadePanelGroup.alpha = 1f;
            }

            yield return new WaitForSeconds(0.25f);

            // Restaurar AudioListener.volume antes de cambiar de escena para que Tercer Plano no inicie silenciado
            AudioListener.volume = originalListenerVol;

            if (!string.IsNullOrEmpty(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName);
            }
        }
    }
}
