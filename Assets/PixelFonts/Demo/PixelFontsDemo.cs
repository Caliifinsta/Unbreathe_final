using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PixelFonts.Demo
{
    /// <summary>
    /// Drives the Pixel Fonts demo scene: RPG dialogue in several languages typed out by PixelTypewriter, a HUD
    /// built from the fonts' icon characters, and keys 1, 2, 3 to switch the dialogue font.
    /// Space, Enter, click, tap or the gamepad's south button: finish the line / next line.
    /// </summary>
    public class PixelFontsDemo : MonoBehaviour
    {
        [Header("Dialogue")]
        public PixelTypewriter dialogue;
        public TMP_Text speaker;
        public RectTransform speakerTag;
        public TMP_Text nextArrow;

        [Header("Font picker (keys 1, 2, 3)")]
        public TMP_FontAsset[] dialogueFonts;
        public float[] dialogueSizes = { 12f, 12f, 10f };
        public Image[] fontCards;
        public TMP_Text[] fontCardLabels;
        public Sprite cardOn, cardOff;
        public Color labelOn = new Color32(42, 26, 8, 255), labelOff = new Color32(184, 192, 224, 255);

        [Header("HUD")]
        public TMP_Text hearts;
        public TMP_Text money;
        public TMP_Text status;

        const string Gold = "<color=#ffcc48>", Red = "<color=#f04858>", Green = "<color=#64d870>",
                     Blue = "<color=#64b4ff>", Violet = "<color=#b890ff>", End = "</color>";

        struct Line
        {
            public string name, text;
            public float hp;
            public int coins;
            public Line(string name, string text, float hp, int coins) { this.name = name; this.text = text; this.hp = hp; this.coins = coins; }
        }

        Line[] _lines;
        int _line, _font, _coins = 1250, _shownCoins = 1250, _keys = 2;
        float _hp = 3.5f, _clock = 239f, _blink;

        void Awake()
        {
            BuildLines();
        }

        void Start()
        {
            SetFont(0);
            Show(0);
            UpdateHud(0f);
        }

        void BuildLines()
        {
            string coin = Gold + PixelFontIcons.Coin + End, key = Gold + PixelFontIcons.Key + End;
            string heart = Red + PixelFontIcons.Heart + End, potion = Red + PixelFontIcons.Potion + End;
            string chest = Gold + PixelFontIcons.Chest + End, skull = PixelFontIcons.Skull;
            string a = Green + PixelFontIcons.ButtonA + End, star = Gold + PixelFontIcons.Star + End;
            _lines = new[]
            {
                new Line("Kai", "Ahoy! Bring me three " + coin + " coins and the old " + key
                                + " key, and the boat is yours. " + star, 3.5f, 1250),
                new Line("Zoé", "Ça alors ! Une île où l’on parle français, Deutsch, "
                                    + "español, polski… et même pirate " + skull + " ?", 3.5f, 1300),
                new Line("Jörg", "Größe ist nicht alles. Nimm diesen Trank " + potion
                                     + " und überquere die Brücke. Viel Glück!", 4.5f, 1300),
                new Line("Łatka", "Miau! Dziękuję za rybę " + heart + " Teraz naciśnij " + a
                                      + ", żeby skoczyć!", 5f, 1350),
                new Line("Inés", "¡Hola! ¿Buscas el cofre " + chest + "? Está detrás de la "
                                     + "cascada, junto al faro.", 5f, 1400),
                new Line("Kai", "Press 1, 2 or 3 to change the font. Rich text works too: " + Gold + "gold" + End
                                + ", " + Red + "red" + End + ", " + Blue + "blue" + End + " and <b>bold</b>!", 5f, 1500),
            };
        }

        void Show(int line)
        {
            if (_lines == null) BuildLines();
            _line = (line % _lines.Length + _lines.Length) % _lines.Length;
            var p = _lines[_line];
            if (speaker != null)
            {
                speaker.text = p.name;
                if (speakerTag != null)
                {
                    speaker.ForceMeshUpdate();
                    float w = Mathf.Ceil(speaker.preferredWidth) + 12f;
                    speakerTag.sizeDelta = new Vector2(Mathf.Round(w), speakerTag.sizeDelta.y);
                }
            }
            _hp = p.hp;
            _coins = p.coins;
            if (dialogue != null) dialogue.Play(p.text);
        }

        void SetFont(int i)
        {
            if (dialogueFonts == null || dialogueFonts.Length == 0 || dialogue == null) return;
            _font = Mathf.Clamp(i, 0, dialogueFonts.Length - 1);
            var t = dialogue.Text;
            if (dialogueFonts[_font] != null) t.font = dialogueFonts[_font];
            if (_font < dialogueSizes.Length) t.fontSize = dialogueSizes[_font];
            for (int c = 0; fontCards != null && c < fontCards.Length; c++)
            {
                if (fontCards[c] != null) fontCards[c].sprite = c == _font ? cardOn : cardOff;
                if (fontCardLabels != null && c < fontCardLabels.Length && fontCardLabels[c] != null)
                    fontCardLabels[c].color = c == _font ? labelOn : labelOff;
            }
        }

        void Update()
        {
            if (DemoInput.Next()) Next();
            for (int i = 0; i < 3; i++)
                if (DemoInput.Digit(i)) UseFont(i);

            _blink += Time.unscaledDeltaTime;
            if (nextArrow != null) nextArrow.enabled = dialogue != null && !dialogue.IsTyping && (_blink % 0.8f) < 0.5f;
            UpdateHud(Time.unscaledDeltaTime);
        }

        void UpdateHud(float dt)
        {
            _clock -= dt;
            if (_clock < 0f) _clock += 240f;
            if (_shownCoins != _coins) _shownCoins += Mathf.Clamp(_coins - _shownCoins, -5, 5);

            if (hearts != null) hearts.text = PixelFontIcons.Hearts(_hp, 5);
            if (money != null)
                money.text = Gold + PixelFontIcons.Coin + End + " " + _shownCoins.ToString("N0", CultureInfo.InvariantCulture)
                             + "  " + Gold + PixelFontIcons.Key + End + " " + _keys;
            if (status != null)
            {
                int s = Mathf.CeilToInt(_clock);
                status.text = "LV 14  " + Violet + PixelFontIcons.Hourglass + End + " " + (s / 60).ToString("00") + ":"
                              + (s % 60).ToString("00") + "  " + Gold + PixelFontIcons.Star + End + " 3";
            }
        }

        /// <summary>The same as pressing Space: finishes the line, or shows the next one.</summary>
        public void Next()
        {
            if (dialogue == null || !dialogue.SkipOrDone()) Show(_line + 1);
        }

        /// <summary>The same as pressing 1, 2 or 3 (index 0, 1 or 2).</summary>
        public void UseFont(int index)
        {
            SetFont(index);
            if (dialogue != null) dialogue.Restart();
        }

        /// <summary>Fills in the first line and the HUD without typing (used to set up the scene in the editor).</summary>
        public void Preview()
        {
            BuildLines();
            SetFont(0);
            Show(0);
            if (dialogue != null) dialogue.Skip();
            UpdateHud(0f);
            if (nextArrow != null) nextArrow.enabled = true;
        }

        public int LineIndex { get { return _line; } }
        public int LineCount { get { return _lines != null ? _lines.Length : 0; } }
        public int FontIndex { get { return _font; } }

        /// <summary>Demo keys for whichever input handling the project uses.</summary>
        static class DemoInput
        {
#if ENABLE_INPUT_SYSTEM
            public static bool Next()
            {
                var k = Keyboard.current;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame
                                  || k.numpadEnterKey.wasPressedThisFrame)) return true;
                var m = Mouse.current;
                if (m != null && m.leftButton.wasPressedThisFrame) return true;
                var g = Gamepad.current;
                if (g != null && g.buttonSouth.wasPressedThisFrame) return true;
                var t = Touchscreen.current;
                return t != null && t.primaryTouch.press.wasPressedThisFrame;
            }

            public static bool Digit(int i)
            {
                var k = Keyboard.current;
                return k != null && (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame
                                     || k[(Key)((int)Key.Numpad1 + i)].wasPressedThisFrame);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            public static bool Next()
            {
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
                       || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0)
                       || Input.GetKeyDown(KeyCode.JoystickButton0)
                       || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
            }

            public static bool Digit(int i)
            {
                return Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))
                       || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i));
            }
#else
            public static bool Next() { return false; }
            public static bool Digit(int i) { return false; }
#endif
        }
    }
}
