# System.Windows.Media.Imaging

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.Imaging

`System.Windows.Media.Imaging` holds the types that load, change and save [bitmaps](../graphics/images-and-bitmaps.md). Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

The [Images and bitmaps](../graphics/images-and-bitmaps.md) guide teaches them. It also lists which file formats work.

## Pictures

A `BitmapSource` is a picture held as pixels. Every type in this table is a `BitmapSource` except the last one, so it works anywhere a picture source does. They share `PixelWidth`, `PixelHeight`, `DpiX`, `DpiY`, `Format` and `CopyPixels`. DPI means dots per inch.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapSource` | abstract class | Is the base for every bitmap. | `Create`, `CopyPixels`, `Format`, `DownloadCompleted`, `DecodeFailed` |
| `BitmapImage` | class | Loads a picture from a file, address or stream. | `UriSource`, `StreamSource`, `CacheOption`, `DecodePixelWidth`, `BeginInit`, `EndInit` |
| `BitmapFrame` | abstract class | Is one picture inside a file that may hold several. | `Create`, `Decoder`, `Metadata`, `Thumbnail` |
| `WriteableBitmap` | class | Lets you change pixels after you create it. | `WritePixels`, `Lock`, `BackBuffer`, `AddDirtyRect`, `Unlock` |
| `RenderTargetBitmap` | class | Draws visuals into a picture. | `Render`, `Clear` |
| `CroppedBitmap` | class | Shows one rectangle of another picture. | `Source`, `SourceRect` |
| `TransformedBitmap` | class | Scales, rotates or flips another picture. | `Source`, `Transform` |
| `FormatConvertedBitmap` | class | Changes the pixel format of another picture. | `Source`, `DestinationFormat`, `DestinationPalette`, `AlphaThreshold` |
| `ColorConvertedBitmap` | class | Converts colors from one color profile to another. | `Source`, `SourceColorContext`, `DestinationColorContext` |
| `CachedBitmap` | class | Keeps a copy of another picture's pixels. | Constructor |
| `BitmapSizeOptions` | class | Describes how to resize or turn a picture while creating it. | `FromWidth`, `FromHeight`, `FromWidthAndHeight`, `FromRotation` |

<details>
<summary><code>BitmapSource</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PixelWidth`, `PixelHeight` | property | `int` (read-only) | Size in pixels. |
| `Width`, `Height` | property | `double` (read-only) | Size in device-independent units, from the pixels and DPI. |
| `DpiX`, `DpiY` | property | `double` (read-only) | Dots per inch. Default 96. |
| `Format`, `Palette` | property | `Format`: `PixelFormat` (read-only)<br>`Palette`: `BitmapPalette?` (read-only) | The pixel format and its color list. `Format` and `Palette` throw `InvalidOperationException` before the bitmap is initialized. `Palette` throws `NotSupportedException` when the picture's own color list is not available. |
| `Metadata` | property | `ImageMetadata?` (read-only) | The stored metadata, or `null`. |
| `IsDownloading` | property | `bool` (read-only) | Says if data is still arriving. |
| `DownloadCompleted`, `DownloadFailed`, `DownloadProgress`, `DecodeFailed` | event | `DownloadCompleted`: `EventHandler`<br>`DownloadFailed`: `EventHandler<ExceptionEventArgs>`<br>`DownloadProgress`: `EventHandler<DownloadProgressEventArgs>`<br>`DecodeFailed`: `EventHandler<ExceptionEventArgs>` | Report download and decode results. |
| `CopyPixels` | method | `void CopyPixels(Array pixels, int stride, int offset)`<br>`void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)`<br>`void CopyPixels(Int32Rect sourceRect, nint buffer, int bufferSize, int stride)` | Copies pixels into an array or memory. Throws `ArgumentNullException`, or `ArgumentException` or `ArgumentOutOfRangeException` for a bad rectangle, stride or buffer size. `CopyPixels` also throws `InvalidOperationException` for a picture with no data, `NotSupportedException` for a format it cannot copy, `OverflowException` for a negative offset or rectangle position and `IndexOutOfRangeException` for an offset past the end. |
| `Create` | method | `static BitmapSource Create(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette, Array pixels, int stride)`<br>`static BitmapSource Create(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette, nint buffer, int bufferSize, int stride)` | Builds a bitmap from raw pixels. Throws `ArgumentNullException` or `ArgumentException` for bad input, and `InvalidOperationException` for an indexed format with no palette. `Create` throws `OverflowException` for a negative width or height. |
| `Decode` | method | `static BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)` | RPF addition. Decodes the bytes of one picture file. |
| `GetEncodedBytes` | method | `byte[] GetEncodedBytes()` | RPF addition. Returns a copy of the encoded bytes, making PNG data if the bitmap holds only pixels. |
| `BitmapSource` | protected constructor | `BitmapSource(ReadOnlySpan<byte> encodedBytes, int pixelWidth, int pixelHeight, double dpiX, double dpiY)` | RPF addition. The `BitmapSource` constructor throws `ArgumentOutOfRangeException` for a size of 0 or less, or a DPI that is negative or not finite. |
| `InitializeFrom` | protected method | `void InitializeFrom(BitmapSource source)` | Copies another bitmap into an empty derived one. Throws `ArgumentNullException`, or `InvalidOperationException` if it already has data. |
| `CheckIfSiteOfOrigin` | protected method | `void CheckIfSiteOfOrigin()` | Does nothing. .NET removed the security check that WPF ran here. |

