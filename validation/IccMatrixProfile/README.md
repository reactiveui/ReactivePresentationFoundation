# ICC matrix/TRC validation

The following unchanged ICC files in `Genuine` are from Clinton Ingram's
[Compact ICC Profiles](https://github.com/saucecontrol/Compact-ICC-Profiles),
released under CC0-1.0. Their SHA-256 hashes are:

- `sRGB-v2-nano.icc`: `72c1355ac9fa7c7e626e1faa30bd4ef89e57a3d039df249f9ca3f0aed98b3c58`
- `AdobeCompat-v2.icc`: `60fb2adecacf82132db0b1c09b303316f3bbd9e2823e7ba096d01627d12d57c9`
- `sRGB-v4.icc`: `c56e1685d888f5edb92fe07f2750f387f8fe8e91b32ff8fb0b56bfbbb9458353`
- `CGATS001Compat-v2-micro.icc`: `73e1ba37d2bad5bab2a964f40a9eed96209666efc067c3322626214bbef234a0`

`CGATS001Compat-synthetic-bidirectional.icc` derives from the CC0 CMYK profile
above. It appends an artificial B2A0 lut16 transform for testing both conversion
directions; it is not a color-accurate printing profile. Its SHA-256 hash is
`d6bbeeecb82de5bdd1e5a298fb8b43fdee56fe563293440fcf678193252e8a67`.

The TUnit reference project targets Windows Desktop runtime 10.0.13 with roll
forward disabled. Its cases load these files using actual WPF and check
native channel preservation and RGB byte results. The original two cases passed locally
on Windows x64. The profiles are also encoded in the foundational portable tests.

Independent color reference values were generated on Linux x64 using LittleCMS
2.16 (`lcms2-2.16-8.fc45.x86_64`), with the supplied source ICC profile,
`cmsCreate_sRGBProfile()` destination, `TYPE_RGB_FLT` input/output, relative
colorimetric intent, and default flags. Input `(0.5, 0.25, 0.75)` produced:

- sRGB nano: `(0.50032258, 0.250120997, 0.750058949)`
- Adobe compatible: `(0.570874274, 0.241195455, 0.768584192)`

For nano, equal-channel inputs `0`, `1/19`, `10/19`, and `1` yielded red
outputs `0`, `0.0508533604`, `0.525764346`, and `1.00000286`. LittleCMS
floating-point output can exceed the nominal range slightly; the RPF foundation
clips its result. Portable tests compare with a documented tolerance, not an
assertion of bit-for-bit equivalence with Windows ICM.

The profile-pair tests additionally compare Adobe-compatible and sampled sRGB
profiles in both directions with LittleCMS 2.16 using `TYPE_RGB_16`, relative
colorimetric intent and default flags. Inputs are quantized to 16 bits for the
reference. The managed transform uses D50 connection-space values directly,
inverts monotone destination curves and rejects singular destination matrices.
It is an internal prerequisite, not yet part of bitmap conversion; the sampled
comparisons do not establish equivalence to WPF or support for LUT profiles.
The same TUnit cases can be published as an isolated Native AOT executable with
`dotnet publish validation/IccProfileTransformAot -r linux-x64 -c Release`.

The v2 specification reserves header bytes 84–99. WPF 10.0.13 accepts these
profiles with a v4-style profile ID in those bytes and with overlapping ignored
description data. The parser permits those compatibility extensions while
validating bounds and the matrix and curve data it consumes. This test does not
establish full ICC, ContextColor, Color, Native AOT or WPF parity.

## Profile-backed colors

`Color.FromValues`, `Color.FromAValues`, and `ContextColor` accept ICC v2/v4 RGB
matrix/TRC profiles supported by the managed parser. Profile URIs are loaded
from files or registered `PackageStore` parts; HTTP and application-resource
profile loading are not implemented. Other profile types, including LUT and
ICC v4 multi-process transforms, remain unsupported.

On Windows, RPF uses Windows ICM with the system sRGB destination profile and
WPF's channel packing and transform flags. Other platforms use the managed D50
to D65 matrix conversion described above; it is an approximation and does not
promise Windows ICM byte-for-byte results. The differential measurements and
reproducible commands are in [CmmDifferential.md](CmmDifferential.md). Results
can also depend on the installed Windows color profile and color-management
implementation. Matching these supported fixtures does not establish full
Color, ICC, ContextColor, or Native AOT parity.
