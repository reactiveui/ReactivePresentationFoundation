# Native dependencies

[Docs](../README.md) > [Platforms](README.md) > Native dependencies

**In one line:** check which libraries your user's computer must have before your app can run.

A **native library** is compiled code that is not .NET, and RPF relies on several. Some are copied into your publish output, so they travel with your app. Others must already be installed on your user's computer.

This page covers the `Portable` backend. With `WindowsWpf`, you need only what .NET needs.

> [!WARNING]
> **Watch out: a missing library shows up only when the app runs.** The build still succeeds. RPF does not install any system library.

## What ships with your app

The SDK brings the graphics and text libraries ([Skia](../graphics/rendering.md) and HarfBuzz) as NuGet packages. `dotnet publish` copies them into your output. You install nothing for them.

## Provide libraries on Linux

| Library | Feature | Needed when |
| --- | --- | --- |
| A Wayland session | Windows and input. | Always. There is no X11 window support. |
| `libxkbcommon` | Turning key presses into text. | Always. |
| EGL and OpenGL ES (`libEGL.so.1`, `libGLESv2.so.2`) | Drawing on screen. | Always. |
| Fontconfig (`libfontconfig.so.1`) | Finding fonts. | Always, unless you set the font variables. See [Linux](linux.md). |
| Fonts | Showing text. | Always. |
| GTK 3 (`libgtk-3.so.0`) | File dialogs and system colors. | Your app uses dialogs or follows the theme. |
| Vulkan loader and driver | Drawing with the graphics processor. | Optional. |
| FFmpeg | Playing audio and video. | `MediaElement` or `MediaPlayer`. |
| PulseAudio library (`libpulse-simple.so.0`) | Sound. PipeWire also provides it. | Media with sound. |
| Servo engine | Web pages. | `WebBrowser`. |

For install commands, read [Set up Linux](../getting-started/linux-setup.md).

## Provide libraries on Windows

| Library | Feature | Needed when |
| --- | --- | --- |
| FFmpeg DLL files | Playing audio and video. | `MediaElement` or `MediaPlayer`. |
| Servo engine | Web pages. | `WebBrowser`. |

Windows provides the rest, including sound output.

## Provide libraries on macOS

| Library | Feature | Needed when |
| --- | --- | --- |
| FFmpeg | Playing audio and video. | `MediaElement` or `MediaPlayer`. |
| MoltenVK or a Vulkan loader | Drawing with Vulkan. | Optional. |
| Servo engine | Web pages. | `WebBrowser`. |

macOS provides sound output.

## Match features to libraries

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Media(["Audio and video"]):::view
    Web(["WebBrowser"]):::view
    Dialogs(["File dialogs on Linux"]):::view
    Vulkan(["Vulkan drawing"]):::view
    Ffmpeg(["FFmpeg"]):::model
    Servo(["Servo engine"]):::model
    Gtk(["GTK 3"]):::model
    Loader(["Vulkan loader or MoltenVK"]):::model
    Media --> Ffmpeg
    Web --> Servo
    Dialogs --> Gtk
    Vulkan --> Loader
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Provide FFmpeg

**FFmpeg** is a set of free libraries for audio and video. RPF uses FFmpeg 6.1 to 9. It does not ship in your publish output.

RPF needs these five libraries from one FFmpeg release: `avformat`, `avcodec`, `avutil`, `swscale` and `swresample`.

| System | How RPF finds them |
| --- | --- |
| Linux | The system library search, for names such as `libavcodec.so.61`. |
| Windows | The normal DLL search, such as your app folder, for names such as `avcodec-61.dll`. |
| macOS | The system search, then `/opt/homebrew/lib` and `/usr/local/lib`. |

The number in each name depends on the FFmpeg release.

Which video and audio formats play depends on how your FFmpeg was built.

## Leave a feature out

Each optional feature has a switch. All are on by default in portable apps.

```xml
<PropertyGroup>
  <RPFEnableMedia>false</RPFEnableMedia>
  <RPFEnableViewport3D>false</RPFEnableViewport3D>
  <RPFEnableWebBrowser>false</RPFEnableWebBrowser>
</PropertyGroup>
```

`Viewport3D` needs no native library of its own.

## Copy your own native files into the output

You can have the SDK copy libraries you supply. Set `RPFOptionalNativeAssetsRoot`, `RPFOptionalNativeNoticesRoot` and an explicit `RuntimeIdentifier`. Then list the files.

```xml
<ItemGroup>
  <RPFOptionalNativeDependency Include="$(MSBuildProjectDirectory)/natives/libExample.so" />
  <RPFOptionalNativeTreeFile Include="$(MSBuildProjectDirectory)/plugins/libplugin.so">
    <DestinationPath>lib/plugins/libplugin.so</DestinationPath>
  </RPFOptionalNativeTreeFile>
</ItemGroup>
```

The first item goes beside your app. The second goes to its `DestinationPath`. The full rules and error codes are in [Web browser engine](web-browser-engine.md).

> [!NOTE]
> **Check each license before you ship.** Do this for every library.

## Check the target computer

Run your published app on a clean computer of each system you support. Play a media file and open a web page if your app does those things.

## Go deeper

### How it works

RPF loads native libraries at run time, when a feature first needs them. A library that is missing does not stop the build or the startup of unrelated features.

For FFmpeg, RPF tries whole releases from newest to oldest, by the major number of `libavformat`: 63 down to 60. All five libraries must come from the same release. The result is cached, so it searches only once.

On macOS, a name that the normal search does not find is tried in `/opt/homebrew/lib` and then `/usr/local/lib`.

### Exceptions and edge cases

| Missing piece | What happens |
| --- | --- |
| Vulkan or Metal library | No GPU drawing. RPF draws on the processor. |
| EGL library on Linux | RPF catches the load error and does not use EGL drawing. |
| Fontconfig on Linux | RPF cannot search for fonts. Set the `RPF_FONT_*` variables. |
| Audio library | RPF catches the load error. |

### Performance

GPU drawing is an optional speed-up. `RPF_RENDERER=cpu` turns it off, and `RPF_RENDERER=gpu` also allows a software driver.

### Extend or replace it

| MSBuild property | Effect |
| --- | --- |
| `RPFEnableMedia` | `false` leaves out `RPF.Media`. |
| `RPFEnableViewport3D` | `false` leaves out `RPF.Viewport`. |
| `RPFEnableWebBrowser` | `false` leaves out `RPF.Browser.Servo`. |
| `RPFIncludeNativeGeometry` | `true` adds `RPF.Native`. |

### Source

- `src/RPF.Media/FFmpeg/FFmpegLibraries.cs` and `AvLayout.cs`
- `src/RPF.Gpu/GpuContextFactory.cs`
- `src/RPF.Platform/GpuRendering.cs`
- `src/RPF.Sdk/Sdk/DesktopNativeAssets.targets`

## See also

- [Linux](linux.md)
- [Web browser engine](web-browser-engine.md)
- [Media playback](../graphics/media-playback.md)
