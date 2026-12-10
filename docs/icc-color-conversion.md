# Managed ICC colour conversion

RPF contains a managed, Native AOT compatible colour management module under `src/RPF.PresentationCore/Media/Icc`. All types are internal. It is a pipeline of small stages that converts normalized device values between two ICC profiles through the D50 XYZ profile connection space.

## Status

Implemented and tested:

- Reading ICC version 2 and 4 profiles of the classes input (`scnr`), display (`mntr`), output (`prtr`) and colour space (`spac`).
- Data colour spaces GRAY, RGB and CMYK; connection spaces XYZ and Lab.
- Gray profiles with a `kTRC` curve, RGB matrix/TRC profiles (`rXYZ`, `gXYZ`, `bXYZ`, `rTRC`, `gTRC`, `bTRC`), and lookup-table profiles using `A2B0`-`A2B2` and `B2A0`-`B2A2` with the tag types `mft1` (lut8), `mft2` (lut16), `mAB ` (lutAToB) and `mBA ` (lutBToA).
- Curves: identity, gamma and sampled `curv`, and the five `para` functions.
- Lookup tables with one, three or four inputs and one to four outputs. Three inputs use tetrahedral interpolation. Four inputs interpolate linearly between two tetrahedral slices along the first channel. One input interpolates linearly.
- Transforms between any pair of the profile classes above. A CMYK profile can be a source; as a destination it needs a `B2A` tag.

## ColorConvertedBitmap

`ColorConvertedBitmap` uses the module as follows. Validation order: the default destination format is rejected first; then the existing gray and CMYK lut16 checks; then the colour space of the source profile must match the source pixels and the colour space of the destination profile must match the destination format (`FileFormatException`, "Bitmap color context is not valid."); packed gray sources (`BlackWhite`, `Gray2`, `Gray4`) with a gray profile throw `NotSupportedException`; destination formats outside the list below throw `NotSupportedException`.

- Sources: `Gray8`, `Gray16`, `Gray32Float`, `Rgb48`, `Rgba64`, `Prgba64`, `Rgb128Float`, `Rgba128Float`, `Prgba128Float` and `Cmyk32` are read natively; every other raw or decoded 8-bit source (`Bgr24`, `Rgb24`, `Bgr32`, `Bgra32`, `Pbgra32`, indexed, `Bgr565`) is read as straight BGRA.
- Destinations: `Bgra32`, `Pbgra32`, `Bgr32`, `Bgr24`, `Rgb24`, `Gray8`, `Gray16`, `Gray32Float`, `Rgb48`, `Rgba64`, `Prgba64`, `Rgb128Float`, `Rgba128Float`, `Prgba128Float` and `Cmyk32`. Float samples are encoded with the sRGB transfer function before the profile and decoded after it, and premultiplied samples are un-premultiplied before and premultiplied after it (in linear light for `Prgba128Float`); `Cmyk32` has four ink channels and no alpha. Alpha is carried through; formats without alpha drop it; `Pbgra32` is associated with `(c * a + 127) / 255` after rounding, as before.
- RGB to RGB with an 8-bit RGB destination uses the matrix converter when both profiles are matrix/TRC profiles (results unchanged), the managed pipeline for other RGB profiles, and on Windows the system color manager with the managed code as the fallback when it cannot build a transform. Gray, 16-bit and gray-destination conversions always use the managed pipeline, also on Windows.
- Packed RGB destinations `Bgr555`, `Bgr565` and `Bgr101010` are converted through a 16-bit RGB intermediate (`Rgb48` layout, managed pipeline on every platform) and then packed with the shared row codec, which rounds each channel to nearest (`round(v * maximum)`, maximum 31, 63 for the green of `Bgr565`, and 1023). Alpha is dropped. The Microsoft documentation of `IWICColorTransform::Initialize` lists these formats as supported destinations, which is the source for accepting them; the rounding rule (nearest, from 16-bit precision) is not documented and is unconfirmed against WIC.
- Not available: packed gray (`BlackWhite`, `Gray2`, `Gray4`) and indexed destinations (`NotSupportedException`). The documented list of `IWICColorTransform::Initialize` (page "IWICColorTransform::Initialize", Microsoft Learn) names, for the WPF formats, `Gray8`, `Gray16`, `Bgr555`, `Bgr565`, `Bgr24`, `Rgb24`, `Bgr32`, `Bgra32`, `Pbgra32`, `Bgr101010`, `Cmyk32`, `Rgba64` and `Prgba64`. RPF additionally accepts `Rgb48`, `Gray32Float`, `Rgb128Float`, `Rgba128Float` and `Prgba128Float` (the page does not list them, so WIC may reject them; what it throws is unknown) and keeps them as an additive superset. The sRGB handling of float samples around a profile is an assumption. The exception WIC raises for packed gray and indexed destinations, and its check order for profile classes the managed reader rejects (`link`, `abst`, `nmcl`; the reader throws `NotSupportedException`, and `FormatException` for a malformed profile), were not available from any source; the rules above are inferred from the existing oracle tests.

`ColorConvertedBitmapExtension` converts the first frame to `Bgra32` and then colour converts it, returning the intermediate bitmap on `FileFormatException`; RGB lookup table profiles now convert, and GRAY or CMYK profiles take the fallback. `FormatConvertedBitmap` is unchanged.

