PIXEL FONTS
===========
Four pixel fonts for games, with 52 game icons you type like letters (hearts, coins, keys, gamepad
buttons and more). Every letter sits on a whole-pixel grid, so text stays sharp at its base size and
at every whole multiple of it. TrueType fonts for any engine or app, AngelCode BMFont bitmap fonts,
and a Unity package with ready-made TextMeshPro font assets. Free for personal and commercial use.

FONTS
  Patty Pixel Regular   body text, dialogue, menus          cap height 7 px, x-height 5, line 12 px
  Patty Pixel Bold      headings, buttons, emphasis          same size as Regular, 2-px strokes
  Pickle Pixel          small text for HUDs, labels, tooltips cap height 5 px, x-height 4, line 10 px
  Bun Pixel             big chunky capitals for titles,      cap height 10 px, line 16 px
                        scores and banners                   (lowercase is typed as capitals)

  Patty Pixel Regular and Bold share one family name ("Patty Pixel"), so a bold button in apps and
  engines that pick bold automatically (CSS font-weight, <b> tags) uses the real bold font.

SIZES
  Each font is drawn for one size and its whole multiples. Use exactly these sizes:
    Patty Pixel (Regular and Bold)   12, 24, 36, 48 ... px
    Pickle Pixel                      10, 20, 30, 40 ... px
    Bun Pixel                         16, 32, 48, 64 ... px
  Sizes in between look uneven or blurry. If your game draws at a low resolution and scales the
  screen up (for example 320x180 scaled 4x), use the base size and let the scaling do the rest.

CHARACTERS
  Every font: all of ASCII, Latin-1, Latin Extended-A, Romanian Ș ș Ț ț, and the Windows-1252
  punctuation (curly quotes, dashes, ellipsis, €, ™, bullets, ‰). Accented letters were built from
  each font's own accents, so they match the letters they sit on.
  That covers English, French, German, Spanish, Portuguese, Italian, Dutch, Danish, Norwegian,
  Swedish, Icelandic, Finnish, Estonian, Latvian, Lithuanian, Polish, Czech, Slovak, Hungarian,
  Romanian, Turkish, Croatian, Slovenian, Bosnian, Serbian (Latin), Albanian, Maltese, Catalan,
  Basque, Galician, Irish, Afrikaans, Esperanto, and other languages written in the basic Latin
  alphabet (Indonesian, Malay, Swahili, Tagalog ...).
  Not included: Greek, Cyrillic, Vietnamese, Chinese, Japanese, Korean.
  Bun Pixel has capitals only; lowercase letters (also ä, ñ, ś ...) show as their capitals.
  The Specimens folder has a chart of every character in every font.

ICONS
  Every font has all 52 icons. They are drawn to sit on the line with the text, so "HP ♥♥♡" or
  "x12 (coin)" just works. Each font has icons sized for it: 7 px in Patty Pixel, 5 px in Pickle
  Pixel, and 10 px with chunky 2-px pixels in Bun Pixel. The first 32 are standard Unicode symbols
  (type or paste them); the last 20 use Private Use Area codes that only these fonts draw, so type
  them with their code.

    ♥ U+2665 Heart          ▲ U+25B2 TriangleUp      ♪ U+266A Note          ⚑ U+2691 Flag
    ♡ U+2661 HeartEmpty     ▼ U+25BC TriangleDown    ♫ U+266B Notes         ⌛ U+231B Hourglass
    ★ U+2605 Star           ◀ U+25C0 TriangleLeft    ☠ U+2620 Skull         ⚙ U+2699 Gear
    ♦ U+2666 Diamond        ▶ U+25B6 TriangleRight   ⚔ U+2694 Swords        ☺ U+263A Smiley
    ♠ U+2660 Spade          ← U+2190 ArrowLeft       ⚡ U+26A1 Lightning
    ♣ U+2663 Club           ↑ U+2191 ArrowUp         ☀ U+2600 Sun
    ● U+25CF CircleFilled   → U+2192 ArrowRight      ☾ U+263E Moon
    ○ U+25CB CircleEmpty    ↓ U+2193 ArrowDown       ❄ U+2744 Snowflake
    ■ U+25A0 SquareFilled   ✓ U+2713 Check
    □ U+25A1 SquareEmpty    ✗ U+2717 Cross

    U+E000 Coin      U+E005 Gem       U+E00A Lock      U+E00F Pointer (mouse arrow)
    U+E001 Key       U+E006 Chest     U+E00B Mail      U+E010 ButtonA   (also Ⓐ U+24B6)
    U+E002 Potion    U+E007 Bomb      U+E00C Fire      U+E011 ButtonB   (also Ⓑ U+24B7)
    U+E003 Sword     U+E008 Apple     U+E00D Drop      U+E012 ButtonX   (also Ⓧ U+24CD)
    U+E004 Shield    U+E009 Clock     U+E00E HeartHalf U+E013 ButtonY   (also Ⓨ U+24CE)

  Typing an icon by code:
    C#                  "\uE000"   or PixelFontIcons.Coin (Scripts/PixelFontIcons.cs)
    GDScript, JavaScript "\uE000"
    Lua (LÖVE)          utf8.char(0xE000)   (after local utf8 = require("utf8"))
    GameMaker (GML)     chr(0xE000)
    HTML / CSS          &#xE000;   /   content: "\E000";
  Specimens/icons.png shows every icon with its code.

