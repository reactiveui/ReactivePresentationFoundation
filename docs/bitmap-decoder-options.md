# Bitmap decoder creation options, stream lifetime and embedded color profiles

Verified on Linux. Not verified on Windows or macOS. The behaviour of native WIC was not available for comparison; the rules below are taken from the WPF 11.0.0 sources (`BitmapDecoder.cs`, `BitmapFrameDecode.cs`, `BitmapSource.cs`, `StreamAsIStream.cs`) and every place where those sources do not settle the behaviour is named.

## When frames are decoded

`BitmapDecoder.Create(Stream | Uri, createOptions, cacheOption)` reads the encoded bytes at once (up to 32 MiB) and identifies the container. As in WPF (`BitmapDecoder.Initialize`), the frames are set up at creation only when the cache option is `OnLoad` and `DelayCreation` is not set. In every other case the host decodes the frames when `Frames` is first read, so a decode error of a corrupt image surfaces there and not at creation. `Frames` is created once and returns the same collection afterwards.

Data that none of the built-in signatures (BMP, GIF, JPEG, PNG, TIFF, ICO, JPEG XR) recognizes is decoded at creation whatever the options say. The registered `IImageFrameDecoder` may support more formats (for example WebP), so RPF does not reject unknown data by itself and the decoder host decides which exception an unknown, empty or truncated image produces.

The showcase's inspection gallery demonstrates `DelayCreation` with an in-memory PNG: the first action prepares the decoder and the second reads and displays its first frame. On Fedora 45, the gallery smoke test verifies both stages and the decoded pixels; the Windows WPF showcase cross-builds, but the workflow has not been run on Windows.

The Skia host also decodes classic TIFF files containing uncompressed, chunky 8-bit RGB or straight-alpha RGBA strips, including multiple strips and frames in either byte order. It produces frozen BGRA32 snapshots and validates strip ranges before allocating pixels. Compressed, tiled, indexed, grayscale, planar, associated-alpha and other TIFF layouts remain unsupported; `PreservePixelFormat`, detailed DPI equivalence and malformed-data diagnostics are not verified against WPF. Fedora tests cover RPF encoder round trips, a big-endian multi-strip fixture and malformed input. The gallery exercises TIFF encoding, decoding and an in-place metadata edit; its WPF target cross-builds but has not been run on Windows.

Not implemented (the WPF sources do not decide them, or they depend on the host):

- The exceptions WPF gives for empty, truncated and unknown data come from the native WIC error codes (`WINCODEC_ERR_COMPONENTNOTFOUND`, `WINCODEC_ERR_BADHEADER`) that the managed sources only forward. RPF keeps what the host throws.
- `BitmapCacheOption.None` has no observable effect because decoded frames are always independent snapshots.
- `BitmapCreateOptions.PreservePixelFormat` is applied by the host decoder (covered by the Skia decoder tests); `IgnoreImageCache` removes the image cache entry of the URI (see "Image cache" below).
- `IgnoreColorProfile` only controls whether WPF converts the pixels with the embedded profile. RPF never applies the profile while decoding, so the option changes nothing. `BitmapFrame.ColorContexts` is not affected by it, as in WPF (`BitmapFrameDecode.ColorContexts` reads the codec regardless of the options).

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

`CachedBitmap(source, createOptions, cacheOption)` takes a snapshot of the pixels of an initialized source at construction. In WPF (`CachedBitmap.cs`) the two options are stored, `IsSourceCached` is derived from the cache option, clones of an `OnDemand` cache become `OnLoad`, and a `BitmapFrame` source is cached through the codec with the creation options. RPF frames and snapshots are always independent copies, so none of these has an observable effect on the public surface and the options are accepted and ignored. Pixel format and color conversion with the creation options (`IgnoreColorProfile`, `PreservePixelFormat`) depend on the decoder host and are not applied by the cache.

## Image cache

`BitmapImage` has the process image cache of WPF (`ImagingCache`): a `BitmapImage` that was decoded from a local file, resource or package URI is entered in a table keyed by the resolved URI, held weakly (as WPF does, so that the bits are not kept alive by the cache), at most 300 entries. A second `BitmapImage` of the same URI takes the decoded data of the first and decodes nothing when the first is still alive, on the same thread, and `SourceRect`, `DecodePixelWidth`, `DecodePixelHeight`, `Rotation`, `IgnoreColorProfile` and `PreservePixelFormat` are equal (WPF compares the first five; `PreservePixelFormat` is added because RPF keeps native pixels with it). `BitmapCreateOptions.IgnoreImageCache` removes the entry of the URI and decodes again. Images from a stream, HTTP downloads and images whose decode failed are not entered. The WPF decoder cache (`BitmapDecoder` objects by URI) has no counterpart, because RPF decoders are not kept.

`BitmapSource.Format`, `Palette` and the pixel copy of a snapshot that holds only encoded bytes decode them with the registered image decoder on first use instead of throwing `NotSupportedException`; they still throw when no decoder is registered, the decoder rejects the data or the size differs.

`BitmapImage.UriCachePolicy` is applied to the HTTP request of a download as request cache directives: `BypassCache` and `Reload` send `Cache-Control: no-cache` and `Pragma: no-cache`, `NoCacheNoStore` adds `no-store`, `Revalidate` and the HTTP `Refresh` level send `max-age=0`, and `HttpRequestCachePolicy` sends its `MaxAge`, `MinFresh` and `MaxStale`. `CacheOnly` fails the download with a `WebException` (`CacheEntryNotFound`) because RPF keeps no download cache. An intermediate HTTP cache decides what it does with the directives.

`BitmapCacheOption` is not implemented beyond what was there: the bytes are read and the pixels are decoded when `EndInit` runs for every option, so `OnDemand` and `Default` do not defer decoding and `None` keeps the decoded snapshot like the others.

## Damaged data in a BitmapImage

`BitmapImage` reports damaged data of a known container format through `BitmapSource.DecodeFailed` and shows a one pixel transparent image, as WPF does, instead of throwing from `EndInit` (unless the cache option is `None`); `Image.ImageFailed` follows from it. Data of no known format still throws. See [small-parity-fixes.md](small-parity-fixes.md).

Verified on Linux. Not verified on Windows or macOS.
