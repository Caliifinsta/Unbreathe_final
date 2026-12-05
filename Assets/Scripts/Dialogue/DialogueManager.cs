using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unbreathe.Physics;
using Unbreathe.Sanity;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unbreathe.Dialogue
{
    /// <summary>
    /// Administrador de diálogos estilo RPG narrativo para UNBREATHE.
    /// Gestiona retratos pixel art de Karol por expresión, efecto máquina de escribir,
    /// pausa temporal de movimiento y cordura, e indicador parpadeante de avance.
    /// Cumple AGENTS.md: referencias cacheadas en Awake(), cero Find/GetComponent en Update().
    /// </summary>
    [DisallowMultipleComponent]
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("Interfaz de Diálogo (DialogueCanvas)")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private Image portraitImage;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text dialogueBodyText;
        [SerializeField] private TMP_Text continueIndicatorText;

        [Header("Retratos de Karol (PersonajeDialogos)")]
        [SerializeField] private Sprite portraitNeutral;
        [SerializeField] private Sprite portraitFeliz;
        [SerializeField] private Sprite portraitEnojada;
        [SerializeField] private Sprite portraitTriste;
        [SerializeField] private Sprite portraitSorprendida;
        [SerializeField] private Sprite portraitAvergonzada;

        [Header("Efecto Máquina de Escribir e Indicador")]
        [Tooltip("Segundos entre cada carácter.")]
        [SerializeField] private float typewriterSpeed = 0.03f;
        [Tooltip("Velocidad de parpadeo del indicador [E / Espacio] ▼.")]
        [SerializeField] private float indicatorBlinkSpeed = 3.5f;

        [Header("Referencias de Jugador y Sistemas")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private SanityManager sanityManager;

        [Header("Audio Diegético Narrativo")]
        [SerializeField] private AudioSource narrativeAudioSource;
        [Tooltip("Efecto de sonido para la máquina de escribir de diálogos (Assets/Musica/Dialogue Sound Effect).")]
        [SerializeField] private AudioClip dialogueTypeClip;
        [Range(0f, 1f)]
        [SerializeField] private float dialogueTypeVolume = 0.4f;
        [Tooltip("Para clips cortos (< 0.5s), reproducir cada N caracteres visibles.")]
        [SerializeField] private int blipCharInterval = 2;

        private readonly Queue<DialogueLine> dialogueQueue = new Queue<DialogueLine>();
        private DialogueLine currentLine;
        private Action onDialogueComplete;
        private Coroutine typewriterCoroutine;

        private bool isTyping = false;
        private int lastAdvanceFrame = -1;
        private int dialogueStartedFrame = -1;

        public bool IsDialogueActive { get; private set; }
        public bool IsTyping => isTyping;

        public event Action<DialogueLine> OnLineDisplayed;
        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (narrativeAudioSource == null)
            {
                narrativeAudioSource = GetComponent<AudioSource>();
            }
            if (narrativeAudioSource != null)
            {
                narrativeAudioSource.playOnAwake = false;
            }

            CacheSystemReferences();

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }
        }

        private void Start()
        {
            // Respaldo en Start por si algún componente se inicializó después en el mismo frame
            CacheSystemReferences();
        }

        private void CacheSystemReferences()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D>();
            }

            if (sanityManager == null)
            {
                sanityManager = FindFirstObjectByType<SanityManager>();
            }
        }

        private void Update()
        {
            if (IsDialogueActive)
            {
                UpdateContinueIndicator();

                // Evitar avanzar en el mismo frame en que se abrió el diálogo
                if (Time.frameCount > dialogueStartedFrame && CheckAdvanceInput())
                {
                    AdvanceDialogue();
                }
            }
        }

        /// <summary>
        /// Inicia una secuencia de diálogo desde un ScriptableObject DialogueData.
        /// </summary>
        public void StartDialogue(DialogueData data)
        {
            if (data == null || data.lines == null || data.lines.Length == 0) return;
            StartDialogue(data.lines, null);
        }

        /// <summary>
        /// Inicia una secuencia de diálogo con retratos y efecto máquina de escribir.
        /// Pausa PlayerController3D y SanityManager hasta finalizar.
        /// </summary>
        public void StartDialogue(DialogueLine[] lines, Action onComplete = null)
        {
            if (lines == null || lines.Length == 0) return;

            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            dialogueQueue.Clear();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null)
                {
                    dialogueQueue.Enqueue(lines[i]);
                }
            }

            if (dialogueQueue.Count == 0) return;

            onDialogueComplete = onComplete;
            IsDialogueActive = true;
            dialogueStartedFrame = Time.frameCount;

            // Pausar movimiento del jugador y decremento de cordura
            if (playerController != null)
            {
                playerController.enabled = false;
            }

            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(false);
            }

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            OnDialogueStarted?.Invoke();
            DisplayNextLine();
        }

        /// <summary>
        /// Completa la línea si aún se está escribiendo, o avanza a la siguiente línea.
        /// </summary>
        public void AdvanceDialogue()
        {
            if (!IsDialogueActive) return;

            // Evita doble avance si PlayerDialogueActivator y DialogueManager reciben la tecla en el mismo frame
            if (Time.frameCount == lastAdvanceFrame) return;
            lastAdvanceFrame = Time.frameCount;

            if (isTyping)
            {
                CompleteCurrentLineInstantly();
                return;
            }

            DisplayNextLine();
        }

        private void DisplayNextLine()
        {
            if (dialogueQueue.Count > 0)
            {
                currentLine = dialogueQueue.Dequeue();

                if (speakerNameText != null)
                {
                    speakerNameText.text = string.IsNullOrEmpty(currentLine.speakerName) ? "Karol" : currentLine.speakerName;
                }

                if (portraitImage != null)
                {
                    Sprite portrait = GetPortraitSprite(currentLine.expression);
                    portraitImage.sprite = portrait;
                    portraitImage.enabled = portrait != null;
                }

                PlayVoiceAudio(currentLine.voiceAudio);
                OnLineDisplayed?.Invoke(currentLine);

                if (typewriterCoroutine != null)
                {
                    StopCoroutine(typewriterCoroutine);
                }
                typewriterCoroutine = StartCoroutine(TypewriterRoutine(currentLine.message ?? string.Empty));
            }
            else
            {
                EndDialogue();
            }
        }

        private IEnumerator TypewriterRoutine(string fullText)
        {
            isTyping = true;

            bool hasCustomVoice = currentLine != null && currentLine.voiceAudio != null;
            bool useContinuousTypeAudio = !hasCustomVoice && narrativeAudioSource != null && dialogueTypeClip != null && dialogueTypeClip.length > 0.5f;
            bool useBlipTypeAudio = !hasCustomVoice && narrativeAudioSource != null && dialogueTypeClip != null && dialogueTypeClip.length <= 0.5f;

            if (useContinuousTypeAudio && !string.IsNullOrEmpty(fullText))
            {
                narrativeAudioSource.Stop();
                narrativeAudioSource.clip = dialogueTypeClip;
                narrativeAudioSource.loop = true;
                narrativeAudioSource.volume = dialogueTypeVolume;
                narrativeAudioSource.pitch = 1f;
                narrativeAudioSource.Play();
            }

            if (dialogueBodyText != null)
            {
                dialogueBodyText.text = fullText;
                dialogueBodyText.maxVisibleCharacters = 0;

                int totalChars = fullText.Length;
                int visibleNonSpaceCount = 0;
                for (int i = 1; i <= totalChars; i++)
                {
                    dialogueBodyText.maxVisibleCharacters = i;
                    if (useBlipTypeAudio && !char.IsWhiteSpace(fullText[i - 1]))
                    {
                        visibleNonSpaceCount++;
                        if (visibleNonSpaceCount % Mathf.Max(1, blipCharInterval) == 1)
                        {
                            narrativeAudioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                            narrativeAudioSource.PlayOneShot(dialogueTypeClip, dialogueTypeVolume);
                        }
                    }
                    yield return new WaitForSeconds(typewriterSpeed);
                }

                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
            }

            if (useContinuousTypeAudio)
            {
                StopTypewriterAudio();
            }

            isTyping = false;
            typewriterCoroutine = null;
        }

        private void CompleteCurrentLineInstantly()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            StopTypewriterAudio();

            if (dialogueBodyText != null && currentLine != null)
            {
                dialogueBodyText.text = currentLine.message ?? string.Empty;
                dialogueBodyText.maxVisibleCharacters = int.MaxValue;
            }

            isTyping = false;
        }

        private void StopTypewriterAudio()
        {
            if (narrativeAudioSource != null && narrativeAudioSource.clip == dialogueTypeClip)
            {
                if (narrativeAudioSource.isPlaying)
                {
                    narrativeAudioSource.Stop();
                }
                narrativeAudioSource.loop = false;
            }
        }

        private void OnDisable()
        {
            StopTypewriterAudio();
        }

        public void EndDialogue()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }

            isTyping = false;
            IsDialogueActive = false;
            currentLine = null;

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            if (narrativeAudioSource != null && narrativeAudioSource.isPlaying)
            {
                narrativeAudioSource.Stop();
            }

            // Restaurar movimiento y cordura
            if (playerController != null)
            {
                playerController.enabled = true;
            }

            if (sanityManager != null)
            {
                sanityManager.SetAutoDecay(true);
            }

            OnDialogueEnded?.Invoke();

            Action callback = onDialogueComplete;
            onDialogueComplete = null;
            callback?.Invoke();
        }

        /// <summary>
        /// Devuelve el sprite de retrato correspondiente a la expresión de Karol.
        /// </summary>
        public Sprite GetPortraitSprite(KarolExpression expression)
        {
            switch (expression)
            {
                case KarolExpression.Feliz:       return portraitFeliz;
                case KarolExpression.Enojada:     return portraitEnojada;
                case KarolExpression.Triste:      return portraitTriste;
                case KarolExpression.Sorprendida: return portraitSorprendida;
                case KarolExpression.Avergonzada: return portraitAvergonzada;
                case KarolExpression.Neutral:
                default:                          return portraitNeutral;
            }
        }

        private void UpdateContinueIndicator()
        {
            if (continueIndicatorText == null) return;

            if (isTyping)
            {
                continueIndicatorText.alpha = 0.25f;
            }
            else
            {
                float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * indicatorBlinkSpeed));
                continueIndicatorText.alpha = pulse;
            }
        }

        private bool CheckAdvanceInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }
            return false;
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Space) ||
                   UnityEngine.Input.GetKeyDown(KeyCode.E) ||
                   UnityEngine.Input.GetMouseButtonDown(0);
#endif
        }

        private void PlayVoiceAudio(AudioClip clip)
        {
            if (narrativeAudioSource != null && clip != null)
            {
                narrativeAudioSource.Stop();
                narrativeAudioSource.clip = clip;
                narrativeAudioSource.Play();
            }
        }
    }
}
