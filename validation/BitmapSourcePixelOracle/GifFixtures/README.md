# GIF fixture

`random16.gif` is a 128 by 128 GIF saved by Windows GDI+ from opaque pixels generated with `Random(1234)`. For each sampled value `v` in 0 through 15, the source RGB components were `17*v`, `17*((7*v)%16)` and `17*((11*v)%16)`. GDI+ quantizes the saved palette. WPF 10.0.13 converts the decoded image to BGRA32 with SHA-256 `98E5397FA9605C8B1185634A182B82F16A3C54E6107122A5609DD275378BC98F`.

The varied indices exercise GIF LZW code-width growth and dictionary resets. The contract tests compare the decoded pixels with the WPF result on all platforms.
