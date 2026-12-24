# Media playback

[Docs](../README.md) > [Graphics](README.md) > Media playback

**In one line:** play video and sound files in your application.

Use `MediaElement` to show video in your layout. Use `MediaPlayer` to control playback from code.

These are the built-in WPF media classes, first designed around Windows Media Player. They suit playing files and simple web addresses.

> [!TIP]
> **Use a media library for streams.** The same applies to capture and editing.

> [!IMPORTANT]
> **Limit: playback needs FFmpeg on the user's computer.** This applies to the `Portable` backend. See [Set up the machine](#set-up-the-machine).

## Show a video

Copy the file beside your application.

```xml
<ItemGroup>
  <None Update="Assets/clip.mp4" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

Then add a `MediaElement`.

```xml
<MediaElement x:Name="Movie" Source="Assets/clip.mp4" Height="240" />
```

A relative `Source` starts from the folder of the XAML file that names it. See [MediaElement](../controls/media-element.md) for buttons, position and volume.

## Play sound from code

A `MediaPlayer` plays a file without showing anything. Keep a reference to it while it plays.

```csharp
using System.Windows.Media;

private readonly MediaPlayer _player = new();

public void PlayChime()
{
    _player.Open(new Uri("Assets/chime.wav", UriKind.Relative));
    _player.Volume = 0.8;
    _player.Play();
}
```

> [!NOTE]
> **Relative paths start at the app folder.** `Open` does not use the XAML folder. `Open` returns before the file is ready.

Call `_player.Close()` when you finish.

| Member | What it does |
| --- | --- |
| `Open`, `Close` | Load or release a file. |
| `Play`, `Pause`, `Stop` | Control playback. |
| `Position`, `NaturalDuration` | Where you are and how long the file is. |
| `Volume`, `Balance`, `IsMuted` | Sound. |
| `SpeedRatio` | Playback speed. |
| `MediaOpened`, `MediaEnded`, `MediaFailed` | Progress and errors. |

## Handle errors reactively

> [!WARNING]
> **Watch out: `Open` does not throw when a file fails.** Problems arrive through `MediaFailed`. Always watch it.

This example reports errors and goes back to the start when the media ends. Subscribe before you call `Open`.

```csharp
using ReactiveUI.Primitives;

IDisposable failed = _player.ObserveMediaFailed()
    .Subscribe(static e => Console.WriteLine(e.ErrorException.Message));
IDisposable ended = _player.ObserveMediaEnded()
    .Subscribe(_ => _player.Position = TimeSpan.Zero);

// Later, when the view closes:
failed.Dispose();
ended.Dispose();
```

## Play a sound when a button is clicked

A `SoundPlayerAction` is a trigger action that plays a sound. It is rarely used, and it gives you no way to handle errors. RPF supports it because WPF has it. In new code, call a `MediaPlayer` from your button's command or `Click` handler, as in `PlayChime()` above.

For existing code, add the action in C#.

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

var clicked = new EventTrigger(ButtonBase.ClickEvent);
clicked.Actions.Add(new SoundPlayerAction { Source = new Uri("Assets/click.wav", UriKind.Relative) });
saveButton.Triggers.Add(clicked);
```

## Draw video yourself

`DrawVideo` paints the current frame into your own [drawing](drawings-and-visuals.md).

```csharp
using System.Windows;
using System.Windows.Media;

public sealed class VideoSurface : FrameworkElement
{
    private readonly MediaPlayer _player = new();

    public VideoSurface()
    {
        _player.Open(new Uri("Assets/clip.mp4", UriKind.Relative));
        _player.Play();
        Unloaded += (_, _) => _player.Close();
    }

    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawVideo(_player, new Rect(0, 0, ActualWidth, ActualHeight));
}
```

A `VideoDrawing` holds the same pair, a player and a rectangle, as a drawing object.

## Advanced: control playback with a timeline

