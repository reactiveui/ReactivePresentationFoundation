# System.Windows.Media.Effects

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.Effects

`System.Windows.Media.Effects` holds types that change how an element looks after it is drawn. Use them for blur, drop shadow and your own color changes.

The [Effects and caching](../graphics/effects.md) guide shows how to use them. Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

## Current effects

Set one of these on the `Effect` property of an element.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Effect` | abstract class | Is the base for current effects. | `ImplicitInput` |
| `BlurEffect` | class | Makes an element soft. | `Radius`, `KernelType`, `RenderingBias` |
| `DropShadowEffect` | class | Draws a shadow behind an element. | `BlurRadius`, `ShadowDepth`, `Direction`, `Color`, `Opacity`, `RenderingBias` |
| `ShaderEffect` | abstract class | Is the base for your own pixel shader effects. | `PixelShader`, `RegisterPixelShaderSamplerProperty`, `PixelShaderConstantCallback`, `UpdateShaderValue`, `PaddingLeft` |
| `PixelShader` | class | Loads a compiled shader file. A pixel shader is a small program that returns the color of one pixel. | `UriSource`, `SetStreamSource`, `ShaderRenderMode`, `InvalidPixelShaderEncountered` |

<details>
<summary><code>Effect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ImplicitInput` | property | `static Brush` (read-only) | A brush that stands for the element's own picture. Use it as a shader input. |
| `EffectMapping` | protected property | `GeneralTransform` (read-only) | Maps points through an effect that moves pixels. Default is no change. Limit: RPF does not call it. |

</details>

<details>
<summary><code>DropShadowEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BlurRadius` | property | `double` | How soft the shadow is. The default is `5`. |
| `Direction` | property | `double` | The angle of the shadow in degrees. The default is `315`. |
| `Opacity` | property | `double` | How solid the shadow is. The default is `1`. |

</details>

<details>
<summary><code>PixelShader</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UriSource` | property | `Uri` | The compiled shader file. The default is `null`. |
| `ShaderRenderMode` | property | `ShaderRenderMode` | Where it runs. The default is `Auto`. |
| `SetStreamSource` | method | `void SetStreamSource(Stream source)` | Loads from a stream. Throws `InvalidOperationException` for a stream that cannot seek, or a length that is not a multiple of 4 bytes. |

</details>

<details>
<summary><code>ShaderEffect</code> members</summary>

All members are for your derived class.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PixelShader` | protected property | `PixelShader` | The compiled shader. Default `null`. |
| `RegisterPixelShaderSamplerProperty` | protected method | `static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName, Type ownerType, int samplerRegisterIndex)`<br>`static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName, Type ownerType, int samplerRegisterIndex, SamplingMode samplingMode)` | Registers a brush property that feeds a shader sampler. The default brush is `ImplicitInput` and the default sampling `Auto`. |
| `PixelShaderConstantCallback` | protected method | `static PropertyChangedCallback PixelShaderConstantCallback(int floatRegisterIndex)` | Makes a callback that copies a property value into a number register. |
| `PixelShaderSamplerCallback` | protected method | `static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex)`<br>`static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex, SamplingMode samplingMode)` | Makes a callback that copies a brush into a sampler register. |
| `UpdateShaderValue` | protected method | `void UpdateShaderValue(DependencyProperty dp)` | Sends the current value of a property to the shader. |
| `PaddingLeft`, `PaddingTop`, `PaddingRight`, `PaddingBottom` | protected property | `double` | Extra drawing space around the element. Default 0. A negative value throws `ArgumentOutOfRangeException`. |
| `DdxUvDdyUvRegisterIndex` | protected property | `int` | The register that receives the size of one pixel. Default -1, meaning none. |

</details>

## Effect options

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `KernelType` | enum | Chooses the blur shape. | Values: `Gaussian`, `Box` |
| `RenderingBias` | enum | Chooses speed or quality for blur and shadow. | Values: `Performance`, `Quality` |
| `SamplingMode` | enum | Says how a shader reads pixels between pixel centers. | Values: `NearestNeighbor`, `Bilinear`, `Auto` |
| `ShaderRenderMode` | enum | Chooses where a shader runs. | Values: `Auto`, `SoftwareOnly`, `HardwareOnly` |

> [!IMPORTANT]
> **Limit: shaders run on the processor.** On the `Portable` backend, `HardwareOnly` draws the element unchanged.

## Obsolete bitmap effects

These are the first WPF effects. WPF marks them obsolete, and they do nothing. RPF keeps them so old code builds. Replace `element.BitmapEffect` with `element.Effect`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BitmapEffect` | abstract class | Is the base for the old effects. | `GetOutput` |
| `BlurBitmapEffect` | class | Old blur. Use `BlurEffect`. | `Radius`, `KernelType` |
| `DropShadowBitmapEffect` | class | Old shadow. Use `DropShadowEffect`. | `ShadowDepth`, `Softness`, `Color`, `Noise` (default 0) |
| `OuterGlowBitmapEffect` | class | Old glow around an element. | `GlowColor`, `GlowSize`, `Noise` (grain in the glow) |
| `BevelBitmapEffect` | class | Old raised edge. | `BevelWidth`, `LightAngle`, `EdgeProfile`, `Smoothness` (default 0.2) |
| `EmbossBitmapEffect` | class | Old stamped look. | `LightAngle`, `Relief` |
| `BitmapEffectGroup` | class | Combines old effects. | `Children` |
| `BitmapEffectCollection` | class | Holds old effects. | `Add`, indexer |
| `BitmapEffectInput` | class | Says what area an old effect reads. | `Input`, `AreaToApplyEffect`, `ContextInputSource`, `AreaToApplyEffectUnits` (default `RelativeToBoundingBox`) |
| `EdgeProfile` | enum | Shapes the bevel edge. | Values: `Linear`, `CurvedIn`, `CurvedOut`, `BulgedUp` |

