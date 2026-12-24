# Image

[Docs](../README.md) > [Controls](README.md) > Image

**In one line:** an `Image` shows a picture, such as a PNG or JPEG file.

## Show a picture in your app

Add the picture to your project file as a [resource file](../fundamentals/resources.md):

```xml
<ItemGroup>
  <EmbeddedResource Include="Assets/logo.png" />
</ItemGroup>
```

> [!WARNING]
> **Watch out: the item name differs between backends.** `EmbeddedResource` is for `Portable`. On `WindowsWpf`, use WPF's `<Resource Include="Assets/logo.png" />`. See [images and bitmaps](../graphics/images-and-bitmaps.md).

Point `Source` at the file:

```xml
<Image Source="Assets/logo.png" Width="120" />
```

## Fit the picture to its space

```xml
<Image Source="Assets/logo.png" Stretch="UniformToFill" Width="200" Height="80" />
```

| `Stretch` | Effect |
| --- | --- |
| `None` | Keeps the original size. |
| `Fill` | Stretches both ways, which can distort the picture. |
| `Uniform` (default) | Fits inside the space and keeps its shape. |
| `UniformToFill` | Fills the space, keeps its shape and cuts off the edges. |

![The same square picture in the same wide box with each Stretch value. None keeps its size and the bottom is cut off. Fill squashes it to the box. Uniform shrinks it to fit, with space at the sides. UniformToFill enlarges it to the box width and the bottom half is cut off.](../images/controls/image-stretch-modes.jpg)

> [!WARNING]
> **Watch out: `StretchDirection` has no effect.** An `Image` in RPF accepts the property but does not apply it. `DownOnly` does not stop a small picture from being enlarged.

## Load a picture from a file

```xml
<Image x:Name="Photo" />
```

```csharp
using System.IO;
using System.Windows.Media.Imaging;

var picture = new BitmapImage();
picture.BeginInit();
picture.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "photo.jpg"));
picture.DecodePixelWidth = 400;
picture.CacheOption = BitmapCacheOption.OnLoad;
picture.EndInit();

Photo.Source = picture;
```

`DecodePixelWidth` loads a smaller copy, which saves memory for large photos. See [images and bitmaps](../graphics/images-and-bitmaps.md).

## Handle a picture that fails to load

The `ImageFailed` event tells you when a picture cannot load.

> [!IMPORTANT]
> **Limit: subscribe to `ImageFailed` in C#.** The portable XAML compiler does not accept the event yet.

```csharp
Photo.ImageFailed += (_, e) => Title = e.ErrorException.Message;
```

## Members you use most

| Member | What it does |
| --- | --- |
| `Source` | The picture to show. |
| `Stretch` | How it fits. |
| `ImageFailed` | Raised when the picture cannot load. |
| `DpiChanged` | Raised when the screen scale changes. |

## Observe the image reactively

This example shows each load error in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable failures = Photo.ObserveImageFailed()
    .Subscribe(e => Title = e.ErrorException.Message);
Closed += (_, _) => failures.Dispose();
```

`ObserveSource()` and `ObserveStretch()` watch those properties.

> [!IMPORTANT]
> **Limit: CMYK colors in JPEG XR files.** JPEG XR is a picture file format. RPF converts its CMYK (cyan, magenta, yellow and black) colors differently from WPF.

## Go deeper

Type row: [`Image` in the reference](../reference/system-windows-controls.md#images-media-3d-and-web).

### How it works

`Image` is a `FrameworkElement`, not a `Control`. It has no template, template parts or visual states, and it does not take focus. Its automation peer reports the control type `Image`.

- **Measure** reads `Source.Width` and `Source.Height` and applies `Stretch`. An unlimited side takes the scale of the other side. When both sides are unlimited, the scale is 1.
- **Render** clips to the element's actual size and draws the picture centered in it.
- **Loading** finishes later for some bitmaps. When `Source` is a bitmap that is not frozen, `Image` listens for its download and decode events.

A finished download triggers a new measure and redraw. The listener holds only a weak reference to the `Image`, so a long-lived bitmap does not keep the element alive.

`DpiChanged` also fires once during the first measure, with the old and new scale equal.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Source` | `ImageSource` | `null` | The picture. |
| `Stretch` | `Stretch` | `Uniform` | How the picture is scaled. |
| `StretchDirection` | `StretchDirection` | `Both` | Stored, but not applied. |
| `ImageFailed` | Bubbling routed event | None | Carries `ErrorException`. |
| `DpiChanged` | Bubbling routed event | None | Carries the old and new `DpiScale`. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Source` is `null` | The size is zero and nothing is drawn. |
| The picture has zero width or height | The size is zero and nothing is drawn. |
| Reading the size fails | `Source` becomes `null` and `ImageFailed` fires. |
| A download or decode fails later | The same. |

The caught failures are `IOException`, `FileFormatException`, `NotSupportedException`, `InvalidOperationException` and `ArgumentException`. RPF sets `Source` with `SetCurrentValue`, so a binding on `Source` stays in place.

### Performance

A change to any dependency property of the `Image` requests a new arrange and redraw. Set `DecodePixelWidth` on large bitmaps to decode fewer pixels.

### Differences from WPF

- `StretchDirection` does not limit the scale.
- The `Image` takes the whole slot that its parent gives it, then centers the picture. `ActualWidth` can be larger than the picture's drawn width.

### Source

- `src/RPF.PresentationFramework/Image.cs`
- `src/RPF.PresentationFramework/Image.Parity.cs`
- `src/RPF.PresentationFramework/Image.Failure.cs`

## See also

- [Images and bitmaps](../graphics/images-and-bitmaps.md)
- [MediaElement](media-element.md) for video.
