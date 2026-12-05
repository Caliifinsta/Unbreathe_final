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

        [Header("AudioSource (Grupo SFX)")]
        [SerializeField] private AudioSource sfxAudioSource;

        [Header("Clips de Efectos de Sonido")]
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)]
        [SerializeField] private float pickupVolume = 0.7f;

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
            if (sfxAudioSource != null && pickupClip != null)
            {
                sfxAudioSource.PlayOneShot(pickupClip, pickupVolume);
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
