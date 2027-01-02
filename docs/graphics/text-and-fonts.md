# Text and fonts

[Docs](../README.md) > [Graphics](README.md) > Text and fonts

**In one line:** choose fonts, control how text fits and draw text yourself.

A font is a set of letter shapes in one style.

## Show styled text

> [!IMPORTANT]
> **Limit: packed font files are not used.** On the `Portable` backend, `TextBlock` and control text use installed family names only.

```xml
<TextBlock FontFamily="DejaVu Sans" FontSize="18" FontWeight="Bold" FontStyle="Italic"
           TextWrapping="Wrap" TextAlignment="Center"
           Text="Ready to start" />
```

`TextBlock` is the element for read-only text. See [TextBlock](../controls/text-block.md).

![The word Typing on its baseline. Ascent is the height from the baseline up to the ascent line, and descent is the depth down to the descent line.](../images/graphics/font-baseline-ascent-descent.jpg)

| Property | What it sets |
| --- | --- |
| `FontFamily` | The family name, such as `DejaVu Sans`. |
| `FontSize` | The size in device-independent units. |
| `FontWeight` | How thick the strokes are: `Light`, `Normal`, `SemiBold`, `Bold`. |
| `FontStyle` | `Normal`, `Italic` or `Oblique` (slanted). |
| `FontStretch` | How wide the letters are. Set it in C#. |
| `TextDecorations` | `Underline`, `Strikethrough`, `OverLine` or `Baseline`. |

## Mix styles in one block

```xml
<TextBlock TextWrapping="Wrap">
  Save <Bold>before</Bold> you <Italic>close</Italic>.<LineBreak />
  <Run Foreground="Crimson" Text="This cannot be undone." />
</TextBlock>
```

The [`Run`](../documents/flow-documents.md) element gives its own text a different color.

## Wrap and trim long text

Wrapping moves words to the next line. Trimming cuts text that does not fit and shows an ellipsis (`...`). Set `TextTrimming` in C#.

```csharp
using System.Windows;

title.TextWrapping = TextWrapping.NoWrap;
title.TextTrimming = TextTrimming.CharacterEllipsis;
```

| Value | Result |
| --- | --- |
| `TextWrapping.NoWrap` | One line. |
| `TextWrapping.Wrap` | Breaks between words, and inside a word that is too long. |
| `TextWrapping.WrapWithOverflow` | Breaks between words only. A long word can stick out. |
| `TextTrimming.CharacterEllipsis` | Cuts after any character. |
| `TextTrimming.WordEllipsis` | Cuts after a whole word. |

`title.LineHeight = 24;` sets the height of each line.

## Choose a font in C#

```csharp
using System.Windows;
using System.Windows.Media;

title.FontFamily = new FontFamily("Liberation Serif");
title.FontWeight = FontWeights.SemiBold;
title.FontStretch = FontStretches.Condensed;

var face = new Typeface(title.FontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
```

A `Typeface` is one family with one style, weight and stretch. `Fonts.SystemFontFamilies` lists the installed families.

`Fonts.GetTypefaces` and `FontFamily.GetTypefaces` include simulated styles. A single regular file offers regular, oblique, bold and bold oblique in that order. A bold italic file offers only its physical face. When two files in an explicit folder or application package contain the same regular face, the picker lists one family and four styles for each file. Use `Typeface.TryGetGlyphTypeface` to check the selected file and `GlyphTypeface.StyleSimulations` to see which traits are simulated. An oblique request can use a slanted version of an upright face even when the family includes a physical italic face.

On Windows, `Fonts.SystemFontFamilies` and `Fonts.SystemTypefaces` follow DirectWrite order. This preserves named variable font instances and the order of simulated styles. RPF uses the local file and face selected for each simulation.

On Linux and macOS, and on Windows when DirectWrite is unavailable, the installed family list reads `.ttf`, `.otf`, `.ttc`, `.otc` and `.compositefont` files. It skips other types, such as `.woff`. It searches these folders and their subfolders.

| System | Folders |
| --- | --- |
| Windows | The Windows fonts folder and your user fonts folder. These folders also supply composite fonts when DirectWrite is available. |
| Linux | `/usr/share/fonts`, `/usr/local/share/fonts`, `~/.fonts`, `~/.local/share/fonts` and the `XDG` data folders. |
| macOS | `/System/Library/Fonts`, `/Library/Fonts` and `~/Library/Fonts`. RPF also finds fonts in the last folder that macOS has not activated. |

## Know how fonts are found

On Windows and macOS, RPF asks the operating system for the family. It uses Arial when the family is missing.

On Linux, RPF looks in this order:

1. The file named by an `RPF_FONT_PATH` variable.
2. The installed family with that exact name. RPF uses Fontconfig, the Linux font lookup library.
3. A DejaVu or Liberation font of a similar kind: sans serif, serif or monospace.

`Segoe UI` is the usual WPF default and is not installed on Linux. Text then uses the similar font from step 3.

> [!WARNING]
> **Watch out: a Linux machine can lack fonts.** Install DejaVu or Liberation fonts on every Linux machine. Without them, drawing text can throw `InvalidOperationException`. See [Set up Linux](../getting-started/linux-setup.md).

A character that the font lacks comes from another installed font. Install Noto CJK fonts for Chinese, Japanese and Korean, and Noto Color Emoji for emoji.

### Force a font file

These environment variables name a font file.

> [!WARNING]
> **Watch out: one file replaces every family.** Each variable overrides all font families for its style.

| Variable | Used for |
| --- | --- |
| `RPF_FONT_PATH` | Regular text. |
| `RPF_FONT_BOLD_PATH` | Bold text. |
| `RPF_FONT_ITALIC_PATH` | Italic text. |
| `RPF_FONT_BOLD_ITALIC_PATH` | Bold italic text. |

They suit a kiosk or a container with a fixed set of fonts.

```sh
RPF_FONT_PATH=/opt/fonts/Body-Regular.ttf ./MyApp
```

## Turn on font features

Many fonts hold extra forms, such as small capitals. The `Typography` attached properties turn them on.

```csharp
using System.Windows;
using System.Windows.Documents;

Typography.SetCapitals(title, FontCapitals.SmallCaps);
Typography.SetNumeralAlignment(total, FontNumeralAlignment.Tabular);   // digits line up
Typography.SetStandardLigatures(code, false);                          // keep "fi" as two letters
```

The result depends on the features in the font.

## Change how text is rendered

`TextOptions` holds attached properties for edges and spacing. Elements inside inherit them.

```csharp
using System.Windows.Media;

TextOptions.SetTextRenderingMode(panel, TextRenderingMode.Grayscale);
TextOptions.SetTextHintingMode(panel, TextHintingMode.Animated);   // smooth moving text
TextOptions.SetTextFormattingMode(panel, TextFormattingMode.Display);
```

| Property | Values |
| --- | --- |
| `TextRenderingMode` | `Auto`, `Aliased`, `Grayscale`, `ClearType`. |
| `TextHintingMode` | `Auto`, `Fixed`, `Animated`. |
| `TextFormattingMode` | `Ideal`, `Display` (whole pixel letter spacing). |

## Draw text yourself

Use `TextBlock` for normal text. It handles layout, styles and accessibility for you. Use `FormattedText` only inside your own drawing, such as a chart label.

`FormattedText` is a measured block of text that you draw with a [drawing context](drawings-and-visuals.md).

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Media;

protected override void OnRender(DrawingContext drawingContext)
{
    var text = new FormattedText(
        "Score: 120",
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface("DejaVu Sans"),
        24,
        Brushes.Black,
        VisualTreeHelper.GetDpi(this).PixelsPerDip)
    {
        MaxTextWidth = 200,
        Trimming = TextTrimming.CharacterEllipsis,
    };
    text.SetFontWeight(FontWeights.Bold, 0, 6);

    drawingContext.DrawText(text, new Point(10, 10));
}
```

`Width` and `Height` give the size of the laid out text. `BuildGeometry` returns the outlines of the letters, so you can fill them with any brush.

When you draw `FormattedText`, a default tab appears in the drawing as a space glyph whose advance reaches the next tab stop. Custom tab stops can supply their own leaders. Leading spaces can share a glyph run with the rest of a simple line while remaining separately indexed for editing.

## Observe text properties reactively

This example writes each new font size to the console.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = title.ObserveFontSize()
    .Subscribe(static size => Console.WriteLine(size));

// Later, when the view closes:
subscription.Dispose();
```

## Advanced: glyphs and line formatting

These are low-level tools for building document viewers and text editors. Most applications never need them.

> [!TIP]
> **Try the higher-level text types first.** Use `TextBlock`, `FormattedText` or a [flow document](../documents/flow-documents.md).

A glyph is one drawn shape in a font. A letter can use one glyph or several.

| Type | Use it to |
| --- | --- |
| `GlyphTypeface` | Read one font file: its glyph numbers, widths and outlines. |
| `GlyphRun` | Draw a row of glyphs at exact positions. |
| `TextFormatter` | Break your own styled text into lines. Use it for editors and custom layout. |

```csharp
var font = new GlyphTypeface(new Uri("file:///usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf"));
ushort glyph = font.CharacterToGlyphMap['A'];
Geometry outline = font.GetGlyphOutline(glyph, 48, 48);
```