<details>
<summary><code>BitmapEffect</code> members</summary>

Limit: WPF marks these obsolete and RPF draws nothing with them.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GetOutput` | method | `BitmapSource GetOutput(BitmapEffectInput input)` | Returns a copy of the input picture. Throws `ArgumentNullException` for `null` and `InvalidOperationException` for the context input. `GetOutput` throws `ArgumentException` when `input` has no picture. |
| `CreateUnmanagedEffect` | protected method | `SafeHandle CreateUnmanagedEffect()` | A derived class must implement it. The built-in effects return `null`. |
| `UpdateUnmanagedPropertyState` | protected method | `void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)` | A derived class must implement it. It has nothing to update. |
| `CreateBitmapEffectOuter` | protected method | `static SafeHandle CreateBitmapEffectOuter()` | Returns `null`. |
| `InitializeBitmapEffect`, `SetValue` | protected method | `static void InitializeBitmapEffect(SafeHandle outerObject, SafeHandle innerObject)`<br>`static void SetValue(SafeHandle effect, string propertyName, object value)` | Do nothing. |

</details>

<details>
<summary><code>BlurBitmapEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Radius` | property | `double` | The blur size. The default is `5`. |
| `KernelType` | property | `KernelType` | The blur shape. The default is `Gaussian`. |

</details>

<details>
<summary><code>DropShadowBitmapEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Direction` | property | `double` | The shadow angle. The default is `315`. |
| `Opacity` | property | `double` | The shadow strength. The default is `1`. |

</details>

<details>
<summary><code>OuterGlowBitmapEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GlowColor` | property | `Color` | The glow color. The default is `Colors.Red`. |
| `GlowSize` | property | `double` | The glow width. The default is `5`. |
| `Opacity` | property | `double` | The glow strength. The default is `1`. |

</details>

<details>
<summary><code>BevelBitmapEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Relief` | property | `double` | The height of the edge. The default is `0.3`. |

</details>

<details>
<summary><code>EmbossBitmapEffect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Relief` | property | `double` | The depth of the stamp. The default is `0.3`. |

</details>

<details>
<summary><code>BitmapEffectGroup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Children` | property | `BitmapEffectCollection` | The effects. The default is `null`. |

</details>

> [!WARNING]
> **Watch out: old effects show nothing.** Code that sets a bitmap effect compiles, but the element looks the same. `BitmapEffect.GetOutput` returns a copy of the input picture without changes.

## See also

- [Effects and caching](../graphics/effects.md)
- [How RPF draws](../graphics/rendering.md)
- [System.Windows.Media](system-windows-media.md)
