# MediaElement

[Docs](../README.md) > [Controls](README.md) > MediaElement

**In one line:** a `MediaElement` plays video and sound inside your window.

It is the built-in WPF way to play a clip or a local file. For live streams or protected content, use a dedicated media player library.

> [!WARNING]
> **Watch out: FFmpeg is required.** Apps on the `Portable` backend need FFmpeg to play media, and Linux also needs a sound server. See [set up the computer](#set-up-the-computer).

FFmpeg is a free set of libraries that decodes audio and video.

## Play a file

Copy the file next to your app:

```xml
<ItemGroup>
  <None Update="Assets/clip.mp4" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

```xml
<MediaElement x:Name="Movie" Source="Assets/clip.mp4" Height="240" />
```

The video starts when the window loads. It closes when the element is removed.

> [!NOTE]
> A relative `Source` **starts from the folder of the XAML file** that names it. A file in `Views/` needs `Source="../Assets/clip.mp4"`.

> [!IMPORTANT]
> **Limit: no `pack://application` addresses.** The `Portable` backend cannot play them. Use a file beside the app.

## Control playback from buttons

Set `LoadedBehavior="Manual"`. Then your code decides when the media plays.

> [!WARNING]
> **Watch out: `Play()` does nothing.** On the `Portable` backend, `Play()`, `Pause()`, `Stop()` and `Close()` are ignored unless `LoadedBehavior` is `Manual`. No error tells you why.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    direction LR
    [*] --> Paused : Loads
    Paused --> Playing : Play()
    Playing --> Paused : Pause()
    Playing --> Stopped : Stop()
    Stopped --> Playing : Play()
```

`Stop()` also works while paused, `Pause()` works while stopped, `Close()` ends any state, and `Play()` then reopens the media.

```xml
<StackPanel>
    <MediaElement x:Name="Movie" Source="Assets/clip.mp4" Height="240"
                  LoadedBehavior="Manual" UnloadedBehavior="Close"
                  MediaFailed="OnMediaFailed" />
    <StackPanel Orientation="Horizontal">
        <Button Content="Play" Click="OnPlay" />
        <Button Content="Pause" Click="OnPause" />
        <Button Content="Stop" Click="OnStop" />
    </StackPanel>
    <TextBlock x:Name="StatusText" />
</StackPanel>
```

```csharp
private void OnPlay(object sender, RoutedEventArgs e) => Movie.Play();

private void OnPause(object sender, RoutedEventArgs e) => Movie.Pause();

private void OnStop(object sender, RoutedEventArgs e) => Movie.Stop();

private void OnMediaFailed(object? sender, ExceptionRoutedEventArgs e) =>
    StatusText.Text = e.ErrorException.Message;
```

> [!NOTE]
> **Always handle `MediaFailed`.** It reports a missing file, a missing library or a missing sound device.

## Move through the file and set the volume

```csharp
Movie.Volume = 0.8;                       // 0 to 1
Movie.Position = TimeSpan.FromSeconds(10);
if (Movie.NaturalDuration.HasTimeSpan)
{
    TimeSpan length = Movie.NaturalDuration.TimeSpan;
}
```

`NaturalDuration` is the length of the media. It is known after `MediaOpened`. To loop, handle `MediaEnded`, set `Position` to zero and call `Play()`.

## Members you use most

| Member | What it does |
| --- | --- |
| `Source` | The file or web address. |
| `LoadedBehavior`, `UnloadedBehavior` | What happens when the element appears and goes. |
| `Play()`, `Pause()`, `Stop()`, `Close()` | Control playback. |
| `Position`, `NaturalDuration` | Where you are and how long the media is. |
| `Volume`, `Balance`, `IsMuted`, `SpeedRatio` | Sound and speed. |
| `Stretch`, `StretchDirection` | How the picture fits, as on an [Image](image.md). |
| `MediaOpened`, `MediaEnded`, `MediaFailed` | Progress and errors. |
| `BufferingProgress`, `DownloadProgress` | Progress of web sources. |

## Observe playback reactively

This example shows a message when the media ends.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable ended = Movie.ObserveMediaEnded()
    .Subscribe(_ => StatusText.Text = "Finished");
Closed += (_, _) => ended.Dispose();
```

`ObserveMediaOpened()`, `ObserveMediaFailed()`, `ObserveVolume()` and `ObserveSource()` also exist.

## Set up the computer

This section applies to the `Portable` backend. The SDK adds media support by default. Set the [MSBuild property](../getting-started/project-options.md) `RPFEnableMedia` to `false` to leave it out.

| Need | Detail |
| --- | --- |
| FFmpeg shared libraries | Version 6.1 to 9. Install them with your system package manager, or place them beside your app. RPF does not include them. |
| Sound output | Linux uses the PulseAudio client library (`libpulse-simple`), which PipeWire also serves. Windows and macOS use the system sound services. |

Check the license of the FFmpeg build you ship.

## Play from the web

`http` and `https` addresses work. RPF downloads them and sends no sign-in details.

> [!IMPORTANT]
> **Limit: some media does not play on the `Portable` backend.** Rotated video and high dynamic range (HDR) video fail with an error. At any speed other than 1, there is no sound.

> [!IMPORTANT]
> **Limit: some sources do not work on the `Portable` backend.** These are `rtsp`, `ftp` and `mms` addresses, proxy settings and a `Stream` source. A file with sound also fails without a working sound device.

## Go deeper

Type row: [`MediaElement` in the reference](../reference/system-windows-controls.md#images-media-3d-and-web). This section describes the `Portable` backend.

### How it works

`MediaElement` wraps a `MediaPlayer`. It has no template, template parts or visual states. Its automation peer reports the control type `Custom`.

A change to `Source`, `LoadedBehavior` or `UnloadedBehavior` applies a state again. `Loaded` and `Unloaded` do the same. The element takes `LoadedBehavior` when loaded and `UnloadedBehavior` otherwise. When that value is `Manual`, it uses your last `Play`, `Pause`, `Stop` or `Close` call. Before any call, `Manual` means paused.

The file opens on a background thread. `MediaOpened`, `MediaEnded`, `MediaFailed`, `BufferingStarted`, `BufferingEnded` and `ScriptCommand` are bubbling routed events. `MediaOpened` also triggers a new measure.

The measured size comes from the video size, `Stretch` and `StretchDirection`. A file with sound only measures as zero. The picture is centered and clipped to the element.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `LoadedBehavior` | `MediaState` | `Play` | State while loaded. |
| `UnloadedBehavior` | `MediaState` | `Close` | State while not loaded. |
| `Volume` | `double` | `0.5` | 0 to 1. |
| `Balance` | `double` | `0` | -1 (left) to 1 (right). |
| `IsMuted` | `bool` | `false` | Silences the sound. |
| `ScrubbingEnabled` | `bool` | `false` | Updates frames when you seek while paused. |
| `SpeedRatio` | `double` | `1` | A negative value becomes `0`. |
| `Stretch`, `StretchDirection` | | `Uniform`, `Both` | How the video fits. |
| `Clock` | `MediaClock` | `null` | A timeline clock that drives playback. |
| `CanPause`, `HasAudio`, `HasVideo`, `IsBuffering` | `bool` | | Read-only state. |
| `NaturalVideoWidth`, `NaturalVideoHeight` | `int` | `0` | Video size in pixels. |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Volume` or `Balance` out of range | `ArgumentException`. |
| `Position` set to a negative time | `ArgumentOutOfRangeException`, once a source was opened. |
| `Position` set before the media has opened | Ignored. |
| `Play()` before `Loaded`, with `UnloadedBehavior` not `Manual` | Ignored. |
| `Source`, `Play`, `Pause` or `Stop` while `Clock` is set | `InvalidOperationException`. |

> [!WARNING]
> **Watch out: an early seek is lost.** Set `Position` in the `MediaOpened` handler.

A relative `Source` uses the XAML file's base address when one exists. Otherwise it starts at the app folder. A `pack://siteoforigin` address also resolves to the app folder.

### Threading

Call members on the UI thread. The properties and methods check the thread.

### Differences from WPF

- Decoding uses FFmpeg, not Windows Media Player.
- The limits on rotated video, HDR, speed and sources are listed [above](#play-from-the-web) and in [media playback](../graphics/media-playback.md#limits).

### Source

- `src/RPF.PresentationFramework/MediaElement.cs`
- `src/RPF.PresentationCore/MediaPlayer.cs`
- `src/RPF.PresentationCore/Media/MediaPlaybackController.cs`
- `src/RPF.PresentationCore/Media/MediaSourceResolver.cs`

## See also

- [Media playback](../graphics/media-playback.md)
- [Image](image.md)
