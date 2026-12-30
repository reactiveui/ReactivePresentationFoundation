# Images and bitmaps

[Docs](../README.md) > [Graphics](README.md) > Images and bitmaps

**In one line:** show pictures in your app, create your own and save them to files.

A bitmap is a picture stored as a grid of pixels.

## Show a picture

Add the file to your project as a [resource file](../fundamentals/resources.md).

```xml
<ItemGroup>
  <EmbeddedResource Include="Assets/photo.png" />
</ItemGroup>
```

> [!WARNING]
> **Watch out: the item name differs between backends.** On `Portable`, use `EmbeddedResource`, or copy the file beside the app with `<None Update="Assets/photo.png" CopyToOutputDirectory="PreserveNewest" />`. On `WindowsWpf`, use WPF's `<Resource Include="Assets/photo.png" />`. The `Portable` build does not read `Resource` items.

Then point an `Image` element at it.

```xml
<Image Source="Assets/photo.png" Width="200" Stretch="Uniform" />
```

See [Image](../controls/image.md) for the control. `Stretch` works like it does for [shapes](shapes.md).

You can also name the file with a [pack URI](../fundamentals/resources.md).

```xml
<Image Source="pack://application:,,,/Assets/photo.png" />
```

## Load a picture from code

`BitmapImage` is the class for a picture that comes from a file or address. Set its properties between `BeginInit` and `EndInit`.

```csharp
using System.IO;
using System.Windows.Media.Imaging;

var picture = new BitmapImage();
picture.BeginInit();
picture.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "photo.png"));
picture.DecodePixelWidth = 320;                  // decode a smaller copy
picture.CacheOption = BitmapCacheOption.OnLoad;  // read the whole file now
picture.EndInit();
picture.Freeze();

preview.Source = picture;
```

[Freeze](../fundamentals/dependency-properties.md) the picture if you share it or another thread uses it.

> [!WARNING]
> **Watch out: set these properties before `EndInit`.** A later set throws `InvalidOperationException`. The `new BitmapImage(uri)` constructor has already called `EndInit`.

| Setting | Use it to |
| --- | --- |
| `DecodePixelWidth`, `DecodePixelHeight` | Save memory. Set only one side to keep the shape. |
| `SourceRect` | Load only part of the picture. |
| `Rotation` | Turn the picture by 90, 180 or 270 degrees. |
| `CacheOption = OnLoad` | Read everything now, so you can close the stream afterward. |
| `CreateOptions = IgnoreImageCache` | Read the file again, not a stored copy. |
| `UriCachePolicy` | Control caching for web pictures. |

> [!WARNING]
> **Watch out: a file or stream can stay in use.** Without `CacheOption = OnLoad`, RPF can leave a file over 1 MiB open until its pixels are first used. Set `OnLoad` before you delete or replace the file, or close the stream.

> [!IMPORTANT]
> **Limit: no disk cache for web pictures.** The `Portable` backend downloads a web picture again after a restart. A `UriCachePolicy` of `CacheOnly` fails with `WebException`.

To load from a stream, set `StreamSource` instead of `UriSource`.

```csharp
await using var stream = File.OpenRead(path);
var picture = new BitmapImage();
picture.BeginInit();
picture.StreamSource = stream;
picture.CacheOption = BitmapCacheOption.OnLoad;
picture.EndInit();
picture.Freeze();
```

## Know which formats work

> [!IMPORTANT]
> **Limit: 32 MiB of encoded data.** On the `Portable` backend, `BitmapImage` reads no more than that.

| Format | Read | Write |
| --- | --- | --- |
| PNG | Yes | `PngBitmapEncoder` |
| JPEG | Yes | `JpegBitmapEncoder` |
| BMP | Yes | `BmpBitmapEncoder` |
| GIF | Yes | `GifBitmapEncoder` |
| TIFF | Yes | `TiffBitmapEncoder` |
| ICO | Yes | No |
| JPEG XR (HD Photo) | Yes | `WmpBitmapEncoder` |

