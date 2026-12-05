using System;
using UnityEngine;
using Unbreathe.Cutscenes;
using Unbreathe.Dialogue;
using Unbreathe.Inventory;
using Unbreathe.Memories;
using Unbreathe.Physics;
using Unbreathe.UI;

namespace Unbreathe.Audio
{
    /// <summary>
    /// Sistema de audio diegético de pasos para Karol en UNBREATHE.
    /// Soporta clips continuos (> 1.5s, reproducidos en bucle con pausa automática al detenerse
    /// o durante diálogos/cinemáticas/inventario) y clips cortos de un solo paso con PlayOneShot.
    /// Cumple AGENTS.md: referencias cacheadas en Awake(), cero GetComponent() o Find() en Update().
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class PlayerFootsteps : MonoBehaviour
    {
        [Header("Efecto de Sonido de Pasos")]
        [Tooltip("Clip principal de pasos (Assets/Musica/Pasos).")]
        [SerializeField] private AudioClip footstepClip;

        [Tooltip("Lista opcional de clips cortos (respaldo si footstepClip no está asignado).")]
        [SerializeField] private AudioClip[] footstepClips;

        [Header("Configuración de Pasos")]
        [Tooltip("Intervalo entre pasos para clips cortos (<= 1.5s).")]
        [SerializeField] private float stepInterval = 0.45f;

        [Range(0.05f, 1f)]
        [SerializeField] private float stepVolume = 0.58f;

        [Tooltip("Rango de pitch para clips cortos (0.92 a 1.08).")]
        [SerializeField] private float minPitch = 0.92f;
        [SerializeField] private float maxPitch = 1.08f;

        [Tooltip("Velocidad horizontal mínima para considerar que el personaje camina.")]
        [SerializeField] private float minMoveSpeed = 0.1f;

        // Referencias cacheadas en Awake()
        private PlayerMovementController movementController;
        private PlayerController3D playerController3D;
        private AudioSource audioSource;
        private IntroCutsceneManager introCutsceneManager;
        private NotebookPanelUI notebookPanel;
        private SimpleDocumentModalUI[] documentModals = Array.Empty<SimpleDocumentModalUI>();

        private float stepTimer = 0f;
        private bool useContinuousLoop = false;

        private void Awake()
        {
            movementController = GetComponent<PlayerMovementController>();
            playerController3D = GetComponent<PlayerController3D>();
            audioSource = GetComponent<AudioSource>();

            introCutsceneManager = FindFirstObjectByType<IntroCutsceneManager>();
            notebookPanel = FindFirstObjectByType<NotebookPanelUI>(FindObjectsInactive.Include);
            documentModals = FindObjectsByType<SimpleDocumentModalUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (footstepClip == null && footstepClips != null && footstepClips.Length > 0)
            {
                footstepClip = footstepClips[0];
            }

            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.25f;
            audioSource.volume = stepVolume;

            if (footstepClip != null && footstepClip.length > 1.5f)
            {
                useContinuousLoop = true;
                audioSource.clip = footstepClip;
                audioSource.loop = true;
                audioSource.pitch = 1f;
            }
            else
            {
                useContinuousLoop = false;
                audioSource.loop = false;
            }
        }

        private void OnDisable()
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }

        private void Update()
        {
            if (audioSource == null) return;

            bool blocked = IsMovementBlockedByUIOrNarrative();
            bool isGrounded = (playerController3D != null && playerController3D.IsGrounded) ||
                              (movementController != null && movementController.IsGrounded);

            float horizontalSpeed = 0f;
            if (playerController3D != null && playerController3D.enabled)
            {
                horizontalSpeed = playerController3D.HorizontalVelocity.magnitude;
            }
            else if (movementController != null && movementController.enabled)
            {
                Vector3 vel = movementController.Velocity;
                horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;
            }

            bool isWalking = !blocked && isGrounded && horizontalSpeed > minMoveSpeed;

            if (useContinuousLoop)
            {
                if (isWalking)
                {
                    if (!audioSource.isPlaying)
                    {
                        audioSource.volume = stepVolume;
                        audioSource.Play();
                    }
                }
                else
                {
                    if (audioSource.isPlaying)
                    {
                        audioSource.Pause();
                    }
                }
            }
            else
            {
                if (isWalking)
                {
                    stepTimer += Time.deltaTime;
                    if (stepTimer >= stepInterval)
                    {
                        PlayShortFootstep();
                        stepTimer = 0f;
                    }
                }
                else
                {
                    stepTimer = stepInterval * 0.7f;
                }
            }
        }

        private bool IsMovementBlockedByUIOrNarrative()
        {
            if (playerController3D != null && !playerController3D.enabled) return true;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return true;
            if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen) return true;
            if (MemoryStoryboardPlayer.Instance != null && MemoryStoryboardPlayer.Instance.IsPlaying) return true;
            if (introCutsceneManager != null && !introCutsceneManager.IsCutsceneFinished) return true;
            if (notebookPanel != null && notebookPanel.IsOpen) return true;

            if (documentModals != null)
            {
                for (int i = 0; i < documentModals.Length; i++)
                {
                    if (documentModals[i] != null && documentModals[i].IsOpen) return true;
                }
            }

            return false;
        }

        private void PlayShortFootstep()
        {
            AudioClip clipToPlay = footstepClip;
            if (clipToPlay == null && footstepClips != null && footstepClips.Length > 0)
            {
                clipToPlay = footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)];
            }

            if (clipToPlay != null)
            {
                audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
                audioSource.PlayOneShot(clipToPlay, stepVolume);
            }
        }
    }
}
