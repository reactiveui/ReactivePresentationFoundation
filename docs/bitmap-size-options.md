# Bitmap size options

`System.Windows.Media.Imaging.BitmapSizeOptions` describes requested bitmap dimensions or a rotation. Create an instance with a static factory and read its four properties; there is no public constructor or property setter.

```csharp
using System.Windows.Media.Imaging;

BitmapSizeOptions thumbnail = BitmapSizeOptions.FromWidth(320);
Console.WriteLine(thumbnail.PixelWidth);           // 320
Console.WriteLine(thumbnail.PixelHeight);          // 0 (unspecified)
Console.WriteLine(thumbnail.PreservesAspectRatio); // True

BitmapSizeOptions exactSize = BitmapSizeOptions.FromWidthAndHeight(320, 180);
BitmapSizeOptions rotated = BitmapSizeOptions.FromRotation(Rotation.Rotate90);
```

| Factory | Width | Height | Preserves aspect ratio | Rotation |
| --- | --- | --- | --- | --- |
| `FromEmptyOptions()` | 0 | 0 | `true` | `Rotate0` |
| `FromWidth(width)` | width | 0 | `true` | `Rotate0` |
| `FromHeight(height)` | 0 | height | `true` | `Rotate0` |
| `FromWidthAndHeight(width, height)` | width | height | `false` | `Rotate0` |
| `FromRotation(rotation)` | 0 | 0 | `true` | supplied rotation |

Dimensions must be greater than zero. Invalid dimensions throw `ArgumentOutOfRangeException`; when both dimensions are invalid, width is checked first. Rotation accepts `Rotate0`, `Rotate90`, `Rotate180`, and `Rotate270`; other enum values throw `ArgumentException` with parameter name `rotation`. Rotation messages have neutral and thirteen satellite resources selected through `CurrentUICulture`; see [converter localization](converter-localization.md) for expanded source coverage. The older native Windows capture covers French and Turkish only.

These are options values. Constructing one does not decode, resize, rotate, or render an image. The factories do not combine a size and rotation, and this addition does not establish support for every WPF imaging consumer.

## Validation boundary

The 22 October follow-up adds four Linux edge-case tests without changing the implementation. They check factory independence, integer limits, dimension exception details and validation order, ordinal rotation values versus degree numbers, and constructor/property visibility. The existing implementation already provides this API; this follow-up adds no new public types. See `BitmapSizeOptionsTests` and the [text/imaging validation dossier](validation/text-imaging-parity-2026-10-22/README.md) for the later receipts.

The selected .NET 10 product has exact declared public/protected metadata agreement with the official reference, including effective nullability. Five focused tests pass on .NET 10.0.13. The genuine Windows corpus matches all five availability cases exactly and all 304 behavior cases under one explicit platform projection: CRLF becomes LF only in CoreLib `ArgumentOutOfRangeException` messages. Raw comparison fails on those newlines; other fields, exception sources, and localized rotation messages remain exact.

This is bounded cross-platform evidence for this API, not a claim that RPF ran on Windows or that all 304 rows are raw exact. The historical thirteen-row HOLD gate cannot be unconditionally closed as raw behavior parity. See the [retained implementation evidence](validation/bitmap-size-options-2026-10-17/README.md) and [independently reviewed Windows capture](windows-bitmap-capture.md).
