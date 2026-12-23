# Shader identity coverage comparison

A WPF 11.0.0 Windows x64 process rendered a red 16 by 16 rectangle through a ps_2_0 identity ShaderEffect with SoftwareOnly selected. RenderTargetBitmap used 96 DPI and Pbgra32. The same shader tokens are used by ShaderEffectRenderingTests.

| Rectangle origin | Corner alpha | Top-edge alpha | Interior red |
| --- | --- | --- | --- |
| 0 | 255 | 255 | 255 |
| 0.25 | 143 | 191 | 255 |
| 0.5 | 64 | 128 | 255 |

The portable regression permits a difference of two byte values for antialiasing rounding. This verifies fractional coverage at these positions. It does not verify a rotated grid, computed texture-coordinate gradients, GPU arithmetic or hardware mip selection. ShaderEffect remains in the verification inventory.

Native capture and temporary harness are outside the repository under the shader165 scratch directory. No production behavior changed, so no new performance comparison is applicable.
All 14 ShaderEffectRenderingTests passed without skips on Windows x64 and Fedora 45 x64 Release net11.0. Windows also passed 185 PixelShader and ShaderEffect media tests without skips. macOS remains unverified. MTP coverage inspection was performed on the Windows renderer report. This focused suite does not provide full renderer coverage.
