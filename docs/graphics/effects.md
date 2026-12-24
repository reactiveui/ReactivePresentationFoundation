# Effects and caching

[Docs](../README.md) > [Graphics](README.md) > Effects and caching

**In one line:** add blur, shadows or color changes to an element, or cache its drawing.

An effect changes how an element looks after it is drawn. Bitmap caching keeps a drawing so WPF does not draw it again.

`Effect` is the current way to do this in WPF.

> [!WARNING]
> **Watch out: `BitmapEffect` does nothing.** Older types such as `DropShadowBitmapEffect` are obsolete, and RPF keeps them only so old code builds. Replace `element.BitmapEffect` with `element.Effect`.

> [!IMPORTANT]
> **Limit: set effects in C#.** The portable XAML compiler does not accept `Effect` or `CacheMode` yet.

## Add a drop shadow

Every element has an `Effect` property. Set it in C#.

```csharp
using System.Windows.Media;
using System.Windows.Media.Effects;

card.Effect = new DropShadowEffect
{
    BlurRadius = 12,
    ShadowDepth = 4,
    Direction = 315,     // down and to the right
    Color = Colors.Black,
    Opacity = 0.4,
};
```

`card` is an element that you named in XAML.

![Three copies of one blue rectangle. The first has no effect and sharp edges, the second is blurred by BlurEffect, and the third casts a shadow down and to the right from DropShadowEffect.](../images/graphics/blur-and-drop-shadow-effects.jpg)

| Property | What it sets |
| --- | --- |
| `BlurRadius` | How soft the shadow edge is. |
| `ShadowDepth` | How far the shadow is from the element. |
| `Direction` | The angle in degrees, counterclockwise from the right. |
| `Color`, `Opacity` | The shadow color and how solid it is. |

The effect covers the element and everything inside it. To remove it, set `Effect` to `null`.

## Blur an element

```csharp
panel.Effect = new BlurEffect { Radius = 8 };
```

A larger `Radius` blurs more. `KernelType` picks the blur shape: `Gaussian` (smooth, the default) or `Box` (flat).

`RenderingBias` picks `Performance` (the default) or `Quality`. It has little effect in the `Portable` backend. See [Go deeper](#go-deeper).

## Animate an effect

An effect has dependency properties, so you can [animate](animation.md) them.

```csharp
var blur = new BlurEffect { Radius = 0 };
panel.Effect = blur;
blur.BeginAnimation(BlurEffect.RadiusProperty, new DoubleAnimation(10, TimeSpan.FromSeconds(0.3)));
```

`DoubleAnimation` is in `System.Windows.Media.Animation`.

## Observe an effect reactively

This example writes each new blur radius to the console. `blur` is the effect from the example above.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Media.Effects;

IDisposable subscription = blur.ObserveRadius()
    .Subscribe(static radius => Console.WriteLine(radius));

// Later, when the view closes:
subscription.Dispose();
```

## Write your own pixel shader effect

A pixel shader is a small program that runs once for each pixel and returns its color. Few WPF applications need one.

> [!TIP]
> **Write a shader as a last resort.** First try blur, shadow, brushes and opacity masks.

You write it in High-Level Shader Language (HLSL). You compile it with `fxc`, a tool in the Windows SDK. RPF runs the compiled file on every platform.

> [!IMPORTANT]
> **Limit: old shader models only.** RPF does not compile HLSL. Shaders use the old Direct3D 9 shader models up to 3.0, and newer models do not run.

```sh
fxc /T ps_2_0 /E main /Fo Shaders/fade.ps Shaders/fade.hlsl
```

```hlsl
sampler2D Input : register(s0);
float Amount : register(c0);

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float4 color = tex2D(Input, uv);
    float gray = dot(color.rgb, float3(0.3, 0.59, 0.11));
    color.rgb = lerp(color.rgb, gray, Amount);
    return color;
}
```

Copy the compiled file beside your application.

```xml
<ItemGroup>
  <None Update="Shaders/fade.ps" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

Wrap it in a class that derives from `ShaderEffect`.

```csharp
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

public sealed class GrayEffect : ShaderEffect
{
    public static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty("Input", typeof(GrayEffect), 0);

    public static readonly DependencyProperty AmountProperty = DependencyProperty.Register(
        nameof(Amount), typeof(double), typeof(GrayEffect),
        new UIPropertyMetadata(1.0, PixelShaderConstantCallback(0)));

    public GrayEffect()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Shaders", "fade.ps");
        PixelShader = new PixelShader { UriSource = new Uri(file) };
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(AmountProperty);
    }

    public Brush Input
    {
        get => (Brush)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    public double Amount
    {
        get => (double)GetValue(AmountProperty);
        set => SetValue(AmountProperty, value);
    }
}
```

```csharp
photo.Effect = new GrayEffect { Amount = 0.8 };
```

`Input` is a sampler, which is a picture that the shader reads. When you do not set it, the shader reads the element itself. `Amount` goes to the constant register `c0`.

| Part | Rule |
| --- | --- |
| Shader models | `ps_2_0` and `ps_3_0`. RPF also runs `ps_2_x` on the CPU. WPF can reject `ps_2_a` and `ps_2_b` bytecode with `InvalidPixelShaderEncountered`. |
| Sampler registers | `s0` to `s3` for `ps_2_0` and `ps_2_x`, `s0` to `s7` for `ps_3_0`. |
| Extra space around the element | Set `PaddingLeft`, `PaddingTop`, `PaddingRight` and `PaddingBottom`. |
| A broken shader file | The element draws unchanged. `PixelShader.InvalidPixelShaderEncountered` is raised. |

