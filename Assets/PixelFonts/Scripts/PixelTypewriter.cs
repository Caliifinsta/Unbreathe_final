using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace PixelFonts
{
    /// <summary>
    /// Reveals a TextMeshPro text one character at a time, like RPG dialogue.
    ///   typewriter.Play("Hello! Bring me three " + PixelFontIcons.Coin + " coins.");
    ///   if (pressedA && !typewriter.SkipOrDone()) ShowNextLine();
    /// Rich text tags (colour, bold ...) are never typed out. It pauses briefly after . ! ? and , ; :
    /// onCharacter fires for every letter that appears (use it for a blip sound); onFinished when the line is done.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Pixel Fonts/Pixel Typewriter")]
    public class PixelTypewriter : MonoBehaviour
    {
        [Serializable] public class CharEvent : UnityEvent<char> { }

        [Tooltip("Characters revealed per second.")]
        public float charactersPerSecond = 40f;
        [Tooltip("Extra wait in seconds after . ! ? and the ellipsis.")]
        public float sentencePause = 0.25f;
        [Tooltip("Extra wait in seconds after , ; and :")]
        public float commaPause = 0.08f;
        [Tooltip("Type out the text already in the component when it is enabled.")]
        public bool playOnEnable;
        [Tooltip("Keep typing while the game is paused (Time.timeScale = 0).")]
        public bool useUnscaledTime = true;
        [Tooltip("Called for every visible character as it appears (not for spaces).")]
        public CharEvent onCharacter = new CharEvent();
        [Tooltip("Called when the whole text is shown, by typing or by Skip().")]
        public UnityEvent onFinished = new UnityEvent();

        TMP_Text _text;
        float _timer;
        int _shown, _total;
        bool _typing;

        public TMP_Text Text { get { if (_text == null) _text = GetComponent<TMP_Text>(); return _text; } }

        /// <summary>True while characters are still appearing.</summary>
        public bool IsTyping { get { return _typing; } }

        /// <summary>0 to 1: how much of the text is shown.</summary>
        public float Progress { get { return _typing ? (_total > 0 ? (float)_shown / _total : 1f) : 1f; } }

        void OnEnable()
        {
            if (playOnEnable) Restart();
        }

        /// <summary>Sets the text and types it out from the start.</summary>
        public void Play(string text)
        {
            Text.text = text;
            Restart();
        }

        /// <summary>Types the current text again from the start.</summary>
        public void Restart()
        {
            var t = Text;
            t.maxVisibleCharacters = 0;
            t.ForceMeshUpdate();
            _total = t.textInfo.characterCount;
            _shown = 0;
            _timer = 0f;
            _typing = true;
            if (_total == 0) Finish();
        }

        /// <summary>Shows the whole text at once.</summary>
        public void Skip()
        {
            if (!_typing) return;
            _shown = _total;
            Finish();
        }

        /// <summary>
        /// For a "next" button: if the text is still typing, shows all of it and returns true.
        /// If it was already finished, returns false (so the caller moves on to the next line).
        /// </summary>
        public bool SkipOrDone()
        {
            if (!_typing) return false;
            Skip();
            return true;
        }

        void Finish()
        {
            _typing = false;
            Text.maxVisibleCharacters = 99999;
            onFinished.Invoke();
        }

        void Update()
        {
            if (!_typing) return;
            _timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float step = 1f / Mathf.Max(1f, charactersPerSecond);
            var info = Text.textInfo;
            while (_typing && _timer >= step)
            {
                _timer -= step;
                char c = _shown < info.characterCount ? info.characterInfo[_shown].character : ' ';
                _shown++;
                Text.maxVisibleCharacters = _shown;
                if (!char.IsWhiteSpace(c)) onCharacter.Invoke(c);
                if (_shown >= _total)
                {
                    Finish();
                    break;
                }
                char next = info.characterInfo[_shown].character;
                if (!char.IsWhiteSpace(next)) continue;  // "3.99" or "...!" do not pause mid-word
                if (c == '.' || c == '!' || c == '?' || c == '…' || c == '。') _timer -= sentencePause;
                else if (c == ',' || c == ';' || c == ':') _timer -= commaPause;
            }
        }
    }
}