</details>

<details>
<summary><code>BitmapImage</code> members</summary>

Set these between `BeginInit` and `EndInit`. Setting one later throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BitmapImage` | constructor | `BitmapImage(Uri uriSource)`<br>`BitmapImage(Uri uriSource, RequestCachePolicy uriCachePolicy)` | Loads at once. The `BitmapImage` constructor throws `FileFormatException` for an address outside the current XPS package, `NotSupportedException` for an address or data it cannot read and `ArgumentException` for an unsupported JPEG XR pixel format. |
| `UriSource`, `StreamSource` | property | `UriSource`: `Uri?`<br>`StreamSource`: `Stream?` | The file address or stream. Set exactly one, or `EndInit` throws `InvalidOperationException`. Default `null`. |
| `BaseUri` | property | `Uri` | The address a relative `UriSource` starts from. Setting `BaseUri` outside initialization throws `InvalidOperationException`. |
| `CacheOption`, `CreateOptions` | property | `CacheOption`: `BitmapCacheOption`<br>`CreateOptions`: `BitmapCreateOptions` | When and how to read. Defaults `Default` and `None`. Setting `CacheOption` outside initialization throws `InvalidOperationException`. |
| `DecodePixelWidth`, `DecodePixelHeight` | property | `int` | Decode to a smaller size. Default 0, meaning the full size. A negative value throws `ArgumentException`. Setting `DecodePixelWidth` or `DecodePixelHeight` outside initialization throws `InvalidOperationException`. |
| `Rotation` | property | `Rotation` | Turn while decoding. Default `Rotate0`. Setting `Rotation` outside initialization throws `InvalidOperationException`. |
| `SourceRect` | property | `Int32Rect` | Part of the picture to decode. Default `Int32Rect.Empty`, meaning all. Setting `SourceRect` outside initialization throws `InvalidOperationException`. |
| `UriCachePolicy` | property | `RequestCachePolicy` | Web caching policy. Default `null`. Setting `UriCachePolicy` outside initialization throws `InvalidOperationException`. |
| `BeginInit`, `EndInit` | method | `void BeginInit()`<br>`void EndInit()` | Start and finish setup. `BeginInit` twice throws `InvalidOperationException`. `EndInit` throws `FileFormatException` for data it cannot read. `EndInit` also throws `NotSupportedException` for an address or data it cannot read, and `ArgumentException` for an unsupported JPEG XR pixel format. |
| `IsDownloading` | property | `bool` (read-only) | Says if data is still arriving. |

</details>

<details>
<summary><code>BitmapFrame</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BaseUri` | property | `Uri?` | The address a relative path starts from. |
| `Decoder` | property | `BitmapDecoder?` (read-only) | The decoder that made the frame, or `null`. |
| `Thumbnail`, `ColorContexts` | property | `Thumbnail`: `BitmapSource?` (read-only)<br>`ColorContexts`: `ReadOnlyCollection<ColorContext>?` (read-only) | The small preview and the color profiles. |
| `CreateInPlaceBitmapMetadataWriter` | method | `InPlaceBitmapMetadataWriter? CreateInPlaceBitmapMetadataWriter()` | Returns a writer that edits metadata in the source. |
| `Create` | method | `static BitmapFrame Create(Stream bitmapStream)`<br>`static BitmapFrame Create(Uri bitmapUri)`<br>`static BitmapFrame Create(BitmapSource source)`<br>`static BitmapFrame Create(Uri bitmapUri, RequestCachePolicy? uriCachePolicy)`<br>`static BitmapFrame Create(BitmapSource source, BitmapSource? thumbnail)`<br>`static BitmapFrame Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)`<br>`static BitmapFrame Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)`<br>`static BitmapFrame Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption, RequestCachePolicy? uriCachePolicy)`<br>`static BitmapFrame Create(BitmapSource source, BitmapSource? thumbnail, BitmapMetadata? metadata, ReadOnlyCollection<ColorContext>? colorContexts)` | Loads a frame from a stream, address or bitmap. Throws `ArgumentNullException` for `null`. |