FILES
  Fonts/                 the four TrueType fonts (.ttf). Install them on your computer, or load them
                         in any engine, framework or app.
  Bitmap/                AngelCode BMFont versions: a .fnt (text format) and a .png atlas per font, at
                         the base size, white on transparent. For engines that read BMFont: Godot,
                         LibGDX, LÖVE, Defold, HaxeFlixel and others. Tint them in your engine.
  Specimens/             charset_<Font>.png  every character with its code (3x)
                         sample_<Font>.png   sample text at 1x, 2x and 3x
                         icons.png           all 52 icons in the 3 sizes, with codes and C# names
                         overview.png        the four fonts side by side
  Scripts/PixelFontIcons.cs
                         C# constants for every icon, plus Hearts(value, max) for heart health bars

SHARP TEXT, IN ANY ENGINE
  1. Use the sizes listed in SIZES.
  2. Turn antialiasing / smoothing off and use point (nearest) filtering.
  3. Put text on whole pixels: round its position, and keep it unscaled or scaled by whole numbers.

  Unity        Import the .unitypackage (itch download / Asset Store); see UNITY PACKAGE below.
  Godot 4      Select a .ttf, then in the Import dock set Antialiasing = None, Hinting = None,
               Subpixel Positioning = Disabled, Reimport. Use font sizes from SIZES.
               Or drag a .fnt from Bitmap/ into a Label's font slot.
  GameMaker    Install the .ttf (right-click > Install), restart GameMaker, create a Font asset,
               pick the font, untick Anti-aliasing, and choose the size whose preview is crisp.
               Add ranges for the extra characters: 160-767 (accented letters), 8211-8482
               (quotes, dashes, €, ™), 8592-10071 (Unicode icons) and 57344-57363 (U+E000-U+E013).
  Web / CSS    @font-face { font-family: "Patty Pixel"; src: url("PattyPixel-Regular.ttf"); }
               @font-face { font-family: "Patty Pixel"; font-weight: bold;
                            src: url("PattyPixel-Bold.ttf"); }
               .ui { font-family: "Patty Pixel"; font-size: 24px; line-height: 24px;
                     -webkit-font-smoothing: none; }
  Art apps     Aseprite, Photoshop, GIMP, Krita: install the .ttf, use a size from SIZES and set
               antialiasing to None / Aliased.

UNITY PACKAGE
  Made and tested in Unity 6 with TextMeshPro (part of the Unity UI package).
  Everything is in Assets/PixelFonts:
    Fonts/         the four .ttf files, set up for legacy UI Text and TextMesh (hinted raster)
    TextMeshPro/   a TextMeshPro font asset per font: raster glyphs at the base size, point
                   filtering, every character pre-baked (static atlas, nothing made at runtime)
    Scripts/       PixelFontIcons        icon constants and Hearts(value, max)
                   PixelTypewriter       types text out letter by letter, pausing after . , ! ?
                                         Play(text), Skip(), SkipOrDone() for a "next" button,
                                         onCharacter event for blip sounds
                   PixelTextShadow       hard 1-px shadow or outline, measured in font pixels
                                         (TextMeshPro's own outline needs SDF fonts and is soft)
                   PixelCanvasScaler     scales a Canvas by whole numbers only, e.g. a 320x180
                                         design shown 4x on a 1080p screen, 6x on 4K
                   PixelFontsLegacyText  keeps legacy UI Text and TextMesh sharp by switching the
                                         fonts' runtime texture to point filtering. Runs by itself.
    Editor/        Tools > Pixel Fonts > Rebuild TextMeshPro Font Assets (after editing a .ttf, or
                   if your Unity version can't read the included assets) and Set Up Font Import
                   Settings
    Demo/          PixelFontsDemo.unity: RPG dialogue in six languages, a HUD made of icon
                   characters, keys 1 2 3 switch the font, Space / Enter / click / tap / gamepad
                   south button shows the next line. Its frame sprites come from the free Pixel UI
                   Kit by the same publisher. Works with both input systems.
    Specimens/     the character and icon charts
  The Bitmap folder (BMFont files) is in the itch.io zip only; Unity doesn't need it.

  Getting started
    1. If Unity asks, import TMP Essential Resources (or Window > TextMeshPro > Import TMP
       Essential Resources). The font assets use TextMeshPro's Mobile/Bitmap shader from there.
    2. Open Demo/PixelFontsDemo.unity and press Play.
    3. In your UI, add TextMeshPro - Text (UI), pick "PattyPixel-Regular TMP" as the Font Asset and
       set Font Size to 12 (or 24, 36 ...). For Pickle Pixel use 10, 20 ...; Bun Pixel 16, 32 ...
    4. For a pixel-art screen, add PixelCanvasScaler to the Canvas (it sets the Canvas Scaler to
       whole-number scaling) and lay out your UI at its reference resolution (320x180 by default).
    5. Legacy UI Text: drag a .ttf from Fonts/ into the Font slot and use a size from SIZES.

METRICS (for engines that ask)
                  size  ascent  descent  cap height  x-height  space  letter gap
  Patty Pixel      12     10       2         7          5        4        1
  Pickle Pixel     10      8       2         5          4        3        1
  Bun Pixel        16     14       2        10          -        6        2
  Values are pixels at the base size. Line height = size. The letter gap is built into each letter's
  advance, so leave extra character spacing at 0.

LICENSE
  Free for personal and commercial games, apps, videos and artwork. Embedding the fonts in your game
  is fine. Don't sell or redistribute the font files themselves. Full terms in LICENSE.txt.

NOTES
  Every glyph and icon was drawn as a pixel grid in plain text and turned into the TTF and BMFont
  files by Python scripts. The glyph grids, the scripts, the C# code and this documentation were made
  with AI assistance (Claude by Anthropic). No AI image generator was used. The TTF files were checked
  by rendering them with FreeType and comparing every character pixel for pixel with the source grids.
