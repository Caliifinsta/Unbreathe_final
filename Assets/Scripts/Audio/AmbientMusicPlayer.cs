using System.Collections;
using UnityEngine;

namespace Unbreathe.Audio
{
    /// <summary>
    /// Reproductor de música ambiental atmosférica para las escenas de UNBREATHE.
    /// Realiza fade-in suave y reproducción continua en bucle.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class AmbientMusicPlayer : MonoBehaviour
    {
        [Header("Pista de Audio")]
        [Tooltip("Música de fondo o atmósfera de la escena.")]
        [SerializeField] private AudioClip ambientTrack;

        [Header("Control de Volumen")]
        [Range(0f, 1f)]
        [SerializeField] private float targetVolume = 0.3f;

        [Tooltip("Duración en segundos de la transición suave al iniciar la escena.")]
        [SerializeField] private float fadeInDuration = 2.0f;

        private AudioSource audioSource;
        private Coroutine fadeCoroutine;

        public float TargetVolume => targetVolume;

        private void Awake()
        {
            // Regla AGENTS.md: Almacenar referencias en caché en Awake()
            audioSource = GetComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // Audio 2D envolvente
            audioSource.volume = 0f;

            if (ambientTrack != null)
            {
                audioSource.clip = ambientTrack;
            }
        }

        private void Start()
        {
            if (audioSource.clip != null)
            {
                audioSource.Play();
                StartFade(targetVolume, fadeInDuration);
            }
        }

        /// <summary>
        /// Reduce suavemente el volumen de la música ambiental hasta 0.
        /// </summary>
        public void FadeOut(float duration = 1.2f)
        {
            if (audioSource == null) return;
            StartFade(0f, duration);
        }

        /// <summary>
        /// Restaura suavemente el volumen de la música ambiental hasta targetVolume.
        /// </summary>
        public void RestoreVolume(float duration = 1.2f)
        {
            if (audioSource == null) return;
            if (!audioSource.isPlaying && audioSource.clip != null)
            {
                audioSource.Play();
            }
            StartFade(targetVolume, duration);
        }

        private void StartFade(float toVolume, float duration)
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeRoutine(toVolume, duration));
        }

        private IEnumerator FadeRoutine(float toVolume, float duration)
        {
            float startVolume = audioSource.volume;
            if (duration <= 0f)
            {
                audioSource.volume = toVolume;
                fadeCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                audioSource.volume = Mathf.Lerp(startVolume, toVolume, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            audioSource.volume = toVolume;
            fadeCoroutine = null;
        }

        public void SetVolume(float newVolume)
        {
            targetVolume = Mathf.Clamp01(newVolume);
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }
            if (audioSource != null)
            {
                audioSource.volume = targetVolume;
            }
        }
    }
}
