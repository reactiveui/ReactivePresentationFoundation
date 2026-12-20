# Bitmap decoder creation options, stream lifetime and embedded color profiles

Verified on Linux. Not verified on Windows or macOS. The behaviour of native WIC was not available for comparison; the rules below are taken from the WPF 11.0.0 sources (`BitmapDecoder.cs`, `BitmapFrameDecode.cs`, `BitmapSource.cs`, `StreamAsIStream.cs`) and every place where those sources do not settle the behaviour is named.

## When frames are decoded

`BitmapDecoder.Create(Stream | Uri, createOptions, cacheOption)` reads the encoded bytes at once (up to 32 MiB) and identifies the container. As in WPF (`BitmapDecoder.Initialize`), the frames are set up at creation only when the cache option is `OnLoad` and `DelayCreation` is not set. In every other case the host decodes the frames when `Frames` is first read, so a decode error of a corrupt image surfaces there and not at creation. `Frames` is created once and returns the same collection afterwards.

Data that none of the built-in signatures (BMP, GIF, JPEG, PNG, TIFF, ICO, JPEG XR) recognizes is decoded at creation whatever the options say. The registered `IImageFrameDecoder` may support more formats (for example WebP), so RPF does not reject unknown data by itself and the decoder host decides which exception an unknown, empty or truncated image produces.

The showcase's inspection gallery demonstrates `DelayCreation` with an in-memory PNG: the first action prepares the decoder and the second reads and displays its first frame. On Fedora 45, the gallery smoke test verifies both stages and the decoded pixels; the Windows WPF showcase cross-builds, but the workflow has not been run on Windows.

The Skia host decodes classic TIFF files in either byte order, in strips or tiles, chunky or planar, uncompressed or compressed with PackBits, LZW, Deflate, CCITT modified Huffman (2), T.4 (3) and T.6 (4) bilevel coding, or JPEG-in-TIFF (7) with shared `JPEGTables` and YCbCr subsampling. It reads WhiteIsZero and BlackIsZero gray of 1 to 16 bits, palette images, 8- and 16-bit RGB and RGBA with straight or associated alpha, 32-bit floating-point gray, RGB and RGBA, 8-bit CMYK and uncompressed subsampled YCbCr, FillOrder 2, and the horizontal (8- and 16-bit) and floating-point predictors. Old-style JPEG (6), T.4 uncompressed mode and other photometric interpretations, sample formats and bit depths are refused with `NotSupportedException`. `TiffBitmapEncoder` honours every `TiffCompressOption`: a `BlackWhite` frame is written as 1-bit WhiteIsZero data with `Rle`, `Ccitt3`, `Ccitt4`, `Lzw` or `Zip`, and other frames as `Lzw` or `Zip` strips or uncompressed. The chosen output pixel formats, `PreservePixelFormat`, detailed DPI equivalence and malformed-data diagnostics are not verified against WPF. Fedora tests cover RPF encoder round trips, LibTIFF.NET-written fixtures with exact pixel comparison, a big-endian multi-strip fixture and malformed input. The gallery exercises TIFF encoding, decoding and an in-place metadata edit; its WPF target cross-builds but has not been run on Windows.

Not implemented (the WPF sources do not decide them, or they depend on the host):

- Empty, truncated, unknown and closed-stream input give the exceptions of the WIC error codes: empty or unrecognised data is a `NotSupportedException` (`WINCODEC_ERR_COMPONENTNOTFOUND`), damaged data of a known container a `FileFormatException`, a closed stream an `ObjectDisposedException`. The mapping of the other `WINCODEC_ERR_*` codes follows the documented meaning of each code, because `HRESULT.cs` is not part of the WPF sources that RPF is ported from; it is unverified against Windows.
- `BitmapCacheOption.None` for a `BitmapDecoder` skips the colour conversion of the frames; the frames are still independent snapshots.
- `BitmapCreateOptions.PreservePixelFormat` is applied by the host decoder (covered by the Skia decoder tests); `IgnoreImageCache` removes the image cache entry of the URI (see "Image cache" below).
- `IgnoreColorProfile` skips the conversion of the pixels through the embedded profile, as in WPF (see "Colour profiles" below). `BitmapFrame.ColorContexts` is not affected by it, as in WPF.

## Stream lifetime

WPF reads a stream that is read-only and at most 1 MiB, or not seekable, into memory and then ignores it. Other streams (writable ones, or larger than 1 MiB) are read by the codec on demand, and `StreamAsIStream` turns the `ObjectDisposedException` of a closed stream into an HRESULT that the native codec reports; the managed source does not show which exception reaches the caller. RPF therefore keeps its tolerant behaviour: the bytes were read at creation, so frames, pixels and metadata stay usable after the caller closes the stream with every cache option. The only use of the retained stream is the in-place metadata writer, which throws `ObjectDisposedException` from `TrySave` once the stream is closed.

