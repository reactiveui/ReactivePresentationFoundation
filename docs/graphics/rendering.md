# How RPF draws

[Docs](../README.md) > [Graphics](README.md) > How RPF draws

**In one line:** learn how the `Portable` backend draws your app, and which settings change the result.

This is an advanced page. Rendering is the work of turning elements into pixels. The `Portable` backend renders with Skia, an open source 2D graphics library. See [Backends and platforms](../getting-started/backends-and-platforms.md).

## Turn elements into pixels

1. Layout decides the size and place of each element.
2. Each [visual](drawings-and-visuals.md) records its drawing commands.
3. The renderer walks the [visual tree](../fundamentals/trees.md) and replays those commands with Skia.
4. The window shows the finished frame.

> [!NOTE]
> **Drawing commands are stored.** They stay until something changes. So `OnRender` does not run for every frame. See [Drawings and visuals](drawings-and-visuals.md).

For each visual, the renderer applies the offset, transform, clip, opacity and [effect](effects.md), then draws the content and the children.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Tree(["Visual tree"]):::view --> Commands(["Stored drawing commands"]):::model
    Commands --> Renderer(["Renderer replays them"]):::model
    Renderer --> Skia(["Skia makes pixels"]):::model
    Skia --> Window(["Window"]):::view
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Draw frames without a window

The SDK adds what a portable application needs. You do not normally reference these yourself.

| Package | What it holds |
| --- | --- |
| `RPF.Wpf.Skia` | Draws the WPF visual tree, measures text and does hit testing. |
| `RPF.Gpu` | Connects Skia to the graphics card. |
| `RPF.Rendering` | Small contracts for drawing frames without the WPF tree. |
| `RPF.Rendering.Skia` | A processor-only implementation of those contracts. |

Use `RPF.Rendering` and `RPF.Rendering.Skia` when you need simple frames with rectangles and colors, with no window. Implement or call `IFrameRenderer`, or use `SkiaFrameRenderer`. Use the same version as your other RPF packages.

## Choose the graphics card or the processor

A graphics processing unit (GPU) is the processor on the graphics card. RPF can draw a window frame with the GPU or with the main processor.

| Platform | GPU interface |
| --- | --- |
| Linux | OpenGL ES on Wayland, with Vulkan as a second path |
| Windows | Direct3D 12, then Vulkan |
| macOS | Metal, then Vulkan |

RPF tries the GPU and uses the main processor when the GPU is not available. Set the environment variable `RPF_RENDERER` to choose.

| Value | Result |
| --- | --- |
| `auto` (or unset) | Use a hardware GPU if there is one. |
| `cpu` | Always use the main processor. |
| `gpu` | Also accept a GPU that is emulated in software. |

```sh
RPF_RENDERER=cpu ./MyApp
```

> [!TIP]
> **Try `cpu` for drawing faults.** Do this when a graphics driver might be the cause.

Some work stays on the main processor: [3D scenes](3d.md), blur and shadow effects, and custom pixel shaders.

## Set rendering hints

`RenderOptions` holds attached properties that trade sharpness for smoothness. Elements inside inherit the value.

```csharp
using System.Windows.Media;

RenderOptions.SetBitmapScalingMode(photo, BitmapScalingMode.HighQuality);
RenderOptions.SetEdgeMode(grid, EdgeMode.Aliased);
```

| Setting | Values |
| --- | --- |
| `BitmapScalingMode` | `NearestNeighbor` (hard pixels), `Linear` or `LowQuality` (smooth), `Fant` or `HighQuality` (smoother when shrinking). |
| `EdgeMode` | `Aliased` turns off edge smoothing. |

Text settings are in [Text and fonts](text-and-fonts.md).

## Read the screen scale

Sizes are in device-independent units. Dots per inch (DPI) says how dense the screen is. At 200% scaling, one unit is two pixels.

```csharp
using System.Windows.Media;

DpiScale scale = VisualTreeHelper.GetDpi(this);
double pixels = ActualWidth * scale.DpiScaleX;
```

Override `OnDpiChanged` on a visual when you keep bitmaps that depend on the scale.

## Keep lines sharp

A line that falls between two pixels looks soft. Pixel snapping moves edges to whole pixels.

> [!TIP]
> **Set `UseLayoutRounding` on the window first.** It is the usual WPF fix, and elements inside inherit it. Use `SnapsToDevicePixels` or guidelines only for edges that are still soft.

```csharp
window.UseLayoutRounding = true;      // rounds layout sizes and positions
border.SnapsToDevicePixels = true;    // rounds drawing edges
```

When you draw yourself, a guideline set marks the edges to snap.

```csharp
var guides = new GuidelineSet();
guides.GuidelinesY.Add(10.5);
drawingContext.PushGuidelineSet(guides);
drawingContext.DrawLine(new Pen(Brushes.Black, 1), new Point(0, 10), new Point(100, 10));
drawingContext.Pop();
```

## Run code before each frame

`CompositionTarget.Rendering` is raised before each frame, about every 16 milliseconds. See [Advanced animation](animation-advanced.md).

## Limits

These apply to the `Portable` backend.

- The portable XAML compiler does not accept `RenderOptions`, `UseLayoutRounding` or `SnapsToDevicePixels` in XAML. Set them in C#.
- Guidelines and pixel snapping do not apply to rotated or slanted content.
- `RenderOptions.CachingHint` affects tile brushes only. See [Brushes and pens](brushes.md).
- `D3DImage` shows a Direct3D surface only on Windows. On other systems, `SetBackBuffer` with a surface throws `PlatformNotSupportedException`. See [interop](../platform/interop.md).
- Pixels can differ slightly from Windows.

