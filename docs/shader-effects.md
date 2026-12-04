# Pixel shader effects

`ShaderEffect` and `PixelShader` run compiled Direct3D 9 pixel shaders on every platform. The shaders run in a managed, Native AOT compatible shader machine in `RPF.PresentationCore` (internal types in `RPF.Presentation.Shaders`), on the CPU, with no GPU and no HLSL compiler. The Skia renderer hands the machine the rendered pixels of an element.

Verified on Linux. Not verified on Windows or macOS.

## What runs

- Input: the bytecode that `fxc` produces for `ps_2_0`, `ps_2_x` and `ps_3_0`, loaded with `PixelShader.UriSource` (a file URI, a pack URI, or a relative URI that is resolved against the application base URI) or `PixelShader.SetStreamSource`.
- Not run: `ps_1_x`, vertex shaders and shader models above 3.0 (the shader is not valid, see below).
- `ShaderRenderMode`: `Auto` and `SoftwareOnly` run the shader. `HardwareOnly` draws the content unchanged, because the upstream documentation says "Require hardware rendering, ignore otherwise" and there is no hardware renderer.
- A shader that is missing, not valid, or that requires hardware rendering leaves the content unchanged. A shader that is not valid also raises `PixelShader.InvalidPixelShaderEncountered` once for each bytecode.
- `RenderCapability.IsShaderEffectSoftwareRenderingSupported` is true. `IsPixelShaderVersionSupported` and `IsPixelShaderVersionSupportedInSoftware` are true for 2.0, 2.1 and 3.0 and false for every other version. `MaxPixelShaderInstructionSlots` is 65,535 for those versions and 0 for the others, which is the number of statements and of executed instructions of one pixel that the machine allows.

## How an effect is rendered

The Skia renderer (`SkiaVisualRenderer.ShaderEffects.cs`) does this for a visual whose `Effect` is a `ShaderEffect` that has a runnable shader:

1. The bounds are the descendant bounds of the visual, grown by `PaddingLeft`, `PaddingTop`, `PaddingRight` and `PaddingBottom`. They are mapped to a pixel grid at the device scale of the canvas, rounded outwards. A grid that is wider or higher than 8,192 pixels or larger than 16 Mi pixels is not run and the content is drawn unchanged.
2. Every sampler register that the shader reads gets a surface of the grid size: the content of the visual for `Effect.ImplicitInput` and for a register no property has set (that is the default value of a sampler property), or the brush of the property (`ImageBrush`, `VisualBrush` or `BitmapCacheBrush`) filling the whole grid. A sampler property set to null reads transparent black with an alpha of one, as Direct3D defines for a sampler without a texture.
3. `RPF.Presentation.ShaderEffectExecutor` (an RPF addition, in the RPF namespace, because the renderer is a separate assembly) runs the shader for every pixel of the grid and returns premultiplied BGRA pixels.
4. The output is drawn where the content was, so the effect applies before the opacity, the opacity mask and the clip of the element.

Changing a constant property, a sampler brush, a padding or the shader raises the changed event of the effect, which invalidates the element like any effect property. `UpdateShaderValue` runs the property changed callback again with the current value, as it does in WPF.

## Registers

| Register | Source |
| --- | --- |
| `c#` | `def` in the shader, replaced by the effect property registered with `PixelShaderConstantCallback(#)`. Types: `double`, `float`, `Color` (channels divided by 255), `Point`, `Size`, `Vector` (x, y, 1, 1), `Point3D`, `Vector3D` (x, y, z, 1), `Point4D`. A scalar fills all four components. |
| `i#`, `b#` | `defi` and `defb`, replaced by properties of the integer types and `bool` (ps_3_0 only, as in WPF). |
| `s#` | The sampler properties registered with `RegisterPixelShaderSamplerProperty`. WPF allows registers 0 to 3 for ps_2_0 and 0 to 7 for ps_3_0 and so does this. |
| `t0` (ps_2_0), `v#` declared as `texcoord0` (ps_3_0) | The texture coordinate of the pixel: x = (column + 0.5) / width, y = (row + 0.5) / height over the grid, z = 0, w = 1. Other texture coordinate and colour inputs are zero. |
| `vPos` | (column, row, 0, 1) of the pixel in the grid; the register has no half pixel offset, as in Direct3D 9. `vFace` is 1. |
| `DdxUvDdyUvRegisterIndex` | Float register (1 / width, 0, 0, 1 / height), which is (ddx(u), ddx(v), ddy(u), ddy(v)) as the `ShaderEffect.DdxUvDdyUvRegisterIndex` page of the WPF documentation defines it: the change of the texture coordinate for a step of one pixel, because the grid is axis aligned. |
| `oC0` | The colour of the pixel. `oC1` to `oC3` (ps_3_0) and `oDepth` are accepted and ignored. |