A `MediaTimeline` describes when and how often media plays. A [clock](animation-advanced.md#control-a-running-animation) runs it. Most applications control `MediaPlayer` directly. Use a timeline only when media must follow WPF timing.

```csharp
using System.Windows.Media;
using System.Windows.Media.Animation;

var timeline = new MediaTimeline(new Uri("Assets/clip.mp4", UriKind.Relative))
{
    RepeatBehavior = RepeatBehavior.Forever,
};
MediaClock clock = timeline.CreateClock();
_player.Clock = clock;   // the clock now controls the player

clock.Controller!.Pause();
clock.Controller.Resume();
_player.Clock = null;    // control it directly again
```

## Set up the machine

The `RPF.Media` package plays media on the `Portable` backend. The SDK adds it to application projects by default. To leave it out, set `RPFEnableMedia` to `false`.

```xml
<PropertyGroup>
  <RPFEnableMedia>false</RPFEnableMedia>
</PropertyGroup>
```

The package does not include FFmpeg, the library that decodes audio and video. The machine that runs your application needs these:

| Need | Detail |
| --- | --- |
| FFmpeg shared libraries | Version 6.1 to 9: `avformat`, `avcodec`, `avutil`, `swscale` and `swresample`. Install them with the system package manager, or place them beside your application. |
| Sound output on Linux | The PulseAudio client library `libpulse-simple` and a running sound server. PipeWire also serves it. |
| Sound output on Windows and macOS | The system sound services. |

The file types you can play depend on your FFmpeg build. Check the license of the FFmpeg build you ship. See [Set up Linux](../getting-started/linux-setup.md).

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    File(["Media file"]):::neutral --> Decode(["FFmpeg decodes"]):::model
    Decode -->|"Video frames"| Element(["MediaElement or DrawVideo"]):::view
    Element --> Screen(["Screen"]):::view
    Decode -->|"Audio"| Sound(["System sound service"]):::model
    Sound --> Speakers(["Speakers"]):::neutral
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Play from the web

`http` and `https` addresses work. RPF downloads them itself and sends no sign-in details. The server must support byte ranges for you to seek.

## Limits

These apply to the `Portable` backend.

- Rotated video and HDR (high dynamic range) video fail with an error.
- At any speed other than `1`, the sound is muted.
- A `pack://application` resource file cannot be played. Use a file beside the application.
- Without a working sound device, a file with sound fails.
- `rtsp`, `ftp`, `mms`, proxy settings and streams as sources are not supported.
- A storyboard cannot drive media.
- The portable XAML compiler does not accept `MediaTimeline`, `VideoDrawing` or `SoundPlayerAction` in XAML. Create them in C#.

## Go deeper

### How it works

| Thread | Work |
| --- | --- |
| UI thread | Your calls on [`MediaPlayer`](../reference/system-windows-media.md), and the events. |
| `RPF media native actor` | Manages the open sessions. |
| `rpf-media-decode` | One per session. Reads and decodes with FFmpeg. |
| `rpf-media-audio` | Sends sound to the system. |

`FFmpegMediaProvider` opens a session for each source. Video is decoded on the processor and converted to RGBA. The renderer draws the latest frame each time it draws the element.

Windows uses `winmm`. macOS uses an AudioToolbox queue. Linux uses PulseAudio.

### Every option

| Member | Default | Range |
| --- | --- | --- |
| `Volume` | `0.5` | `0` to `1` |
| `Balance` | `0` | `-1` to `1` |
| `IsMuted` | `false` | |
| `SpeedRatio` | `1` | `0` or more, finite |
| `ScrubbingEnabled` | `false` | Shows a new frame when you seek while paused. |

The default budget for each session is 100,000,000 bytes of video and 250 milliseconds of audio.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Volume` or `Balance` out of range | `ArgumentOutOfRangeException`. |
| A negative `Position` | `ArgumentOutOfRangeException`. |
| Calling `Open`, `Position` or `SpeedRatio` while a `Clock` controls the player | `InvalidOperationException`. |
| `Clone` of a player with an open source | `NotSupportedException`. |
| A video side above 8,192 pixels, or above the byte budget | `MediaFailed`. |
| No supported audio or video stream | `MediaFailed`. |
| A network read that takes more than 10 seconds | `MediaFailed`. |
| More than 64 open sessions | `InvalidOperationException`. |

`NaturalVideoWidth` and `NaturalVideoHeight` are `0` for sound files or a closed player. `Position` is zero until a file opens.

### Performance

- There is no hardware video decoding. Each session uses two decode threads.
- Close a player you no longer need. It holds buffers and a thread.
- A video stops a `BitmapCache` above it from being reused.

### Extend or replace it

- Set `RPFEnableMedia` to `false` to leave the package out.
- A desktop host can register its own media provider with `MediaServices` before the SDK starts.

### Differences from WPF

- FFmpeg replaces Windows Media Player, so codecs depend on the FFmpeg build.
- Speeds other than `1` mute the sound.
- Playing in reverse is not supported.

### Source

- `src/RPF.PresentationCore/MediaPlayer.cs`
- `src/RPF.Media/FFmpegMediaProvider.cs`
- `src/RPF.Media/Engine/MediaWorker.cs`
- `src/RPF.Media/FFmpeg/MediaDecoder.cs`
- `src/RPF.Media/Audio/`

## See also

- [MediaElement](../controls/media-element.md)
- [Drawings and visuals](drawings-and-visuals.md)
- [Animation](animation.md)
