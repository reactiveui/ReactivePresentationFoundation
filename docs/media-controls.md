# Desktop media controls — Partial

Portable `MediaElement` and `MediaPlayer` implement independent provider-backed playback, retained video drawing and source lifetimes. `MediaTimeline`/`MediaClock` provide genuine independent leaf timing. [Forward logical MediaClock binding](media-clock-binding.md) now controls a registered provider; physical audio slip, synchronized clock trees and Storyboard media remain unsupported. A real provider must be installed: automatic SDK native-provider registration and native RID packaging are still pending, so these controls do not make an SDK-only application ready to play media.

Use the [native media guide](native-media.md) for FFmpeg, device, deployment and licensing prerequisites. The current native slice accepts local regular files and `http`/`https` sources ([media sources](media-sources.md)) and fails honestly when a required audio device is unavailable. A video-only MP4 is suitable only when the configured FFmpeg libraries support its codec; an `.mp4` extension alone does not establish support. No rotation/HDR conversion, script-track parsing, or hardware/device-audio validation; network sources report buffering and download progress from the managed download only is established here. Linux's local validation host had no `/dev/snd`.

## MediaElement and explicit media deployment

For `Views/MediaView.xaml`, relative media is resolved against the logical page path under `AppContext.BaseDirectory`. Put the actual local video at `Assets/clip.mp4` and explicitly copy it to output/publish. With the SDK's default `None` items:

```xml
<ItemGroup>
  <None Update="Assets/clip.mp4"
        CopyToOutputDirectory="PreserveNewest"
        CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

The compiler sets an absolute `IUriContext.BaseUri` before assigning `Source`, including in template initialization. A linked page uses its `Link`/logical path, not its physical source directory. The base is the output directory plus that logical XAML filename; the XAML file itself need not exist at runtime. The compiler does not discover or deploy the referenced movie. In this example, `../Assets/clip.mp4` resolves to the copied output `Assets/clip.mp4`.

```xml
<UserControl x:Class="Example.MediaView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <StackPanel>
    <MediaElement x:Name="Movie" Height="240"
                  Source="../Assets/clip.mp4"
                  LoadedBehavior="Manual" UnloadedBehavior="Close"
                  Stretch="Uniform" ScrubbingEnabled="True"
                  MediaOpened="MovieOpened" MediaFailed="MovieFailed"
                  Unloaded="MovieUnloaded" />
    <StackPanel Orientation="Horizontal">
      <Button Content="Play" Click="PlayMovie" />
      <Button Content="Pause" Click="PauseMovie" />
      <Button Content="Seek to start" Click="SeekMovie" />
      <Button Content="Close" Click="CloseMovie" />
    </StackPanel>
    <TextBlock x:Name="Status" />
  </StackPanel>
</UserControl>
```

```csharp
using System;
using System.Windows;
using System.Windows.Controls;

namespace Example;

public partial class MediaView : UserControl
{
    private bool _opened;
    public MediaView() => InitializeComponent();

    private void MovieOpened(object sender, RoutedEventArgs e)
    {
        _opened = true;
        Status.Text = $"Opened: {Movie.NaturalVideoWidth} × {Movie.NaturalVideoHeight}";
    }

    private void MovieFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        _opened = false;
        Status.Text = e.ErrorException.Message;
    }

    private void MovieUnloaded(object sender, RoutedEventArgs e) => _opened = false;
    private void PlayMovie(object sender, RoutedEventArgs e) => Movie.Play();
    private void PauseMovie(object sender, RoutedEventArgs e) => Movie.Pause();
    private void SeekMovie(object sender, RoutedEventArgs e)
    {
        if (_opened) Movie.Position = TimeSpan.Zero;
    }
    private void CloseMovie(object sender, RoutedEventArgs e)
    {
        Movie.Close();
        _opened = false;
        Status.Text = "Closed";
    }
}
```

The default policies are loaded Play and unloaded Close. Select loaded Manual for explicit Play/Pause/Stop/Close. Before the element is loaded, interactive transport also requires unloaded Manual; the example intentionally closes when detached. Changing Source retires prior ownership; opening the replacement depends on the effective policy/current manual transport. `MediaElement.Source` retains the assigned URI; only the provider request receives its resolved absolute URI. C#-created elements with relative sources need an explicit absolute `IUriContext.BaseUri`. URI syntax accepted by the compiler does not add protocols to the provider.

Wait for `MediaOpened` before using natural size/duration or seeking. Position is provider-acknowledged presentation state; setting it requests a seek rather than synchronously completing one. Observe `MediaFailed` for actual provider/URI failures. Volume, mute, balance, speed and scrubbing requests remain subject to provider capabilities.

`Stretch` and `StretchDirection` control natural-aspect sizing. The element draws centered video under its own arranged rectangle clip. The raster gate checks Uniform letterboxing and naturally measured UniformToFill in an independently arranged four-by-eight slot; it does not establish Microsoft WPF layout parity for every constrained/unclipped parent layout.

## MediaPlayer with retained DrawVideo

`MediaPlayer` owns independent transport and can be drawn through an ordinary visual host. This minimal surface uses the actual `DrawingContext.DrawVideo` command:

```csharp
using System;
using System.Windows;
using System.Windows.Media;

public sealed class PlayerSurface : FrameworkElement, IDisposable
{
    public MediaPlayer Player { get; } = new();

    public PlayerSurface() => Player.Changed += PlayerChanged;

    protected override void OnRender(DrawingContext drawing)
    {
        if (ActualWidth > 0 && ActualHeight > 0)
            drawing.DrawVideo(Player, new Rect(0, 0, ActualWidth, ActualHeight));
    }