The register limits and messages of `ShaderEffect` follow WPF (ports of `UpdateShaderConstant`, `UpdateShaderSampler`, `DetermineShaderConstantType` and the conversions from `ShaderEffect.cs`). A ps_2_0 shader cannot be set while ps_3_0 only registers are in use.

## Sampling and alpha

- Textures and the output are premultiplied alpha, as WPF defines for effects. A colour that is above the alpha in the output is limited to the alpha, so that the pixel stays valid.
- Addressing is clamp. `SamplingMode.NearestNeighbor` reads the texel that contains the coordinate. `Bilinear` and `Auto` blend the four neighbouring texels around the coordinate (texel centres at half integers), in premultiplied space.
- `texldp` divides the coordinate by its last component. `texldb`, `texldl` and `texldd` select a mip level: `texldl` uses the fourth component of the coordinate, `texldb` the level the pixel step of the surface selects plus the fourth component, and `texldd` the level of the footprint of the two gradient sources (base two logarithm of the larger footprint in texels, zero below one texel). The levels are a 2 x 2 box filter chain built on first use per sampler. A bilinear sampler blends the two levels around a fractional level, a nearest sampler reads the nearest level.
- `texkill` discards the pixel when any of the first three components of its register is negative; the pixel is transparent black.

## Instruction coverage

| Instruction | ps_2_0 | ps_2_x | ps_3_0 | Notes |
| --- | --- | --- | --- | --- |
| `mov add sub mul mad min max abs frc` | yes | yes | yes | |
| `slt sge cmp lrp` | yes | yes | yes | |
| `cnd` | yes | yes | yes | Per component, greater than one half, as documented for ps 1.x; fxc does not emit it for ps_2_0. |
| `rcp rsq exp log pow` | yes | yes | yes | Scalar from the replicate swizzle; rcp and rsq of zero give infinity, log of zero the most negative float, `pow` takes the absolute value of the base. |
| `dp3 dp4 dp2add crs nrm` | yes | yes | yes | `nrm` of a zero vector gives the largest float. |
| `m3x2 m3x3 m3x4 m4x3 m4x4` | yes | yes | yes | Rows are consecutive constant registers. |
| `lit dst sgn` | yes | yes | yes | `sgn` is a vertex shader instruction in Direct3D and is accepted. |
| `sincos` | yes | yes | yes | The constants of the ps_2_0 form are read and ignored: the exact sine and cosine are computed. |
| `dsx dsy` | no | yes | yes | Difference over the 2 x 2 quad of the pixel: right minus left for `dsx` and bottom minus top for `dsy`. A shader that uses them runs in quads (see below). |
| `texld texldp texldb` | yes | yes | yes | Plain sampling, see above. |
| `texldl`, `texldd` | no | `texldd` | yes | Explicit level of detail and gradients, see above. |
| `texkill` | yes | yes | yes | |
| `if if_comp else endif` | no | yes | yes | Dynamic and static conditions. |
| `rep endrep loop endloop break break_comp` | no | yes | yes | Up to 4 nested loops, as Direct3D. `loop` sets `aL` from `i#` (count, start, step). |
| `call callnz ret label` | no | yes | yes | Up to 16 nested calls. Execution that reaches a label from the main program ends the shader, as subroutines come after the main program. |
| Relative addressing `c[aL+n]`, `v[aL+n]` | no | no | yes | Clamped to the register file. |
| Source modifiers | yes | yes | yes | negate, abs, abs and negate, bias, bx2, complement, x2 and their negations. |
| Destination modifiers | yes | yes | yes | `_sat`, `_pp` (ignored), result shift `_x2 _d2` and other powers of two, write masks. |
| `setp`, predicated instructions, `breakp` | no | yes | yes | `p0` holds four booleans written by `setp` with a comparison and a write mask. A predicated instruction writes only the components where its predicate (with swizzle and `!`) holds; a predicated flow instruction runs when the first predicate component holds. `if`, `callnz` and `breakp` take `p0` as the condition. |
| `mova`, `phase`, `bem` and the ps 1.x texture instructions | no | no | no | Not valid. |
| Cube and volume samplers | no | no | no | Not valid: only `dcl_2d` is supported. WPF cannot reach them either: its sampler properties take a `Brush`, which always produces a 2D texture, so `dcl_cube` and `dcl_volume` are not implemented. |

The format of the bytecode follows the Direct3D shader code format documentation (instruction tokens, destination and source parameter tokens, the `dcl`, `def`, `defi` and `defb` instructions, comment tokens and the end token). The constant table in a comment token is skipped. The instruction semantics follow the pixel shader instruction reference of ps_2_0 and ps_3_0 on learn.microsoft.com (pages `dx9-graphics-reference-asm-ps-instructions-ps-2-0`, `pow - ps`, `lrp - ps`, `nrm - ps`, `crs - ps`, `dp2add - ps`, `cmp - ps`, `cnd - ps`, `sincos - ps`, `rsq - ps`, `rcp - ps`, `log - ps`, `exp - ps`, `frc - ps`, `texkill - ps`, `texld - ps`, `texldl - ps`, `texldb - ps`, `texldp - ps` and `dsx - ps`).