</details>

<details>
<summary><code>WriteableBitmap</code> members</summary>

The constructors throw `ArgumentException` for a size of 0, `ArgumentNullException` for a missing source and `InvalidOperationException` for an indexed format with no palette.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `WriteableBitmap` | constructor | `WriteableBitmap(int pixelWidth, int pixelHeight, double dpiX, double dpiY, PixelFormat pixelFormat, BitmapPalette? palette)`<br>`WriteableBitmap(BitmapSource source)` | The `WriteableBitmap` constructor throws `ArgumentException` for a size of 0 and `OverflowException` for a negative size. |
| `BackBuffer`, `BackBufferStride` | property | `BackBuffer`: `nint` (read-only)<br>`BackBufferStride`: `int` (read-only) | The memory you write to, and the bytes in one row. |
| `PixelWidth`, `PixelHeight`, `DpiX`, `DpiY` | property | `PixelWidth`: `int` (read-only)<br>`PixelHeight`: `int` (read-only)<br>`DpiX`: `double` (read-only)<br>`DpiY`: `double` (read-only) | Size and dots per inch. |
| `Lock`, `Unlock` | method | `void Lock()`<br>`void Unlock()` | Start and finish writing. An extra `Unlock` throws `InvalidOperationException`. |
| `TryLock` | method | `bool TryLock(Duration timeout)` | Locks and returns `true`. Limit: it ignores `timeout` and always succeeds. |
| `AddDirtyRect` | method | `void AddDirtyRect(Int32Rect dirtyRect)` | Marks an area as changed. Throws `InvalidOperationException` when not locked, and `ArgumentOutOfRangeException` for an area outside the picture. |
| `WritePixels` | method | `void WritePixels(Int32Rect sourceRect, Array pixels, int stride, int offset)`<br>`void WritePixels(Int32Rect sourceRect, nint buffer, int bufferSize, int stride)`<br>`void WritePixels(Int32Rect sourceRect, Array sourceBuffer, int sourceBufferStride, int destinationX, int destinationY)`<br>`void WritePixels(Int32Rect sourceRect, nint sourceBuffer, int sourceBufferSize, int sourceBufferStride, int destinationX, int destinationY)` | Copies pixels in. Throws `ArgumentNullException`, or `ArgumentException` or `ArgumentOutOfRangeException` for a bad area, stride or size. |

</details>

<details>
<summary><code>BitmapSizeOptions</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PixelWidth`, `PixelHeight` | property | `int` (read-only) | The target size. 0 means not set. |
| `Rotation` | property | `Rotation` (read-only) | The quarter turn. |
| `PreservesAspectRatio` | property | `bool` (read-only) | `true` when the shape is kept. |
| `FromEmptyOptions` | method | `static BitmapSizeOptions FromEmptyOptions()` | No resize or turn. |
| `FromWidth`, `FromHeight` | method | `static BitmapSizeOptions FromWidth(int pixelWidth)`<br>`static BitmapSizeOptions FromHeight(int pixelHeight)` | Keep the shape and set one side. A value of 0 or less throws `ArgumentOutOfRangeException`. |
| `FromWidthAndHeight` | method | `static BitmapSizeOptions FromWidthAndHeight(int pixelWidth, int pixelHeight)` | Set both sides, ignoring the shape. A value of 0 or less throws `ArgumentOutOfRangeException`. |
| `FromRotation` | method | `static BitmapSizeOptions FromRotation(Rotation rotation)` | Turn only. Throws `ArgumentException` for an unknown rotation. |

</details>

<details>
<summary><code>CroppedBitmap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CroppedBitmap` | constructor | `CroppedBitmap(BitmapSource source, Int32Rect sourceRect)` | The `CroppedBitmap` constructor throws `ArgumentException` for a rectangle outside the source. It throws `InvalidOperationException` for a source that is not initialized. |
| `Source` | property | `BitmapSource` | The picture to cut from. The default is `null`. |
| `EndInit` | method | `void EndInit()` | Builds the picture. `EndInit` throws `ArgumentException` for a rectangle outside the source. |