    private void PlayerChanged(object? sender, EventArgs e) => InvalidateVisual();

    public void Dispose()
    {
        Player.Changed -= PlayerChanged;
        Player.Close();
    }
}
```

Add this element to the ordinary layout tree, handle `surface.Player.MediaFailed` with `System.Windows.Media.ExceptionEventArgs`, then open an absolute local URI and request playback:

```csharp
surface.Player.Open(new Uri(System.IO.Path.GetFullPath("Assets/clip.mp4")));
surface.Player.Play();
```

Use an output-based absolute path in a deployed app; a relative filesystem string passed to `Path.GetFullPath` uses the process working directory. Dispose the surface when its owning window/view closes. An open player cannot be cloned or frozen; a genuinely closed player can be frozen without sharing native transport. DrawVideo retains player identity across drawing replay, replacing subscriptions transactionally so old sources cease invalidating the drawing.

The provider lease contains top-first RGBA8 with **straight alpha**. Skia validates the lease, copies its pixels into a scoped image and deterministically releases both. The native viewport path uses BGRA8 **premultiplied sRGB** and is a separate contract. This CPU copy path establishes ownership correctness; it does not claim zero-copy composition or optimized render performance.

## Independent MediaTimeline / MediaClock

A finite source-bearing leaf clock uses the real timeline/controller protocol:

```csharp
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

var timeline = new MediaTimeline(new Uri("file:///absolute/path/clip.mp4"))
{
    Duration = new Duration(TimeSpan.FromSeconds(3)),
};
var clock = timeline.CreateClock();
clock.Controller!.SeekAlignedToLastTick(
    TimeSpan.FromSeconds(0.5), TimeSeekOrigin.BeginTime);
var observedTime = clock.CurrentTime;
clock.Controller.Remove();
```

The clock preserves an immutable timeline snapshot and supplies real leaf timing; creating it does not open a native media session or probe source duration. Creating a clock alone leaves unknown natural duration Automatic. A **non-null** `MediaPlayer.Clock` or `MediaElement.Clock` now binds its snapshotted source to the registered provider and accepts natural duration from the actual opened generation. [The clock guide](media-clock-binding.md) describes manual-transport restrictions, owner checks and teardown policies. Audio presentation-clock coupling, slipping/synchronized trees and Storyboard media transport are not implemented. A DrawVideo rectangle animation requires a genuinely implemented Rect-valued timeline; the implemented DoubleAnimation alone does not interpolate rectangles.

## Declared API metadata and named arguments

The [scoped declaration audit](validation/media-declarations/README.md) compares actual .NET 10 RPF metadata with installed Microsoft WindowsDesktop .NET 10.0.12 reference assemblies, including accessible signatures, parameter names, ancestry and interfaces. `MediaTimeline.GetAsFrozenCore` and `GetCurrentValueAsFrozenCore` now use the public parameter name `source`; an independent derived-source fixture compiles named calls against WPF reference metadata and revised RPF output, while the previous RPF output produced two CS1739 errors. This changes source compatibility without claiming new clone/freeze behavior.

`MediaTimeline` and `MediaClock` have no declaration differences in that scope. `MediaPlayer` has no missing declarations and three additional protected hooks. `MediaElement` still lacks `OnCreateAutomationPeer` and four inherited reference interfaces; the recorded report names them. The [metadata tool](../tools/MediaDeclarationAudit) and exact source/reference/binary/compiler evidence are published separately from behavioral tests. The controls remain Partial, with no automation stubs, synchronized-clock or WPF parity claim.

## Resource and evidence scope

The [source and local test record](validation/media-controls.json) preserves the validated source hashes, suite targets and evidence hashes.

The default provider budget is **100,000,000 bytes** of retained converted RGBA, including outstanding leases, plus a 250 ms audio horizon and bounded command/event delivery. RGBA counters exclude decoder reference surfaces, audio/native allocations, Skia image copies, driver memory and allocator overhead. They are neither total process memory nor a Microsoft WPF baseline. Closing/replacing a source releases controller ownership while independently retained drawing leases remain valid until released.

The earlier desktop-control phase passed 34 media foundation/control tests on each of .NET 8–11, with zero skips. These use explicit synthetic providers to test contracts and races. The Skia gate passes 137 tests on each of .NET 8–11, and the SDK/compiler project passes 200 tests on each of its intentionally configured targets, .NET 10 and 11, all with zero skips. No SDK test result on .NET 8/9 is claimed. The [phase-tagged validation record](validation/media-controls.json) also records 794 presentation tests per runtime with zero skips during shared-foundation integration, before the two control-specific error-path fixes. The 34 media, 137 Skia and 200 SDK results above cover the final control source after the five review regressions. Skia fixtures draw controlled leased pixels through the real renderer; compiler fixtures compile and execute actual generated URI/property/event initialization. They are separate from real-native adapter fixtures and the software-Vulkan viewport checks.

The [managed FFmpeg media adapter](native-media.md#register-the-provider) is registered automatically by the SDK and has decode tests against real clips. The [forward-clock validation](validation/media-clock-binding/README.md) adds the current 62-media/841-presentation/148-Skia/20-viewport matrix per runtime across .NET 8–11 and 226 SDK tests on .NET 10/11, with separate real-native and headless raster evidence. Native device audio, visible desktop presentation, Windows/macOS behavior, audio-slip/synchronized clock trees and WPF parity remain separate gates. See [media lifecycle](media-lifecycle.md), [native media](native-media.md) and [native viewport](native-viewport.md) for their respective evidence boundaries.

Verified on Linux. Not verified on Windows or macOS.
