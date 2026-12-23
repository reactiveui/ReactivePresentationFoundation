# CMYK display conversion investigation

Windows x64, 23 December 2026, genuine Microsoft.WindowsDesktop.App 11.0.0.
This is investigation evidence; no production behavior or parity claim changes.

`FormatConvertedBitmap(Cmyk32, Bgr32)` does not use the naive multiplicative
CMYK formula currently used by RPF. Independent synthetic samples reproduce
the JPEG XR fmt17 display discrepancy without decoding a JPEG XR image.

| CMYK bytes (hex) | WPF BGR32 bytes (hex) |
| --- | --- |
| 00 BF FF 33 | 29 54 BC FF |
| 00 00 00 FF | 17 17 18 FF |
| FF FF FF FF | 00 00 02 FF |
| 00 80 FF 33 | 2A 76 C3 FF |

The fourth byte is padding in Bgr32. These captures record it but comparison
counts below exclude it.

A Cartesian grid with each C, M, Y and K channel drawn from
`0, 1, 17, 63, 127, 128, 191, 254, 255` contains 6,561 pixels and 19,683
color channels. Create a one-row Cmyk32 BitmapSource at 96 DPI and convert it
with FormatConvertedBitmap to Bgr32. Compare this against ColorConvertedBitmap
using the installed `RSWOP.icm` input and `sRGB Color Space Profile.icm` output
profiles, also targeting Bgr32:

- 13,336 channels are identical.
- 6,347 format-converted channels are lower by exactly one.
- No format-converted channel is greater than its explicit-profile counterpart.
- The naive rounded multiplicative formula differs in 18,589 channels, with
  maximum absolute error 139.

This supports investigating quantization in the implicit conversion. It does
not prove that the implicit transform uses these profiles or that subtracting
one from an explicit ICC result is correct. Explicit ColorConvertedBitmap to
Rgb48 is unsupported on this host (HRESULT 0x88982F80), so it cannot expose the
intermediate precision for this comparison.

The existing `FormatConvertedBitmapMatrixTests.CmykUsesTheNaiveFormula` asserts
RPF's current behavior. Its CMYK-to-RGB expectation is not native WPF evidence:
for its CMYK input `00 BF FF 33`, native WPF Bgr32 is `29 54 BC FF`, whereas
RPF expects BGRA `00 33 CC FF`. Changing those expectations without implementing
the transform would only introduce a known failure.

No system profile, sampled profile table, or image-specific correction is
included. A portable default CMYK transform and matching quantization remain
unresolved. Windows native captures were taken; Linux, macOS and Native AOT
were not verified for this investigation. No executable behavior changed, so
there is no timing, CPU-profile or allocation claim.