</details>

<details>
<summary><code>TransformedBitmap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TransformedBitmap` | constructor | `TransformedBitmap(BitmapSource source, Transform newTransform)` | The `TransformedBitmap` constructor throws `InvalidOperationException` for a source that is not initialized. |
| `Source` | property | `BitmapSource` | The picture to change. The default is `null`. |
| `Transform` | property | `Transform` | The scale, turn or flip. The default is `Transform.Identity` (no change). |

</details>

<details>
<summary><code>FormatConvertedBitmap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FormatConvertedBitmap` | constructor | `FormatConvertedBitmap(BitmapSource source, PixelFormat destinationFormat, BitmapPalette destinationPalette, double alphaThreshold)` | The `FormatConvertedBitmap` constructor throws `ArgumentException` for a threshold outside 0 to 100, `InvalidOperationException` for a missing or too large palette and `NotSupportedException` for a conversion it cannot do. |
| `Source` | property | `BitmapSource` | The picture to convert. The default is `null`. |
| `DestinationFormat` | property | `PixelFormat` | The new format. The default is `Pbgra32`. |
| `DestinationPalette` | property | `BitmapPalette` | The colors for an indexed format. The default is `null`. |
| `AlphaThreshold` | property | `double` | A percentage for see-through pixels. The default is `0`. |
| `EndInit` | method | `void EndInit()` | Converts the picture. `EndInit` throws `ArgumentException` for a threshold outside 0 to 100 and `NotSupportedException` for a conversion it cannot do. |

</details>

<details>
<summary><code>ColorConvertedBitmap</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ColorConvertedBitmap` | constructor | `ColorConvertedBitmap(BitmapSource source, ColorContext sourceColorContext, ColorContext destinationColorContext, PixelFormat format)` | The `ColorConvertedBitmap` constructor throws `FileFormatException` for a profile that does not fit the pixel format. It throws `InvalidOperationException` for a source that is not initialized. |
| `Source` | property | `BitmapSource` | The picture to convert. The default is `null`. |
| `SourceColorContext` | property | `ColorContext` | The profile of the source. The default is `null`. |
| `DestinationColorContext` | property | `ColorContext` | The profile to convert to. The default is `null`. |
| `DestinationFormat` | property | `PixelFormat` | The new format. The default is `Pbgra32`. |
| `EndInit` | method | `void EndInit()` | Converts the picture. `EndInit` throws `NotSupportedException` for a pixel format or profile it cannot convert. |

</details>

`CroppedBitmap`, `TransformedBitmap`, `FormatConvertedBitmap` and `ColorConvertedBitmap` take their settings between `BeginInit` and `EndInit` when you create them empty.

> [!TIP]
> **Call `Freeze()` on finished pictures.** Other threads can then use them.

> [!NOTE]
> **The SDK registers the rasterizer.** `RenderTargetBitmap` needs a registered visual rasterizer. The `ReactiveUI.RPF.Sdk` package registers it at startup.

## Loading options

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapCacheOption` | enum | Says when to read the data. | Values: `Default`, `OnDemand`, `OnLoad`, `None` |
| `BitmapCreateOptions` | enum | Changes how a picture is created. | Values: `None`, `PreservePixelFormat`, `DelayCreation`, `IgnoreColorProfile`, `IgnoreImageCache` |
| `Rotation` | enum | Turns a picture in quarter steps. | Values: `Rotate0`, `Rotate90`, `Rotate180`, `Rotate270` |
| `DownloadProgressEventArgs` | class | Reports how much of a download has arrived. | `Progress` |

> [!IMPORTANT]
> **Limit: large downloads fail.** On the `Portable` backend, RPF reads at most 32 MiB of encoded picture data from a download.

## Palettes