A codec is code that reads or writes one file format. A decoder reads and an encoder writes. `BitmapSource` is the base class for a picture held as pixels. `BitmapImage` is one kind of it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    File(["Image file"]):::neutral --> Decoder(["Decoder"]):::model
    Decoder --> Source(["BitmapSource (pixels)"]):::model
    Source --> Element(["Image element"]):::view
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Use PNG for icons, screenshots and pictures that must stay exact. Use JPEG for photos. The others serve narrower needs:

- JPEG XR (HD Photo) is a Microsoft format that few programs use. RPF supports it because WPF has it. Keep it for existing files.
- GIF is limited to 256 colors.
- BMP files are large because they are usually not compressed.
- TIFF is mostly used for scanning and printing. ICO is for icons.

> [!TIP]
> **Use `PngBitmapEncoder` for new files.** `WmpBitmapEncoder` writes JPEG XR. The PNG example is below.

## Save a picture

```csharp
var encoder = new PngBitmapEncoder();
encoder.Frames.Add(BitmapFrame.Create(picture));

await using var output = File.Create("copy.png");
encoder.Save(output);
```

`Save` runs on the calling thread. For a large picture, freeze the source and run the save on a background thread with `Task.Run`.

`JpegBitmapEncoder.QualityLevel` sets the JPEG quality from 1 to 100.

## Read a file frame by frame

A frame is one picture inside a file. A GIF or TIFF file can hold several.

For custom URI schemes, `BitmapDecoder.Create` and format-specific decoder constructors use the request handler registered with `WebRequest.RegisterPrefix`. Register the handler before opening the URI. The decoder reads the response synchronously and closes it after copying the encoded bytes.

```csharp
await using var input = File.OpenRead("animation.gif");
BitmapDecoder decoder = BitmapDecoder.Create(
    input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

foreach (BitmapFrame frame in decoder.Frames)
{
    Console.WriteLine($"{frame.PixelWidth} x {frame.PixelHeight}, {frame.Format}");
}
```

## Draw into a picture

`RenderTargetBitmap` turns elements into a picture. It is covered in [Drawings and visuals](drawings-and-visuals.md).

`WriteableBitmap` is a picture whose pixels you change. It suits charts, video frames and games. It is the usual WPF choice for pixels that change often, because you reuse one bitmap. For shapes and text, [draw them](drawings-and-visuals.md) instead of setting pixels.

```csharp
using System.Windows;
using System.Windows.Media;

var bitmap = new WriteableBitmap(100, 100, 96, 96, PixelFormats.Bgra32, null);
var pixels = new byte[100 * 100 * 4];
for (int i = 0; i < pixels.Length; i += 4)
{
    pixels[i] = 255;       // blue
    pixels[i + 3] = 255;   // alpha
}

bitmap.WritePixels(new Int32Rect(0, 0, 100, 100), pixels, stride: 100 * 4, offset: 0);
preview.Source = bitmap;
```

The stride is the number of bytes in one row of pixels. A `WriteableBitmap` also offers `Lock`, `BackBuffer`, `AddDirtyRect` and `Unlock` to write pixels directly.

## Observe loading reactively

This example reports when a web picture finishes loading or fails to decode.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Media.Imaging;

var picture = new BitmapImage(new Uri("https://example.org/photo.png"));
IDisposable failed = picture.ObserveDecodeFailed()
    .Subscribe(static e => Console.WriteLine(e.ErrorException.Message));
IDisposable done = picture.ObserveDownloadCompleted()
    .Subscribe(static _ => Console.WriteLine("Loaded"));