## Cache a complex drawing

A bitmap cache stores an element as a [bitmap](images-and-bitmaps.md). WPF reuses the picture until the element or something inside it changes. It helps when a parent moves or fades and the element itself does not change.

```csharp
using System.Windows.Media;

diagram.CacheMode = new BitmapCache { RenderAtScale = 2 };
```

| Property | What it sets |
| --- | --- |
| `RenderAtScale` | The sharpness of the stored picture. Use more than `1` if you enlarge the element. |
| `SnapsToDevicePixels` | Places the picture on a whole pixel. |
| `EnableClearType` | Keeps ClearType edges on cached text. ClearType is a way to sharpen text on color screens. |

Do not cache an element that changes on every frame. The cache adds work and memory. RPF does not reuse a cache for content that holds video, 3D scenes or visual brushes.

## Limits

These apply to the `Portable` backend.

- Pixel shaders run on the processor, not the graphics card. A large animated shader can be slow.
- `ShaderRenderMode.HardwareOnly` draws the element unchanged.
- `ps_1_x`, vertex shaders and shader models above 3.0 do not run.
- A shader area wider or higher than 8,192 pixels, or larger than 16 million pixels, is not run.
- Blur and shadow edges can differ slightly from Windows.
- Hit testing ignores the extra area that a blur or shadow covers.

## Go deeper

### How it works

All effects run on the processor, also when the GPU draws the window.

| Effect | What RPF does |
| --- | --- |
| [`BlurEffect`](../reference/system-windows-media-effects.md), [`DropShadowEffect`](../reference/system-windows-media-effects.md) | Draws the element into a bitmap, filters the pixels, and keeps the result. |
| [`ShaderEffect`](../reference/system-windows-media-effects.md) | Draws the inputs into bitmaps and runs the shader for every pixel, in every frame. |
| A blur or shadow too large for a bitmap | Uses a Skia image filter instead. |

The order for one element is: transform, clip, opacity, cache, effect, content.

A kept blur or shadow bitmap is rebuilt when:

- the element or anything inside it is invalidated,
- the effect changes,
- the drawing scale changes.

Content with video, a 3D scene or a visual brush is never kept.

### Every option

| Property | Type | Default |
| --- | --- | --- |
| `BlurEffect.Radius` | `double` | `5` |
| `BlurEffect.KernelType` | `KernelType` | `Gaussian` |
| `BlurEffect.RenderingBias` | `RenderingBias` | `Performance` |
| `DropShadowEffect.BlurRadius` | `double` | `5` |
| `DropShadowEffect.ShadowDepth` | `double` | `5` |
| `DropShadowEffect.Direction` | `double` | `315` |
| `DropShadowEffect.Color` | `Color` | Black |
| `DropShadowEffect.Opacity` | `double` | `1` |
| `BitmapCache.RenderAtScale` | `double` | `1` |
| `BitmapCache.EnableClearType` | `bool` | `false` |
| `BitmapCache.SnapsToDevicePixels` | `bool` | `false` |

`CacheMode` is a property of `Visual`, and [`BitmapCache`](../reference/system-windows-media.md) is its only type.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Radius` is `0` or less, or not finite | No blur. |
| Shadow `Opacity` is `0` or the color is transparent | No shadow. |
| A blur or shadow radius above 100 pixels | Clamped to 100 pixels on the normal path. |
| A cache or layer above 8,192 pixels on one side, or 16 million pixels | No bitmap is made. A blur or shadow falls back to a Skia filter, and a cache is skipped. |
| A shader area above the same limits | The element draws unchanged. |
| `RenderAtScale` is `0` or less | The element draws without a cache. |

### Performance

- A still element with a blur or shadow costs one filter, then one image draw per frame.
- A changing element with a blur or shadow is filtered again in every frame.
- A `ShaderEffect` allocates new pixel buffers in every frame. It runs on one thread.
- A `BitmapCache` turns ClearType text into grayscale text unless `EnableClearType` is `true`.

> [!WARNING]
> **Watch out: a cache is rebuilt when the cached element itself fades or moves.** Changing its `Opacity`, transform or offset marks the cache dirty. Animate a parent instead.

### Differences from WPF

- Blur, shadow and shaders use the processor, not the GPU.
- `RenderingBias` changes only the Skia fallback filter, which very large elements use.
- A blur or shadow radius is capped at 100 pixels.
- `ShaderRenderMode.HardwareOnly` draws the element unchanged.

### Source

- `src/RPF.Wpf.Skia/SkiaVisualRenderer.Layers.cs`
- `src/RPF.Wpf.Skia/SkiaVisualRenderer.SoftwareEffects.cs`
- `src/RPF.Wpf.Skia/SoftwareEffectKernel.cs`
- `src/RPF.Wpf.Skia/SkiaVisualRenderer.ShaderEffects.cs`
- `src/RPF.PresentationCore/Media/Effects/`

## See also

- [Drawings and visuals](drawings-and-visuals.md)
- [Animation](animation.md)
- [How RPF draws](rendering.md)