A palette is a fixed list of colors. Small pixel formats store a position in the list instead of a color.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapPalette` | class | Holds a list of colors. The `BitmapPalette` constructor that reads a bitmap throws `FormatException` when the image decoder returns pixels of another size. | `Colors` |
| `BitmapPalettes` | class | Gives you ready-made palettes. | `BlackAndWhite`, `Gray256`, `Halftone256`, `WebPalette` |

<details>
<summary><code>BitmapPalettes</code> members</summary>

All are `static BitmapPalette` and read-only. A name ending in `Transparent` adds a see-through color.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BlackAndWhite`, `BlackAndWhiteTransparent` | property | `static BitmapPalette` (read-only) | Black and white. |
| `Gray4`, `Gray4Transparent`, `Gray16`, `Gray16Transparent`, `Gray256`, `Gray256Transparent` | property | `static BitmapPalette` (read-only) | Even steps of gray. The number is the count of shades. |
| `Halftone8`, `Halftone8Transparent`, `Halftone27`, `Halftone27Transparent`, `Halftone64`, `Halftone64Transparent` | property | `static BitmapPalette` (read-only) | Small evenly spaced color sets. The number is the count of colors. |
| `Halftone125`, `Halftone125Transparent`, `Halftone216`, `Halftone216Transparent`, `Halftone252`, `Halftone252Transparent`, `Halftone256`, `Halftone256Transparent` | property | `static BitmapPalette` (read-only) | Larger evenly spaced color sets. |
| `WebPalette`, `WebPaletteTransparent` | property | `static BitmapPalette` (read-only) | The colors once safe for web pages. |

</details>

## Decoders and encoders

A decoder reads a file. An encoder writes a file. A codec is the code for one file format.

A decoder has `Frames`, `Metadata`, `Palette`, `ColorContexts`, `Thumbnail`, `Preview` and `CodecInfo`. An encoder has the same collections, plus `Save`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapDecoder` | abstract class | Is the base for readers. | `Create`, `Frames`, `DownloadCompleted`, `DownloadFailed` |
| `BitmapEncoder` | abstract class | Is the base for writers. | `Create`, `Frames`, `Save` |
| `BitmapCodecInfo` | abstract class | Describes a codec. | `FriendlyName`, `FileExtensions`, `MimeTypes` |
| `BmpBitmapDecoder` | class | Reads BMP files. | Constructor |
| `BmpBitmapEncoder` | class | Writes BMP files. | `Save` |
| `GifBitmapDecoder` | class | Reads GIF files. | Constructor |
| `GifBitmapEncoder` | class | Writes GIF files. | `Save` |
| `IconBitmapDecoder` | class | Reads ICO icon files. There is no icon encoder. | Constructor |
| `JpegBitmapDecoder` | class | Reads JPEG files. | Constructor |
| `JpegBitmapEncoder` | class | Writes JPEG files. | `QualityLevel`, `Rotation`, `FlipHorizontal`, `FlipVertical` |
| `PngBitmapDecoder` | class | Reads PNG files. | Constructor |
| `PngBitmapEncoder` | class | Writes PNG files. | `Interlace` |
| `PngInterlaceOption` | enum | Says whether a PNG loads in passes. | Values: `Default`, `On`, `Off` |
| `TiffBitmapDecoder` | class | Reads TIFF files. | Constructor |
| `TiffBitmapEncoder` | class | Writes TIFF files. | `Compression` |
| `TiffCompressOption` | enum | Chooses TIFF compression. | Values: `Default`, `None`, `Ccitt3`, `Ccitt4`, `Lzw`, `Rle`, `Zip` |
| `WmpBitmapDecoder` | class | Reads JPEG XR (HD Photo) files. | Constructor |
| `WmpBitmapEncoder` | class | Writes JPEG XR files. | `ImageQualityLevel`, `Lossless`, `Rotation` |
| `LateBoundBitmapDecoder` | class | Delays decoding until a download finishes. | `Decoder`, `IsDownloading` |

<details>
<summary><code>BitmapDecoder</code> members</summary>

A download over 32 MiB fails. The base virtual members throw `NotImplementedException`. The built-in decoders override them.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Create` | method | `static BitmapDecoder Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)`<br>`static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)`<br>`static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption, RequestCachePolicy? uriCachePolicy)` | Reads a picture file from a stream or address. Throws `ArgumentNullException` for `null`, `NotSupportedException` or `FileFormatException` for data or an address it cannot use. `Create` throws `FormatException` for data over 32 MiB or a cut-off GIF. `Create` throws `InvalidDataException` for a `pack` address whose package is damaged. |
| `Frames` | property | `ReadOnlyCollection<BitmapFrame>` (read-only) | The pictures in the file. On the bare base class, which your code cannot derive from, `Frames` throws `NotImplementedException` unless overridden. |
| `Metadata`, `Palette`, `ColorContexts` | property | `Metadata`: `BitmapMetadata?` (read-only)<br>`Palette`: `BitmapPalette?` (read-only)<br>`ColorContexts`: `ReadOnlyCollection<ColorContext>?` (read-only) | Information stored in the file. On the bare base class, which your code cannot derive from, `Metadata`, `Palette` and `ColorContexts` throw `NotImplementedException` unless overridden. |
| `Preview`, `Thumbnail` | property | `BitmapSource?` (read-only) | Small versions, or `null`. On the bare base class, which your code cannot derive from, `Preview` and `Thumbnail` throw `NotImplementedException` unless overridden. |
| `CodecInfo` | property | `BitmapCodecInfo` (read-only) | Describes the format. On the bare base class, which your code cannot derive from, `CodecInfo` throws `NotImplementedException` unless overridden. |
| `IsDownloading` | property | `bool` (read-only) | Says if data is still arriving. On the bare base class, which your code cannot derive from, `IsDownloading` throws `NotImplementedException` unless overridden. |
| `DownloadCompleted`, `DownloadFailed`, `DownloadProgress` | event | `DownloadCompleted`: `EventHandler?`<br>`DownloadFailed`: `EventHandler<ExceptionEventArgs>?`<br>`DownloadProgress`: `EventHandler<DownloadProgressEventArgs>?` | Report the download. On the bare base class, which your code cannot derive from, `DownloadCompleted`, `DownloadFailed` and `DownloadProgress` throw `NotImplementedException` unless overridden. |
| `CreateInPlaceBitmapMetadataWriter` | method | `InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter()` | Returns a writer that edits metadata in the source. Throws `InvalidOperationException` when it cannot. On the bare base class, which your code cannot derive from, `CreateInPlaceBitmapMetadataWriter` throws `NotImplementedException` unless overridden. |
| `Decoder` | property | `BitmapDecoder` (read-only) | On `LateBoundBitmapDecoder`, the real decoder. It is `null` while downloading or after a failure. `Decoder` throws `NotSupportedException` for a downloaded format it cannot read. |