## Go deeper

### How it works

`Application.Run` owns the loop. Each round does this work on the UI thread:

1. `Dispatcher` runs the queued work, such as input handlers and timers.
2. Each window polls the system for its size and input.
3. A window that was invalidated, or changed size, runs `UpdateLayout`.
4. [`SkiaVisualRenderer`](../reference/other-packages.md) walks the whole visual tree and draws it.
5. The finished frame goes to the window.

A window that nothing changed is not drawn again. A window that did change is drawn in full, because there are no dirty rectangles.

For each visual, the renderer applies these steps in order:

1. The layout offset, then the transform.
2. Pixel snapping guidelines.
3. The clip and the layout clip.
4. An opacity layer, when `Opacity` is below 1.
5. A bitmap cache or an effect, then the content and children.
6. The opacity mask.

The renderer draws the focus rectangle last, above the whole tree.

`UIElement` calls `OnRender` only after `InvalidateVisual`, or after a property that affects rendering changes. It stores the recorded commands and replays them in later frames.

Where the pixels are made depends on the system:

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TD
    start(["A frame is needed"]):::view --> direct{"Linux Wayland with a usable GPU?"}
    direct -->|"yes"| handoff(["GPU draws into a shared buffer"]):::model
    direct -->|"no"| offscreen{"Is there a GPU context?"}
    offscreen -->|"yes"| readback(["GPU draws off screen, then RPF copies the pixels back"]):::model
    offscreen -->|"no"| cpu(["Skia draws on the processor"]):::model
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

| Path | Detail |
| --- | --- |
| Linux shared buffer | EGL with OpenGL ES 3. It needs the `EGL_MESA_image_dma_buf_export` driver extension and Wayland DMA-BUF support. No pixel copy. |
| Off screen and copy | Direct3D 12, Vulkan or Metal. RPF reads the pixels into a bitmap and hands that to the window. |
| Processor | Used when no context exists, or the GPU cannot create a surface of the window's size. That window then stays on the processor. |

The first thread that draws a window creates one GPU context. Windows on that thread share it. Windows on other UI threads use the processor.

Without `gpu`, RPF rejects software GPU drivers, such as `llvmpipe`. `RPF_RENDERER` is read once, ignores case, and treats unknown values as `auto`.

### Every option

| Member | Default | Effect in the `Portable` backend |
| --- | --- | --- |
| `RenderOptions.EdgeMode` | `Unspecified` | `Aliased` turns off edge smoothing. |
| `RenderOptions.BitmapScalingMode` | `Unspecified` | Picks the image sampling. |
| `RenderOptions.ClearTypeHint` | `Auto` | Controls ClearType for text in the element. |
| `RenderOptions.ProcessRenderMode` | `Default` | Stored and validated, but the window renderer does not read it. |
| `RenderOptions.CachingHint` | `Unspecified` | `Cache` keeps the tile of a [tile brush](brushes.md). |
| `CacheInvalidationThresholdMinimum`, `Maximum` | `0.707`, `1.414` | Bound how much a kept tile may be rescaled. |
| `RenderCapability.Tier` | `0` | Always `0`, even when the GPU draws. |
| `RenderCapability.MaxHardwareTextureSize` | `0 x 0` | Always empty. |

See [`RenderOptions`](../reference/system-windows-media.md) and [`CompositionTarget`](../reference/system-windows-media.md) for the member lists.

> [!IMPORTANT]
> **Limit: use `RPF_RENDERER=cpu` to force processor drawing.** `RenderOptions.ProcessRenderMode` does not change the window renderer. `HwndTarget.RenderMode` affects `HwndSource` surfaces only.

### Threading

Call `InvalidateVisual` and `SkiaVisualRenderer.Render` on the thread that owns the visual. `Render` throws `InvalidOperationException` from another thread.

### Performance

| Item | Behavior |
| --- | --- |
| `OnRender` output | Stored per element until invalidated. |
| Drawing recorders | Pooled. A recorder with more than 4,096 commands is dropped. |
| Frame bitmap and GPU surface | Kept per window. They are recreated when the size changes. |
| Whole window | Redrawn after any change. |
| Idle time | Linux Wayland sleeps until input or the next timer. Other systems wake about every 1 ms. |

`CompositionTarget.Rendering` comes from a `DispatcherTimer` of 16 milliseconds at `Render` priority. The timer runs only while at least one handler is attached. `RenderingEventArgs.RenderingTime` is the elapsed time of that timer's clock. The event is not tied to screen refresh.

### Extend or replace it

- Call `SkiaVisualRenderer.Render(visual, canvas)` to draw a visual onto your own Skia canvas.
- Implement `IFrameRenderer` for frames without the WPF tree.
- Set `RPF_RENDERER` to choose the drawing path.

### Differences from WPF

- Drawing runs on the UI thread. There is no separate render thread in this path.
- `RenderCapability.Tier` is always `0`.
- `RenderTargetBitmap` draws on the processor.

### Source

- `src/RPF.Platform/PlatformWpfWindow.cs`
- `src/RPF.Platform/GpuRendering.cs`
- `src/RPF.Gpu/GpuContextFactory.cs`
- `src/RPF.Platform.Linux/Egl/EglFrameContext.cs`
- `src/RPF.Wpf.Skia/SkiaVisualRenderer.cs`
- `src/RPF.PresentationCore/Media/RenderingScheduler.cs`
- `src/RPF.PresentationFramework/Application.cs`

## See also

- [Drawings and visuals](drawings-and-visuals.md)
- [Effects and caching](effects.md)
- [Platforms](../platform/README.md)