Invalid bytecode (a length that is not a whole number of tokens, an unknown opcode, a register that does not exist in the model, unbalanced `if` or loops, a call of a label that is not defined, truncation, a missing end token and the unsupported features above) is rejected with `InvalidOperationException`; `PixelShader.SetStreamSource` rejects a length that is not a whole number of tokens and a stream that cannot seek with the same exception and message as WPF.

## Performance

`PixelShaderPerformanceTests.FullSurfaceShaderRunsQuickly` runs a colour adjustment shader of 18 executed instructions (a bilinear texture read, `dp3`, `lrp`, `mul`, `mad`, `add`, `max`, `min`, `abs`, `frc`, `cmp` and moves) over a 1024 x 768 surface on a 4 processor Linux machine that other jobs were using at the same time (load average about 4): the fastest of 7 runs took 55 to 64 ms (the first runs of this batch gave 69 ms). One processor needs about 220 ns for a pixel, so the same surface takes about 170 ms on one processor and scales with the processors (3.2 times on this machine). That is above the 30 ms the work was aimed at. What was changed to reduce it: operands are passed by reference instead of copied, a swizzle is one precomputed shuffle, texels are read as 32 bit numbers, the rows run in parallel in chunks, and nothing is allocated per pixel. The per instruction cost (about 10 ns) is dominated by the dispatch through several small methods and was not reduced further; a machine with idle processors will be faster than this measurement. The test only fails above 1,000 ms; it writes its measurement to the file named by the environment variable `RPF_SHADER_PERF_REPORT` when that is set.

## Deviations from Direct3D and WPF

- The arithmetic is 32 bit float on the CPU, so results differ from a GPU in the last bits. Texture reads are not quantised to the precision of a GPU.
- Derivatives work over quads: the four pixels of a 2 x 2 quad run in step while they execute the same instruction, and when branches split them the lanes with the lowest instruction index go first. A derivative then differences the current register values of the other lanes (Direct3D leaves this undefined). Pixels beyond the right and bottom edge of the grid run as helper lanes and are not written. Rows are chunked at even rows for parallel runs, so a quad is never split.
- The mip levels use a 2 x 2 box filter and the level selection is the isotropic one (the larger footprint), not the anisotropic selection of a GPU. A GPU's level of detail is quantised in hardware; here it is computed in float.
- The footprint of `texldb` is computed from the pixel step of the grid (the coordinate registers change by one pixel step), not from the derivatives of the coordinate the shader computed.
- The texture coordinate of the pixel is the pixel centre over the rounded-out pixel grid of the effect bounds, not over the exact bounds, so a rotated or fractionally positioned element differs from WPF by up to a pixel.
- A grid larger than 8,192 pixels in either direction or 16 Mi pixels is not run.
- A sampler register that no property has set reads the element, as it is the default value of the property. WPF's behaviour for such a register was not verifiable.
- `PixelShader.SetStreamSource(null)` clears the shader, as in WPF (it previously threw `ArgumentNullException`), and `PixelShader.UriSource` now loads the bytecode and throws for a source that is neither a file nor a pack URI, as in WPF.
- The renderer-facing type `RPF.Presentation.ShaderEffectExecutor` is public because the Skia renderer is a separate assembly that cannot see internal types of `PresentationCore`. It is in an RPF namespace and does not change the WPF API surface.
- The renderer reruns the shader at every render of the element. A bitmap cache keeps the result until the cache is invalidated.
- Windows and macOS were not verified.

## Rendering bias of blur and drop shadow

`BlurEffect.RenderingBias` and `DropShadowEffect.RenderingBias` are read by the Skia renderer. WPF documents only that `Performance` favours speed and `Quality` favours accuracy, so the mapping is RPF's own:

| Bias | Gaussian blur and drop shadow |
| --- | --- |
| `Quality` | One Gaussian convolution at the resolution of the layer with the standard deviation radius / 3. |
| `Performance` (default) | When the standard deviation is at least 2 local units, the layer is scaled to half resolution, blurred with half the standard deviation and scaled back with linear sampling, which costs a quarter of the samples; narrower blurs use the `Quality` kernel. A drop shadow blurs only its shadow this way and draws the content over it at full resolution. |

`KernelType.Box` blurs are not changed by the bias. The two kernels differ by sampling error at the edges of wide blurs. This is not WPF's kernel: it was not available to compare.

Verified on Linux. Not verified on Windows or macOS.