</details>

<details>
<summary><code>BitmapEncoder</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CodecInfo` | property | `BitmapCodecInfo` (read-only) | Describes the format. `CodecInfo` throws `NotSupportedException` when `Create` got an unknown format, and `NotImplementedException` on your own encoder. |
| `ColorContexts` | property | `ReadOnlyCollection<ColorContext>?` | `null` on built-in encoders. Setting `ColorContexts` throws `InvalidOperationException`. On your own encoder it throws `NotImplementedException`. |
| `Preview` | property | `BitmapSource` | `null` on built-in encoders. Setting `Preview` throws `InvalidOperationException`. On your own encoder it throws `NotImplementedException`. |
| `Thumbnail` | property | `BitmapSource` | A small version. Setting `Thumbnail` throws `InvalidOperationException` except for JPEG and TIFF. On your own encoder it throws `NotImplementedException`. |
| `Frames` | property | `IList<BitmapFrame>` | The pictures to save. `Frames` throws `NotImplementedException` on your own encoder unless overridden. |
| `Metadata` | property | `BitmapMetadata` | Information to save. Setting `Metadata` throws `InvalidOperationException` for metadata of another file format. On your own encoder, `Metadata` throws `NotImplementedException` unless overridden. |
| `Palette` | property | `BitmapPalette` | The color list. `Palette` throws `NotImplementedException` on your own encoder unless overridden. |
| `Save` | method | `void Save(Stream stream)` | Writes the file. `Save` throws `NotImplementedException` on your own encoder unless overridden. |

</details>

<details>
<summary><code>BitmapCodecInfo</code> members</summary>

On the base class, each property throws `NotImplementedException`. The built-in codecs return these values.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FriendlyName` | property | `string` (read-only) | A name such as `PNG Decoder`. `FriendlyName` throws `NotImplementedException` on your own codec unless overridden. |
| `FileExtensions`, `MimeTypes` | property | `string` (read-only) | Comma-separated lists. `FileExtensions` and `MimeTypes` throw `NotImplementedException` on your own codec unless overridden. |
| `ContainerFormat` | property | `Guid` (read-only) | The identifier of the file format. `ContainerFormat` throws `NotImplementedException` on your own codec unless overridden. |
| `Author`, `Version`, `SpecificationVersion` | property | `Author`: `string` (read-only)<br>`Version`: `Version` (read-only)<br>`SpecificationVersion`: `Version` (read-only) | `Microsoft` or `Microsoft Corporation`, and 1.0.0.0. `Author`, `Version` and `SpecificationVersion` throw `NotImplementedException` on your own codec unless overridden. |
| `DeviceManufacturer`, `DeviceModels` | property | `string` (read-only) | Empty for built-in codecs. `DeviceManufacturer` and `DeviceModels` throw `NotImplementedException` on your own codec unless overridden. |
| `SupportsAnimation` | property | `bool` (read-only) | `true` for GIF. `SupportsAnimation` throws `NotImplementedException` on your own codec unless overridden. |
| `SupportsLossless` | property | `bool` (read-only) | `false` for JPEG only. `SupportsLossless` throws `NotImplementedException` on your own codec unless overridden. |
| `SupportsMultipleFrames` | property | `bool` (read-only) | `true` for GIF, TIFF, ICO and JPEG XR. `SupportsMultipleFrames` throws `NotImplementedException` on your own codec unless overridden. |

