# RPF.Media and RPF.Text

[Docs](../README.md) > [API reference](README.md) > RPF.Media and RPF.Text

`RPF.Media` and `RPF.Text` are RPF additions. WPF has no such namespaces. `RPF.Media` connects the player and the text engine to platform code. `RPF.Text` lets you supply language files for hyphenation and spell checking.

Most applications use `RPF.Text` only, or neither. To play video, use `MediaPlayer` or `MediaElement`. See [Media playback](../graphics/media-playback.md). Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

These types belong to the `Portable` backend.

## RPF.Text: language files

Hyphenation splits a long word with a hyphen at the end of a line. A dictionary is a word list that spell checking uses.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HyphenationPatterns` | static class | Supplies the rules for where words can split. | `Register`, `Unregister`, `Clear` |
| `SpellCheckDictionaries` | static class | Supplies Hunspell spelling dictionaries. Hunspell is a common dictionary file format. | `Register`, `Unregister`, `AddSearchDirectory`, `Clear` |

`SpellCheckDictionaries` comes from `RPF.PresentationFramework`. See [Spell check](../documents/spell-check.md).

RPF ships no hyphenation patterns. Register a pattern file in the TeX hyphenation format for each language. Then set `IsHyphenationEnabled` on your text.

```csharp
using System.Globalization;
using System.IO;
using RPF.Text;

await using var patterns = File.OpenRead("hyph-en-us.tex");
HyphenationPatterns.Register(new CultureInfo("en-US"), patterns);

article.IsHyphenationEnabled = true;   // article is a TextBlock
article.TextWrapping = System.Windows.TextWrapping.Wrap;
```

<details>
<summary><code>HyphenationPatterns</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Register` | method | `static void Register(CultureInfo culture, Stream patterns)`<br>`static void Register(CultureInfo culture, Stream patterns, int minimumLeft, int minimumRight)` | Adds patterns for a language. `Register` throws `ArgumentOutOfRangeException` when a minimum is below 1. |

</details>

> [!WARNING]
> **Watch out: no patterns, no hyphens.** `IsHyphenationEnabled` alone does nothing on Linux, Windows or macOS with this backend. Register patterns first.

> [!NOTE]
> **Pattern files have their own licenses.** Check the license before you ship one.

## RPF.Media: media playback providers

A provider is the code that decodes a media file and plays its sound. A session is one opened file. The `RPF.Media` package supplies an FFmpeg provider, and the SDK registers it for you. FFmpeg is a library that decodes audio and video.

