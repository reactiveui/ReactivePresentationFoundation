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
- Not available: `Bgr555`, `Bgr565`, `Bgr101010`, packed gray and indexed destinations (`NotSupportedException`). The sRGB handling of float samples around a profile is an assumption. The pixel formats WIC accepts as destinations, and its check order for profile classes, were not available to compare against; the rules above are inferred from the existing oracle tests.

`ColorConvertedBitmapExtension` converts the first frame to `Bgra32` and then colour converts it, returning the intermediate bitmap on `FileFormatException`; RGB lookup table profiles now convert, and GRAY or CMYK profiles take the fallback. `FormatConvertedBitmap` is unchanged.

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