// Later, when the view closes:
failed.Dispose();
done.Dispose();
```

## Advanced: pixel formats

A pixel format says how many bits each pixel uses and what they mean. `BitmapSource.Format` reports it, and `PixelFormats` lists them.

| Group | Examples |
| --- | --- |
| 8-bit color | `Bgr32`, `Bgra32`, `Pbgra32`, `Rgb24` |
| Gray | `Gray8`, `Gray16`, `BlackWhite` |
| Palette | `Indexed1`, `Indexed4`, `Indexed8` |
| High precision | `Rgb48`, `Rgba64`, `Rgba128Float` |

Alpha says how solid a pixel is. `Pbgra32` stores colors already multiplied by the alpha. Use `FormatConvertedBitmap` to change format, `CroppedBitmap` to cut a part and `TransformedBitmap` to scale or rotate.

## Advanced: metadata

Metadata is information stored beside the pixels, such as the camera or the date taken. Read it from `BitmapFrame.Metadata`.

```csharp
if (decoder.Frames[0].Metadata is BitmapMetadata metadata)
{
    Console.WriteLine(metadata.CameraModel);
    object? title = metadata.GetQuery("/tEXt/{str=Title}");   // PNG text item
}
```

`CreateInPlaceBitmapMetadataWriter` updates metadata in JPEG, PNG, TIFF and GIF files.

> [!IMPORTANT]
> **Limit: named properties depend on the format.** JPEG and TIFF support `Title`, `Author`, `CameraModel` and the other named properties. PNG supports only `DateTaken`, and GIF supports none. Use `GetQuery` with a path instead.

| Format | Reading another named property | Setting it |
| --- | --- | --- |
| PNG | Returns `null`. | Throws `NotSupportedException`. |
| GIF | Throws `NotSupportedException`. | Throws `NotSupportedException`. |

For GIF files, use `/imgdesc/Width` on container metadata or `/Width` on an image descriptor. A new image descriptor or logical screen (`logscrdesc`) has no fields until the first valid write. That write fills in the other fields with defaults. After initialization, an unknown field raises `ArgumentException`. A nested query on a standalone descriptor returns no value.

## Advanced: color profiles

A color profile says what the numbers in a picture mean on a real device. RPF applies the profile embedded in a JPEG, PNG or TIFF file as it loads. Set `CreateOptions = BitmapCreateOptions.IgnoreColorProfile` to skip that. `ColorConvertedBitmap` converts between two profiles.

For a `CachedBitmap`, choose `BitmapCreateOptions.PreservePixelFormat` to keep the original pixel values and layout. Choose `IgnoreColorProfile` to skip the profile but still allow conversion to a rendering format.

## Limits

These apply to the `Portable` backend.

- Scaling while decoding picks the nearest pixel, so results differ from Windows.
- A damaged picture raises `DecodeFailed` and shows one transparent pixel. With `CacheOption.None` it throws.
- There is no ICO encoder.
- `WmpBitmapEncoder` saves the first frame and ignores additional frames. Pass a thumbnail, populated `BitmapMetadata("wmphoto")` and color contexts to `BitmapFrame.Create` to embed them. The encoder stores the first color profile. The thumbnail is separate from the full-size frames.
- CMYK display uses Windows Imaging Component on Windows. The portable conversion on Linux and macOS can produce different colors. For a `BitmapImage` loaded from a URI, changing `PreservePixelFormat` alone reuses the cached pixel format. Set `CreateOptions` to `BitmapCreateOptions.IgnoreImageCache | BitmapCreateOptions.PreservePixelFormat` before `EndInit()` to read the original ink samples even if a display image is cached.
- Converted pixels can differ from Windows in the last bit, mainly with color profiles and unusual pixel formats.

## Go deeper

### How it works

[`BitmapImage`](../reference/system-windows-media-imaging.md) picks one of three paths when you call `EndInit`.

| Source | What happens |
| --- | --- |
| Web address | Downloads in the background. A transparent 1 x 1 placeholder shows until it ends. |
| Local file or stream, without `OnLoad` | Reads the header for size and DPI. Decodes on the first use of pixels. |
| `CacheOption = OnLoad` | Reads and decodes before `EndInit` returns. |

A stream of 1 MiB or less is read in full at once.

PNG, JPEG, BMP and GIF are decoded by Skia through `SkiaImageDecoder`. TIFF, ICO and JPEG XR use decoders written in RPF. All encoders are RPF code.

RPF remembers up to 300 loaded pictures by address, with weak references. A second `BitmapImage` reuses one only when these match:

- the thread,
- `SourceRect`, `Rotation` and both decode sizes,
- the color profile and pixel format options.

`BitmapCacheOption.None` never uses this cache. It keeps the encoded bytes and decodes them on each use.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Encoded data empty or above 32 MiB | `FormatException`. A download reports `DownloadFailed`. |
| A side above 32,768 pixels, or more than 67,108,864 pixels | `FormatException`. |
| WebP or another format Skia can read | `NotSupportedException`. |
| A second `EndInit` | `InvalidOperationException`. |
| Both `UriSource` and `StreamSource`, or neither | `InvalidOperationException`. |
| An address that is not a local file, relative, web, FTP or pack address | `NotSupportedException`. |
| `RenderTargetBitmap` with a format other than `Pbgra32` or `Default` | `ArgumentException`. |
| `RenderTargetBitmap` with a width or height of `0` or less | `ArgumentOutOfRangeException`. |
| `WriteableBitmap.AddDirtyRect` without `Lock` | `InvalidOperationException`. |
| `RenderTargetBitmap.Render` before any host started | `InvalidOperationException`. |

TIFF reading accepts no compression, PackBits, LZW, Deflate, CCITT and JPEG. For YCbCr images, `BitmapDecoder` requires JPEG compression. Direct calls to `SkiaImageDecoder` also support raw YCbCr. A file can hold up to 4,096 frames.

Use `frame.Format` to calculate the stride for `CopyPixels`. Ordinary RGB JPEG and RGB TIFF frames use `Bgr32` by default and `Bgr24` with `BitmapCreateOptions.PreservePixelFormat`. Eight-bit grayscale TIFF frames use `Gray8`. For indexed TIFFs, read colors from `frame.Palette`. The decoder can reorder palette entries and expands two-bit indices to four bits.

### Threading

A download finishes on the dispatcher thread that started it. `DownloadCompleted`, `DownloadProgress` and `DownloadFailed` arrive on the thread of each listening bitmap. A frozen bitmap is safe to share between threads.

When you cache a `WriteableBitmap`, `BitmapCacheOption.OnLoad` captures the pixels immediately. `OnDemand` captures them on the first pixel read. `None` follows later writes. Freezing the cache lets another thread read it. It does not freeze the source.

With `BitmapCreateOptions.DelayCreation`, a download can finish before the decoder reads the image. Handle decoding errors when you first access the frames, even after `DownloadCompleted`.

### Performance

- `DecodePixelWidth` decodes a smaller copy, so it saves memory.
- The renderer keeps one Skia image per bitmap. A `WriteableBitmap` image is rebuilt in full after any change.
- A dirty rectangle does not reduce that rebuild.
- `RenderTargetBitmap` draws on the processor. `Render` draws over the existing pixels, so call `Clear` to start again.
- `WriteableBitmap.Lock` never waits, and `TryLock` always returns `true`.

`BitmapScalingMode` picks the sampling when a picture is drawn. `NearestNeighbor` uses the nearest pixel. `Fant` and `HighQuality` use mipmaps. All other values use linear filtering.

### Differences from WPF

- Animated GIF frames are readable, but other multi-frame files are limited to TIFF and ICO.
- `DecodePixelWidth` scaling picks the nearest pixel.
- Web pictures are not cached on disk.
- Windows uses the Windows Imaging Component (WIC) for supported color conversions. On Linux and macOS, the managed converter can round channels or clip wide-gamut colors differently.

### Source

- `src/RPF.PresentationCore/BitmapImage.cs` and `BitmapImage.*.cs`
- `src/RPF.PresentationCore/Media/Imaging/`
- `src/RPF.Wpf.Skia/SkiaImageDecoder.cs`
- `src/RPF.Wpf.Skia/TiffFrameDecoder.cs`
- `src/RPF.Wpf.Skia/SkiaVisualRasterizer.cs`

## See also

- [Brushes and pens](brushes.md), to paint with a picture
- [Drawings and visuals](drawings-and-visuals.md)
- [Image](../controls/image.md)