</details>

<details>
<summary><code>WmpBitmapEncoder</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ImageQualityLevel` | property | `float` | 0 to 1, default 0.9. Outside that range throws `ArgumentOutOfRangeException`. |
| `Lossless` | property | `bool` | Keeps every pixel. Default `false`. |
| `UseCodecOptions` | property | `bool` | Uses the detailed settings below in place of `ImageQualityLevel`. Default `false`. |
| `QualityLevel` | property | `byte` | Detailed quality, default 10. 0 throws `ArgumentOutOfRangeException`. |
| `AlphaQualityLevel` | property | `byte` | Alpha quality, default 1. |
| `SubsamplingLevel` | property | `byte` | Color detail, 0 to 3, default 3. A value over 3 throws `ArgumentOutOfRangeException`. |
| `OverlapLevel` | property | `byte` | Block smoothing, 0 to 2, default 1. A value over 2 throws `ArgumentOutOfRangeException`. |
| `ImageDataDiscardLevel`, `AlphaDataDiscardLevel` | property | `byte` | Data to drop. Maximum 3 and 4. `ImageDataDiscardLevel` over 3 or `AlphaDataDiscardLevel` over 4 throws `ArgumentOutOfRangeException`. |
| `HorizontalTileSlices`, `VerticalTileSlices` | property | `short` | Split the picture into tiles. 0 to 4096. A `HorizontalTileSlices` or `VerticalTileSlices` value outside that range throws `ArgumentOutOfRangeException`. |
| `FrequencyOrder` | property | `bool` | Orders data by detail. Default `true`. |
| `InterleavedAlpha` | property | `bool` | Stores alpha with the color. Default `false`. |
| `Rotation`, `FlipHorizontal`, `FlipVertical` | property | `Rotation`: `Rotation`<br>`FlipHorizontal`: `bool`<br>`FlipVertical`: `bool` | Turn or mirror the picture. |
| `CompressedDomainTranscode` | property | `bool` | Limit: RPF stores it but does not use it. Default `true`. |
| `IgnoreOverlap` | property | `bool` | Limit: RPF stores it but does not use it. Default `false`. |

</details>

For a new file, use `PngBitmapEncoder` or `JpegBitmapEncoder`. JPEG XR is rarely used. RPF supports it because WPF has it.

> [!WARNING]
> **Watch out: an encoder saves only once.** A second `Save` throws `InvalidOperationException`. Create a new encoder for each file.

> [!WARNING]
> **Watch out: `BitmapEncoder.Create` with an unknown format.** It returns an encoder that cannot save. `Save` then throws `NotSupportedException`.

## Metadata

Metadata is information stored beside the pixels, such as the camera or the date taken. A query is a text path to one item, such as `/tEXt/{str=Title}`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapMetadata` | class | Reads and writes metadata. | `GetQuery`, `SetQuery`, `ContainsQuery`, `RemoveQuery`, `Title`, `DateTaken` |
| `InPlaceBitmapMetadataWriter` | class | Updates metadata inside an existing file. | `TrySave`, `SetQuery` |
| `BitmapMetadataBlob` | class | Holds a block of raw metadata bytes. | `GetBlobValue` |
| `IImageContainerOnLoadValidator` | interface | Lets a host check a file when a decoder loads it with `OnLoad`. RPF adds this type. | `ValidateOnLoad` |