## Embedded color profiles

`BitmapFrame.ColorContexts` of a decoded frame exposes the ICC profile embedded in the file, or `null` when there is none, as WPF does:

| Container | Source of the profile |
| --- | --- |
| JPEG | APP2 `ICC_PROFILE` segments, joined by sequence number; incomplete sets are ignored |
| PNG | the `iCCP` chunk before the image data, inflated with zlib (compression method 0 only, at most 32 MiB) |
| TIFF | tag 34675 of the directory of the frame |

A profile whose ICC header is invalid is omitted. The contexts of embedded profiles have a null `ProfileUri`, as in WPF. `BitmapDecoder.ColorContexts` is unchanged.

The inspection gallery loads `Assets/embedded-profile.png` with `IgnoreColorProfile` and reports its embedded context. The image was generated from the gallery's `profile-gradient.bmp` with the CC0 `sRGB-v2-nano.icc` fixture described in [CmmDifferential.md](../validation/IccMatrixProfile/CmmDifferential.md). The Fedora 45 gallery smoke test compares the extracted profile bytes with that fixture and checks the rendered frame; the Windows WPF showcase cross-builds, but has not been run on Windows.

The PNG `iCCP` chunk is also exposed as the metadata items `/iCCP/ProfileName` and `/iCCP/ProfileData` (the inflated profile bytes, whether or not their ICC header is valid); see `docs/bitmap-metadata-queries.md`.

## Frames of an HTTP download

`BitmapDecoder.Create` with an HTTP or HTTPS URI returns a `LateBoundBitmapDecoder`. The frame a caller obtained while the download was running keeps its identity: when the download completes it exposes the pixels, the `Metadata` and the `ColorContexts` of the downloaded file, like a frame decoded from a local file (covered by `LateBoundDownloadMetadataTests`, which serves a PNG with a `tEXt` title and an `iCCP` profile from a loopback server). The `ColorContexts` of the frame were not updated before.

## CachedBitmap

`CachedBitmap(source, createOptions, cacheOption)` takes a snapshot of the pixels of an initialized source at construction. In WPF (`CachedBitmap.cs`) the two options are stored, `IsSourceCached` is derived from the cache option, clones of an `OnDemand` cache become `OnLoad`, and a `BitmapFrame` source is cached through the codec with the creation options. RPF frames and snapshots are always independent copies, so none of these has an observable effect on the public surface and the options are accepted and ignored. The options act as in WPF: `None` returns the source as it is, any other option converts a `BitmapFrame` that was not colour corrected by its decoder through its first colour context (unless `IgnoreColorProfile`), then converts to the closest rendering format unless `PreservePixelFormat`. A `None` cache is a snapshot, not a live link.

## Image cache

`BitmapImage` has the process image cache of WPF (`ImagingCache`): a `BitmapImage` that was decoded from a local file, resource or package URI is entered in a table keyed by the resolved URI, held weakly (as WPF does, so that the bits are not kept alive by the cache), at most 300 entries. A second `BitmapImage` of the same URI takes the decoded data of the first and decodes nothing when the first is still alive, on the same thread, and `SourceRect`, `DecodePixelWidth`, `DecodePixelHeight`, `Rotation`, `IgnoreColorProfile` and `PreservePixelFormat` are equal (WPF compares the first five; `PreservePixelFormat` is added because RPF keeps native pixels with it). `BitmapCreateOptions.IgnoreImageCache` removes the entry of the URI and decodes again. Images from a stream, HTTP downloads and images whose decode failed are not entered. The WPF decoder cache (`BitmapDecoder` objects by URI) has no counterpart, because RPF decoders are not kept.

`BitmapSource.Format`, `Palette` and the pixel copy of a snapshot that holds only encoded bytes decode them with the registered image decoder on first use instead of throwing `NotSupportedException`; they still throw when no decoder is registered, the decoder rejects the data or the size differs.

`BitmapImage.UriCachePolicy` is applied to the HTTP request of a download as request cache directives: `BypassCache` and `Reload` send `Cache-Control: no-cache` and `Pragma: no-cache`, `NoCacheNoStore` adds `no-store`, `Revalidate` and the HTTP `Refresh` level send `max-age=0`, and `HttpRequestCachePolicy` sends its `MaxAge`, `MinFresh` and `MaxStale`. `CacheOnly` fails the download with a `WebException` (`CacheEntryNotFound`) because RPF keeps no download cache. An intermediate HTTP cache decides what it does with the directives.

