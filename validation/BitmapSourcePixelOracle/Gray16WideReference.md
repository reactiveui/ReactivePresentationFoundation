# Gray16 wide conversion reference

The Gray16 to Rgb48 and Rgba64 mapping was captured from WPF 10.0.13 on
Windows x64 for every unsigned 16-bit input. Each output RGB channel uses the
same mapped word; Rgba64 uses an opaque alpha word. The mapping was checked
across multiple image dimensions, alpha thresholds and preserved Gray16 PNG
input. Other WPF versions and processor architectures remain unverified.

The portable implementation stores the difference between the mapped word and
the input as a two-bit value: 0 means -1, 1 means 0 and 2 means +1. Four
consecutive input values are packed into each byte, least-significant pair
first. The 16,384 packed bytes have SHA-256
`DB5ACDFF7245AD7DD1AF6B8F7251899777AA92D01BFD37E5FB3A1BA872D3E140` and
are embedded in Brotli-compressed form in `Gray16WideProjection.cs`.

The shared `Gray16WideConversionMatchesEveryWpfSample` TUnit case constructs
the complete input ramp and independently checks the WPF output hashes for both
destination formats. It runs against WPF as well as RPF. Additional cases cover
native source rows, DPI, cloning, cropped copies and preserved PNG decoding.