## Profile locations

`new ColorContext(Uri)` reads a profile from a file URI, an HTTP or HTTPS URI, a registered package part, an application resource or content file (`pack://application:,,,/`, including `;component` and assembly-qualified forms) and, new in this batch, a file beside the application through `pack://siteoforigin:,,,/` (the folder of the application, as for `PackWebRequest`; a part that leaves the folder is not found). A missing site-of-origin file raises `FileNotFoundException` with the part path; a file that is not a profile raises the same invalid-profile `COMException` as other locations. WPF reaches every location through `WpfWebRequestHelper`. An `ftp:` URI is read by `MS.Internal.FtpDownload` (`src/RPF.PresentationCore/Net/FtpDownload.cs`), a small managed FTP client, because `FtpWebRequest` is obsolete in .NET and RPF does not suppress that: it logs in with the user name and password of the address (anonymous otherwise), sets binary type, opens a passive data connection (`EPSV`, then `PASV` when the server does not answer it with 229) to the address of the control connection, and sends `RETR` with the path relative to the login directory (RFC 1738). A server that cannot be reached raises `WebException` with `ConnectFailure`; an unexpected reply raises `WebException` with `ProtocolError` and the text `The remote server returned an error: (550) ...` like `FtpWebRequest`. It does not use TLS (`ftps`), a proxy, the request cache policy or active mode; other schemes raise `NotSupportedException`. `ColorConvertedBitmapExtension` resolves its three tokens against the `IUriContext` base URI with `new Uri(baseUri, token)`, so relative forms (`profile.icc`, `../profile.icc`, `/profile.icc`) follow the base URI. The image is read by `BitmapDecoder.Create` (and `BitmapImage`), which now also accept `pack://siteoforigin:,,,/` images and `ftp:` images, with the errors named above.

Compiled XAML (BAML) loading of the extension, strict Native AOT of the FTP client and the TLS configurations of the HTTPS path are not verified.

Component resolution compares assembly identities as WPF's `SafeSecurityHelper.GetLoadedAssembly` does (name ignoring case, optional version, invariant culture, optional public key token; the most recently loaded match wins) and falls back to `Assembly.Load`. RPF opens a new `ResourceManager` for each request, so it has no equivalent of WPF's `ResourceContainer` cache keyed by lowercase name, version and token; consequently it has no cache collisions, and a later load of an assembly with the same name replaces an earlier one exactly as WPF's assembly-load handler does for the unqualified key.

## Stages

Each stage implements `IIccStage` and converts a run of pixels per call; there is no virtual call per pixel.

| Stage | Purpose |
| --- | --- |
| `IccCurveStage` | per-channel curve, or the inverse of a monotone curve (sampled at 4096 points, searched with interpolation) |
| `IccMatrixStage` | 3x3 matrix with offsets |
| `IccClutStage` | n-input lookup table |
| `IccPcsStage` | normalized lookup table encoding to XYZ and back: XYZ (`u1Fixed15`), Lab version 4 / eight-bit, and the legacy sixteen-bit Lab encoding that `mft2` keeps in version 4 profiles |
| `IccGrayStage` | linear gray to a neutral XYZ (or L* when the connection space is Lab) and back |
| `IccClampStage` | clips device outputs to 0..1 |

`IccProfileStages.Read` builds the stages of one profile (`ToPcs`, `FromPcs`), `IccTransform.Create` joins the source `ToPcs` and the destination `FromPcs`, and `IccTransform.Convert` runs float or eight-bit pixels in chunks of 256 pixels with pooled buffers.

## Rendering intents and tag choice

WPF creates its transform with the perceptual intent for both profiles and the relative colorimetric flag (`ColorTransformHelper`). The managed reader therefore uses `A2B0`/`B2A0` first and falls back to `A2B1`, then `A2B2`, when a tag is missing; the intent number can be passed to `IccProfileStages.Read` and selects the tag first. The intent field of the profile header is not used. Lookup tags take precedence over matrix/TRC tags.

There is no black point compensation. A gray or matrix profile maps black to black and white to the D50 white; lookup-table profiles map as their tables define. Chromatic adaptation is not applied: matrix colorants and lookup tables are already relative to D50, and the `chad` tag is only needed for absolute colorimetric conversion, which WPF does not use.

## Errors

A malformed profile (truncated tag table, tags or elements outside the profile, bad grid or table sizes) throws `FormatException`; all reads are checked against the declared profile length. An unsupported version, class, colour space, tag type, input count, singular colorant matrix or nonmonotone destination curve throws `NotSupportedException`. A profile with an unusable inverse can still be a source.

## Differences from the Windows colour system

Not measured. Expect differences of a few code values from different interpolation (tetrahedral here), table resampling of curves and rounding (nearest). Matrix/TRC to matrix/TRC conversion in `IccMatrixProfile` is unchanged.

The profile reading, transform and `ColorConvertedBitmap` conversion tests also run in a [Native AOT fixture](../validation/IccColorAot/README.md) that covers 8-bit, 16-bit, CMYK and floating-point pixel formats; it publishes without trim or AOT warnings and passes on Linux x64 (Windows and macOS were not tested).

Verified on Linux. Not verified on Windows or macOS.