The path to a font file differs between machines. If a TrueType face lacks the glyph data table (`glyf`) or its location index (`loca`), you can still read its advances. `GetGlyphOutline` returns an empty path.

To select a variable font by family, choose the family, style, weight and stretch with `Typeface` and call `TryGetGlyphTypeface`. For a font file, enumerate `Fonts.GetTypefaces` and choose the named face you want. RPF rounds TrueType points to design units before attaching components and computing advances. This keeps composite outlines and side bearings aligned with DirectWrite.

RPF also supports opening a named instance directly. In the numeric URI fragment, the low 16 bits specify the zero-based collection index and the high 16 bits specify the one-based named instance. For example, `#65536` requests the first named instance of face zero. This RPF extension preserves fractional TrueType outlines. WPF interprets the entire fragment as a face index. If the named instance is unavailable, RPF also checks the entire index and reports an out-of-range value as `faceIndex`.

For `TextFormatter`, derive from `TextSource` to supply runs of text. Call `TextFormatter.Create()`, then call `FormatLine` for each line. Dispose each `TextLine` after you draw it.

## Limits

These apply to the `Portable` backend.

- `FontFamily` takes one name. A comma-separated list of fallbacks is not tried in order.
- Line breaks, letter positions and glyph outlines can differ slightly from Windows. `GlyphRun.BuildGeometry` preserves cubic curves for simple convex outlines. Complex contours can be flattened, and simulated bold outlines can differ from WPF.
- The portable XAML compiler does not accept `TextTrimming`, `FontStretch`, `LineHeight`, `Typography` or `TextOptions` in XAML. Set them in C#.

## Go deeper

### How it works

RPF turns text into pixels in this order:

1. [`FormattedText`](../reference/system-windows-media.md) and `TextFormatter` find the right-to-left parts with RPF's own Unicode bidirectional algorithm.
2. `SkiaFontProvider` picks a typeface for the request.
3. HarfBuzz turns each run of characters into glyphs and positions.
4. Skia draws the glyphs.

When the chosen font lacks a character, RPF splits the run at grapheme boundaries. A grapheme is one visible character, which can be several code points. Each part uses the first font that covers it. Linux asks Fontconfig. Windows and macOS ask the Skia font manager, using the language of the text.

On Linux, if Fontconfig finds no fallback, RPF also tries the Noto CJK and Noto Color Emoji files.

A family name that the system lacks is handled in two ways:

| System | Result |
| --- | --- |
| Windows, macOS | Arial. |
| Linux | A DejaVu or Liberation face. The kind follows the name: monospace for `Mono`, `Consolas` or `Courier`; serif for `Serif`, `Times` or `Georgia`; otherwise sans. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Linux with no DejaVu or Liberation font | `InvalidOperationException` naming the `RPF_FONT_PATH` variable to set. |
| A `RPF_FONT_*_PATH` file that cannot be read | `InvalidOperationException`. |
| No face at all on Windows or macOS | `InvalidOperationException`. |
| A weight of 600 or more | Treated as bold. |
| `FontStyle.Oblique` | Treated as italic. |

### Performance

| Cache | Limit |
| --- | --- |
| Requested faces | 32 |
| Fallback faces | 32 |
| Laid-out strings | 128 entries, for text up to 128 characters |
| Shaped runs | 256 entries or 512 KiB, for text up to 256 characters |

Short text that repeats is shaped once. Long strings are shaped again each time.

Font files are found in the folders listed above.

### Extend or replace it

- Set `RPF_FONT_PATH`, `RPF_FONT_BOLD_PATH`, `RPF_FONT_ITALIC_PATH` or `RPF_FONT_BOLD_ITALIC_PATH` to fix the files.
- Add a `.compositefont` file to a searched folder to map characters to families.

### Differences from WPF

- RPF shapes text with HarfBuzz and draws it with Skia, not DirectWrite.
- A comma-separated `FontFamily` list is not tried in order.
- Font files packed in the application are not used by `TextBlock` or controls.

### Source

- `src/RPF.Wpf.Skia/SkiaFontProvider.cs`
- `src/RPF.Wpf.Skia/SkiaTextLayout.cs`
- `src/RPF.Wpf.Skia/SkiaShapingCache.cs`
- `src/RPF.Wpf.Skia/LinuxFontConfig.cs`
- `src/RPF.PresentationCore/TextFormatting/BidiParagraph.cs`
- `src/RPF.PresentationCore/Media/SystemFontCatalog.cs`

## See also

- [TextBlock](../controls/text-block.md)
- [Flow documents](../documents/flow-documents.md)
- [Text input and input methods](../platform/text-input-and-ime.md)