`BitmapImage` follows WPF's `BitmapCacheOption` for PNG, JPEG and BMP data whose header is intact (`OnDemand`, `Default` and `None`): `EndInit` reads only the header, so `PixelWidth`, `PixelHeight`, the resolution of PNG and BMP, the format and `IsDownloading` are answered without decoding, and `Freeze` does not decode. A stream that cannot seek, or that is read-only and at most 1 MiB, is copied at `EndInit` and may be closed afterwards; any other stream, and a file larger than 1 MiB, stays open until the first pixel read, and a stream closed by then raises `ObjectDisposedException` (`BitmapDecoder.GetIStreamFromStream`). Damaged pixel data under a valid header raises `DecodeFailed` at the first read and gives the one pixel placeholder. `OnLoad` decodes at `EndInit` and releases the stream. `None` decodes again for every pixel, palette and format request and keeps only the encoded bytes; it uses no image cache. Other containers (GIF, TIFF, ICO, WMP, unknown data) and a damaged header still decode at `EndInit` (open). The JPEG resolution is not read from the header, so `DpiX` and `DpiY` of a JPEG decode first (open).

## Damaged data in a BitmapImage

`BitmapImage` reports damaged data of a known container format through `BitmapSource.DecodeFailed` and shows a one pixel transparent image, as WPF does, instead of throwing from `EndInit` (unless the cache option is `None`); `Image.ImageFailed` follows from it. Data of no known format still throws. See [small-parity-fixes.md](small-parity-fixes.md).

## Colour profiles

`BitmapImage` converts the decoded pixels through the profile embedded in the image (JPEG, PNG, TIFF) to the standard profile of the closest rendering format, as `FinalizeCreation` does, unless `IgnoreColorProfile` is set. `BitmapDecoder` does the same for its frames unless the options carry `IgnoreColorProfile` or the cache option is `None`; such a frame is marked colour corrected so that a `CachedBitmap` of it does not convert twice. A profile that cannot convert (a bad header, a space that does not fit the pixels) leaves the pixels as they are, as WPF does. `BitmapDecoder.ColorContexts` returns null for every built-in container (BMP, GIF, ICO, JPEG, PNG, TIFF and WMP) and throws `NotSupportedException` for a container RPF does not recognize; the profile of an image is a property of its frames. The conversion is done by the managed `ColorConvertedBitmap`, so the pixels can differ from WIC in the last bit.

An opaque colour JPEG or true colour PNG without a `tRNS` chunk gives `Bgr32` instead of `Bgra32`, as the WIC decoders do, unless `PreservePixelFormat` is set. Other formats keep the format of the host snapshot.

## Global properties of the decoders

The page "Creating a Bitmap Decoder" (Windows Imaging Component) lists which global properties each native decoder has: no built-in decoder has a global thumbnail or global color contexts, only the HD Photo decoder has a preview, and only GIF has container metadata. The pages "IWICBitmapDecoder::GetThumbnail", "GetPreview", "GetMetadataQueryReader" and "CopyPalette" give the same answers (the thumbnail is a frame property of JPEG, TIFF and HD Photo; the palette is global only when the image has one, which GIF does). `BitmapDecoder` therefore returns:

| Container | `Metadata` | `Palette` | `Preview` | `Thumbnail` | `ColorContexts` |
| --- | --- | --- | --- | --- | --- |
| BMP, ICO, PNG | `null` | `null` | `null` | `null` | `null` |
| JPEG, TIFF | `null` | `null` | `null` | `null` | `null` |
| GIF | container metadata | global color table, or `null` | `null` | `null` | `null` |
| WMP (JPEG XR) | `null` | `null` | the decoded first frame | `null` | `null` |
| Unknown to RPF | `NotSupportedException` | `NotSupportedException` | `NotSupportedException` | `NotSupportedException` | `NotSupportedException` |

The profile of a JPEG, PNG or TIFF belongs to its frames (`BitmapFrame.ColorContexts`). Earlier RPF versions reported the profile of the first frame as the `ColorContexts` of a JPEG or TIFF decoder; the table in the Microsoft page says WIC has none, and WPF reads `GetColorContexts` of the decoder as is, so the decoder now reports `null`. Where the pages disagree on wording (the `GetThumbnail` remark lists JPEG and TIFF as formats that support thumbnails, which is true of their frames), the decoder table is followed for the decoder and the frame page for `BitmapFrame.Thumbnail`. The JPEG XR preview is the decoded first frame; whether the Windows codec gives a reduced image instead is not verified.

`BitmapCodecInfo` of the built-in decoders lists the MIME types of the codec pages (JPEG `image/jpeg,image/jpe,image/jpg`, TIFF `image/tiff,image/tif`, ICO `image/ico`, HD Photo `image/vnd.ms-photo`) and the container GUIDs of those pages. The author, versions, friendly names, file extension strings and the animation, lossless and multiframe flags of the native codecs are not on the pages; RPF reports the values it had before. A container that RPF does not recognize (for example one that only a custom host decoder reads) has no codec information and reports `NotSupportedException`.

Verified on Linux. Not verified on Windows or macOS.
