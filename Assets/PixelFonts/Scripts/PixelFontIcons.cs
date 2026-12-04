namespace PixelFonts
{
    /// <summary>
    /// The game icons built into every Pixel Fonts font (Patty Pixel, Pickle Pixel, Bun Pixel).
    /// Put them in any string drawn with one of the fonts:  hpText.text = "HP " + PixelFontIcons.Heart + " 3";
    /// The first group are standard Unicode symbols, so they can also be typed or pasted directly.
    /// The second group are Private Use Area characters (U+E000-U+E013) that only these fonts draw.
    /// Plain C#, no Unity dependency: works with TextMeshPro, legacy UI Text, or any C# engine.
    /// </summary>
    public static class PixelFontIcons
    {
        // ---- Unicode symbols ----
        public const string Heart = "♥";          // ♥
        public const string HeartEmpty = "♡";     // ♡
        public const string Star = "★";           // ★
        public const string Diamond = "♦";        // ♦
        public const string Spade = "♠";          // ♠
        public const string Club = "♣";           // ♣
        public const string CircleFilled = "●";   // ●
        public const string CircleEmpty = "○";    // ○
        public const string SquareFilled = "■";   // ■
        public const string SquareEmpty = "□";    // □
        public const string TriangleUp = "▲";     // ▲
        public const string TriangleDown = "▼";   // ▼
        public const string TriangleLeft = "◀";   // ◀
        public const string TriangleRight = "▶";  // ▶
        public const string ArrowLeft = "←";      // ←
        public const string ArrowUp = "↑";        // ↑
        public const string ArrowRight = "→";     // →
        public const string ArrowDown = "↓";      // ↓
        public const string Check = "✓";          // ✓
        public const string Cross = "✗";          // ✗
        public const string Note = "♪";           // ♪
        public const string Notes = "♫";          // ♫
        public const string Skull = "☠";          // ☠
        public const string Swords = "⚔";         // ⚔
        public const string Lightning = "⚡";      // ⚡
        public const string Sun = "☀";            // ☀
        public const string Moon = "☾";           // ☾
        public const string Snowflake = "❄";      // ❄
        public const string Flag = "⚑";           // ⚑
        public const string Hourglass = "⌛";      // ⌛
        public const string Gear = "⚙";           // ⚙
        public const string Smiley = "☺";         // ☺

        // ---- Private Use Area game icons (only these fonts draw them) ----
        public const string Coin = "\uE000";
        public const string Key = "\uE001";
        public const string Potion = "\uE002";
        public const string Sword = "\uE003";
        public const string Shield = "\uE004";
        public const string Gem = "\uE005";
        public const string Chest = "\uE006";
        public const string Bomb = "\uE007";
        public const string Apple = "\uE008";
        public const string Clock = "\uE009";
        public const string Lock = "\uE00A";
        public const string Mail = "\uE00B";
        public const string Fire = "\uE00C";
        public const string Drop = "\uE00D";
        public const string HeartHalf = "\uE00E";
        public const string Pointer = "\uE00F";
        public const string ButtonA = "\uE010";        // also typed as Ⓐ (U+24B6)
        public const string ButtonB = "\uE011";        // also typed as Ⓑ (U+24B7)
        public const string ButtonX = "\uE012";        // also typed as Ⓧ (U+24CD)
        public const string ButtonY = "\uE013";        // also typed as Ⓨ (U+24CE)

        /// <summary>Every icon in code-point order, with its name (handy for pickers and debug menus).</summary>
        public static readonly (string name, string icon)[] All =
        {
            ("Heart", Heart), ("HeartEmpty", HeartEmpty), ("Star", Star), ("Diamond", Diamond),
            ("Spade", Spade), ("Club", Club), ("CircleFilled", CircleFilled), ("CircleEmpty", CircleEmpty),
            ("SquareFilled", SquareFilled), ("SquareEmpty", SquareEmpty), ("TriangleUp", TriangleUp),
            ("TriangleDown", TriangleDown), ("TriangleLeft", TriangleLeft), ("TriangleRight", TriangleRight),
            ("ArrowLeft", ArrowLeft), ("ArrowUp", ArrowUp), ("ArrowRight", ArrowRight), ("ArrowDown", ArrowDown),
            ("Check", Check), ("Cross", Cross), ("Note", Note), ("Notes", Notes), ("Skull", Skull),
            ("Swords", Swords), ("Lightning", Lightning), ("Sun", Sun), ("Moon", Moon), ("Snowflake", Snowflake),
            ("Flag", Flag), ("Hourglass", Hourglass), ("Gear", Gear), ("Smiley", Smiley),
            ("Coin", Coin), ("Key", Key), ("Potion", Potion), ("Sword", Sword), ("Shield", Shield), ("Gem", Gem),
            ("Chest", Chest), ("Bomb", Bomb), ("Apple", Apple), ("Clock", Clock), ("Lock", Lock), ("Mail", Mail),
            ("Fire", Fire), ("Drop", Drop), ("HeartHalf", HeartHalf), ("Pointer", Pointer),
            ("ButtonA", ButtonA), ("ButtonB", ButtonB), ("ButtonX", ButtonX), ("ButtonY", ButtonY),
        };

        /// <summary>A row of hearts for health bars, e.g. Hearts(2.5f, 4) gives ♥♥(half)♡.</summary>
        public static string Hearts(float value, int max)
        {
            var sb = new System.Text.StringBuilder(max);
            for (int i = 0; i < max; i++)
            {
                float left = value - i;
                sb.Append(left >= 1f ? Heart : left >= 0.5f ? HeartHalf : HeartEmpty);
            }
            return sb.ToString();
        }
    }
}