<details>
<summary><code>BitmapMetadata</code> members</summary>

A query is a text path. It must start with `/`, or the call throws `NotSupportedException`. Changing read-only metadata throws `InvalidOperationException`. The named properties can throw `NotSupportedException` for a format that does not hold them, and `ArgumentNullException` for a `null` value. `DateTaken` differs, as its row says.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BitmapMetadata` | constructor | `BitmapMetadata(string containerFormat)` | Creates empty metadata. The `BitmapMetadata` constructor throws `ArgumentException` for an unknown format name. |
| `ApplicationName`, `Title`, `Subject`, `Comment`, `Copyright` | property | `string` | Text about the picture. `ApplicationName`, `Title`, `Subject`, `Comment` and `Copyright` can throw `NotSupportedException` for a format that does not hold them, and `InvalidOperationException` when set on read-only metadata. |
| `Author`, `Keywords` | property | `ReadOnlyCollection<string>` | Lists of names and search words. `Author` and `Keywords` can throw `NotSupportedException` for a format that does not hold them, and `InvalidOperationException` when set on read-only metadata. |
| `CameraManufacturer`, `CameraModel` | property | `string` | The camera that took the picture. `CameraManufacturer` and `CameraModel` can throw `NotSupportedException` for a format that does not hold them, and `InvalidOperationException` when set on read-only metadata. |
| `DateTaken` | property | `string` | When it was taken. `DateTaken` can throw `NotSupportedException` for a format that does not hold it, and `InvalidOperationException` when set on read-only metadata. Setting text that is not an invariant-culture date throws `FormatException`. Setting `null`, or a date before the year 1601, throws `ArgumentOutOfRangeException`. Reading a stored date before the year 1601 also throws `ArgumentOutOfRangeException`. |
| `Rating` | property | `int` | A star rating number. `Rating` can throw `NotSupportedException` for a format that does not hold it, and `InvalidOperationException` when set on read-only metadata. A value below 0 or above 65535 throws `OverflowException`. |
| `Format` | property | `string` (read-only) | The file format name. |
| `Location` | property | `string` (read-only) | The query path of this block inside its parent. |
| `IsReadOnly`, `IsFixedSize` | property | `bool` (read-only) | Say if it can change. |
| `ContainsQuery`, `GetQuery` | method | `bool ContainsQuery(string query)`<br>`object GetQuery(string query)` | Test for an item, or read it. Throw `ArgumentNullException` for `null`. `GetQuery` also throws `NotSupportedException` for a query it cannot use, `IOException` for an unknown metadata block and `ArgumentException` for an unknown GIF field. |
| `SetQuery`, `RemoveQuery` | method | `void SetQuery(string query, object value)`<br>`void RemoveQuery(string query)` | Write or remove an item. Throw `ArgumentNullException`, `NotSupportedException` or `InvalidOperationException`. `SetQuery` and `RemoveQuery` throw `ArgumentException` for an unknown GIF field or wrong value type, and `IOException` for an unknown GIF block. `SetQuery` throws `FileFormatException` if you replace a whole GIF block. |

</details>

> [!IMPORTANT]
> **Limit: not every metadata path works.** Some queries, policies and removals throw `NotSupportedException`. In-place writing works for JPEG, PNG, TIFF and GIF files only.

## Color profiles

A color profile says what the numbers in a picture mean on a real device. The `ColorContext` class in [System.Windows.Media](system-windows-media.md) holds one.

> [!IMPORTANT]
> **Limit: some profiles are not supported.** `ColorConvertedBitmap` throws `NotSupportedException` for profiles or pixel formats it cannot convert.

## See also

- [Images and bitmaps](../graphics/images-and-bitmaps.md)
- [Image](../controls/image.md)
- [Drawings and visuals](../graphics/drawings-and-visuals.md)
- [System.Windows.Media](system-windows-media.md)
