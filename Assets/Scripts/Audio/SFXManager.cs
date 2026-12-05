using System.Collections;
using UnityEngine;

namespace Unbreathe.Audio
{
    /// <summary>
    /// Gestor centralizado de efectos de sonido (SFX) para UNBREATHE.
    /// Reproducido en el grupo SFX de MainAudioMixer.
    /// Se adjunta al prefab persistente InventorySystem para estar disponible en todas las escenas.
    /// </summary>
    [DisallowMultipleComponent]
    public class SFXManager : MonoBehaviour
    {
        public static SFXManager Instance { get; private set; }

        [Header("AudioSources (Grupo SFX)")]
        [Tooltip("AudioSource general para efectos cortos (ej. pasar páginas).")]
        [SerializeField] private AudioSource sfxAudioSource;

        [Tooltip("AudioSource dedicado exclusivamente al sonido de recoger/interactuar con objetos.")]
        [SerializeField] private AudioSource pickupSource;

        [Header("Sonido de Recoger Objetos (Primeros 2 segundos)")]
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)]
        [SerializeField] private float pickupVolume = 0.7f;

        [Tooltip("Duración exacta en segundos que se reproduce el clip desde el inicio (0s).")]
        public float pickupDuration = 2.0f;

        [Header("Sonido de Pasar Páginas")]
        [SerializeField] private AudioClip pageTurnClip;
        [Range(0f, 1f)]
        [SerializeField] private float pageTurnVolume = 0.65f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                return;
            }

            Instance = this;

            if (sfxAudioSource == null)
            {
                sfxAudioSource = GetComponent<AudioSource>();
            }

            if (sfxAudioSource != null)
            {
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.spatialBlend = 0f;
            }

            if (pickupSource != null)
            {
                pickupSource.loop = false;
                pickupSource.playOnAwake = false;
                pickupSource.spatialBlend = 0f;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (pickupSource != null && pickupSource.isPlaying)
            {
                pickupSource.Stop();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void PlayPickup()
        {
            if (Instance != null)
            {
                Instance.PlayPickupInternal();
            }
        }

        public static void PlayPageTurn()
        {
            if (Unbreathe.Inventory.InventoryManager.Instance != null)
            {
                Unbreathe.Inventory.InventoryManager.Instance.PlayPageTurnSfx();
                return;
            }

            if (Instance != null)
            {
                Instance.PlayPageTurnInternal();
            }
        }

        public static void PlayOneShot(AudioClip clip, float volume = 0.7f)
        {
            if (Instance != null && Instance.sfxAudioSource != null && clip != null)
            {
                Instance.sfxAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        private void PlayPickupInternal()
        {
            if (pickupSource == null || pickupClip == null) return;

            StopAllCoroutines();
            pickupSource.Stop();

            pickupSource.clip = pickupClip;
            pickupSource.loop = false;
            pickupSource.volume = pickupVolume;
            pickupSource.time = 0f;
            pickupSource.Play();

            StartCoroutine(StopPickupAfterDurationRoutine());
        }

        private IEnumerator StopPickupAfterDurationRoutine()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, pickupDuration));

            if (pickupSource != null)
            {
                pickupSource.Stop();
            }
        }

        private void PlayPageTurnInternal()
        {
            if (sfxAudioSource != null && pageTurnClip != null)
            {
                sfxAudioSource.PlayOneShot(pageTurnClip, pageTurnVolume);
            }
        }
    }
}