You need these types only to write your own provider.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MediaServices` | static class | Holds the provider that new players use. | `Provider`, `CompareExchangeProvider` |
| `IMediaProvider` | interface | Opens media. | `OpenAsync` |
| `IMediaSession` | interface | Controls one opened source. | `Metadata`, `TryCommand`, `ReadEventsAsync`, `TryAcquireFrame`, `Cancel`, `InitialSnapshot` (`MediaSnapshot`, the state right after opening) |
| `IMediaFrameLease` | interface | Holds one video frame in memory until you dispose it. | `Descriptor`, `PixelAddress`, `Retain` |
| `MediaOpenRequest` | record | Lists what to open and the starting settings. | `Source`, `Transport`, `Mix`, `SpeedRatio`, `Budget`, `SourceGeneration` (`ulong`, counts how many sources were opened), `ScrubbingEnabled` (`bool`) |
| `MediaResourceBudget` | record | Limits memory and queue sizes. | `VideoBytes`, `AudioBuffer`, `Default`, `ControlCapacity` and `EventCapacity` (`int`, queue lengths, default 32), `Validate` (throws `ArgumentOutOfRangeException` for a value of 0 or less). `VideoBytes` defaults to 100,000,000 and `AudioBuffer` to 250 ms |
| `MediaMix` | record struct | Sets the sound levels. | `Volume`, `Balance`, `IsMuted`, `Default`, `Validate` (throws `ArgumentOutOfRangeException` for a level out of range). `Volume` defaults to 0.5 |
| `MediaMetadata` | record | Describes the opened file. | `Duration`, `VideoWidth`, `VideoHeight`, `HasAudio`, `HasVideo`, `CanSeek`, `CanPause` (`bool`), `Empty` (nothing open), `Validate` (throws `InvalidDataException` for values that do not agree) |
| `MediaFrameDescriptor` | record struct | Describes the layout of one frame. | `Width`, `Height`, `RowBytes`, `PresentationTime`, `SourceGeneration` and `Sequence` (`ulong`, which source and frame), `ByteLength` (`long`), `Validate(long maximumBytes)` (throws `InvalidDataException` for a bad or too large frame) |
| `MediaCommand` | record struct | Asks a session to do one thing. | `Kind`, `Position`, `Transport`, `Mix`, `SpeedRatio`, `SourceGeneration`, `Serial` (`ulong`, the number of the command), `ScrubbingEnabled` (`bool`) |
| `MediaCommandKind` | enum | Says which thing. | Values: `Transport`, `Seek`, `Mix`, `Rate`, `Scrubbing` |
| `MediaCommandResult` | enum | Answers whether a session took the command. | Values: `Accepted`, `Busy`, `Unsupported`, `Stale` |
| `MediaTransport` | enum | Says what playback should do. | Values: `Pause`, `Play`, `Stop` |
| `MediaEvent` | record | Reports something that happened. | `Kind`, `Snapshot`, `Error`, `ScriptCommandType`, `ScriptCommandParameter` (`string?`) |
| `MediaEventKind` | enum | Says what happened. | Values: `State`, `FrameAvailable`, `Ended`, `Failed`, `ScriptCommand` |
| `MediaSnapshot` | record | Reports the player state at one moment. | `State`, `Position`, `IsBuffering`, `BufferingProgress`, `SourceGeneration`, `AcknowledgedSerial` (`ulong`, the last command handled), `Traversal` (`ulong`, counts passes through the media), `DownloadProgress` (`double?`), `Validate` (throws `InvalidDataException` for values out of range) |
| `MediaPlaybackState` | enum | Names the state. | Values: `Closed`, `Opening`, `Paused`, `Playing`, `Stopped`, `Ended`, `Failed` |

> [!NOTE]
> **Video frames use 8-bit RGBA.** A provider sends the top row first, with alpha not premultiplied.

> [!WARNING]
> **Watch out: opening without a provider.** The open fails with `NotSupportedException`, which arrives through `MediaFailed`. Keep the media package, or register your own provider.

## RPF.Media: text shaping

Shaping turns characters into the glyphs that a font draws. A glyph is one drawn shape in a font. The SDK registers RPF's Skia text engine, which implements these. You need them only to replace it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ITextRunShaper` | interface | Measures and shapes a run with a direction and font features. | `Measure`, `Shape` |
| `ITextGlyphProvider` | interface | Gives the glyphs and outlines that the renderer draws. | `ShapeGlyphs`, `BuildOutline` |
| `ITextBaselineProvider` | interface | Gives the distance from the top of a line to its baseline. The baseline is the line letters sit on. | `MeasureBaseline` |
| `ITextDecorationMetricsProvider` | interface | Gives underline and strikethrough positions. | `MeasureDecorationMetrics` |
| `TextShapingOptions` | record struct | Sets how to shape a run. | `IsRightToLeft`, `Features`, `Language`, `DisplayPixelsPerDip`, `IsDefault` (`bool`, nothing is set) |
| `TextDecorationMetrics` | record struct | Holds the underline and strikethrough numbers. | `UnderlinePosition`, `UnderlineThickness`, `StrikethroughPosition`, `StrikethroughThickness` |
| `ShapedText` | record | Holds the shaped result of a text. | `Baseline`, `Runs` |
| `ShapedTextRun` | record | Holds the glyphs of one font and direction. | `GlyphIndices`, `Advances`, `Clusters`, `FontFile`, `Width`, `Start`, `Length`, `FamilyName`, `Weight`, `Style`, `Simulations`, `X`, `VerticalOffsets`, `FaceIndex` (the face inside a font collection) |

The related measuring interfaces and `TextServices` are in [System.Windows.Media](system-windows-media.md#host-services).

## See also

- [Media playback](../graphics/media-playback.md)
- [Text and fonts](../graphics/text-and-fonts.md)
- [Spell check](../documents/spell-check.md)
- [System.Windows.Media](system-windows-media.md)
