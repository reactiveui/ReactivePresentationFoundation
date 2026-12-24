# Set up Linux

[Docs](../README.md) > [Getting started](README.md) > Set up Linux

**In one line:** install a few libraries and fonts so your RPF app can run on Linux.

A Linux computer needs a few system libraries and fonts to run an RPF app. Set these up on every computer that runs your app.

## Use a Wayland session

RPF shows its windows through [Wayland](../platform/linux.md).

> [!IMPORTANT]
> **Limit: Wayland only.** RPF has no X11 window support. An X11-only desktop cannot show an RPF window.

Check your session:

```sh
echo $WAYLAND_DISPLAY
```

A Wayland session prints a name such as `wayland-0`. If nothing prints, sign out and choose a Wayland session on the sign-in screen.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    check{"Does echo $WAYLAND_DISPLAY print a name?"}:::model
    check -->|"yes"| libraries(["Install the libraries and fonts below"]):::view
    check -->|"no"| session(["Sign out and choose a Wayland session"]):::view
    session -->|"check again"| check
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Install the libraries on Fedora

This command installs what a typical app needs:

```sh
sudo dnf install libxkbcommon libglvnd-egl libglvnd-gles fontconfig freetype \
  dejavu-sans-fonts dejavu-serif-fonts dejavu-sans-mono-fonts gtk3
```

| Item | Why it is needed |
| --- | --- |
| `libxkbcommon` | Turns key presses into text. |
| `libglvnd-egl`, `libglvnd-gles` | Draw with the graphics card. |
| `fontconfig`, `freetype` | Find and load fonts. |
| DejaVu fonts | The main text fonts. Liberation fonts also work. |
| `gtk3` | Shows the open, save and folder dialogs. |

Other Linux systems use different package names for the same libraries.

## Add fonts for more languages and emoji

A font can only show the characters it contains.

> [!WARNING]
> **Watch out: text shows as boxes.** Characters that no installed font has appear as boxes. Restart your app after you install fonts.

Add fonts for Chinese, Japanese and Korean text, and for emoji:

```sh
sudo dnf install google-noto-sans-cjk-fonts google-noto-color-emoji-fonts
```

On Debian and Ubuntu, these packages are `fonts-noto-cjk` and `fonts-noto-color-emoji`.

## Set up media playback

Do this if your app uses `MediaElement` or `MediaPlayer` to play audio or video.

RPF plays media with FFmpeg, a set of free audio and video libraries. It supports FFmpeg 6.1 to 9. Sound goes through the PulseAudio library, which PipeWire also provides.

```sh
sudo dnf install ffmpeg-free pulseaudio-libs
```

> [!WARNING]
> **Watch out: missing formats on Fedora.** `ffmpeg-free` leaves out some video and audio formats. If a file does not play, check that your FFmpeg supports its format.

## Install Vulkan drivers if you need them

Vulkan is another way to use the graphics card. If your app or computer needs it, install:

```sh
sudo dnf install vulkan-loader mesa-vulkan-drivers
```

## Run under WSL2

Windows Subsystem for Linux (WSL2) runs Linux inside Windows. An RPF app there has the same needs as on any Linux computer, including a Wayland session and the libraries above.

## Set up the web browser engine

> [!IMPORTANT]
> **Limit: the web browser control needs a separate Servo engine.** Set `RPF_SERVO_ENGINE_PATH` to the full path of the engine library.

## Go deeper

### How it works

RPF loads each system library when it needs it. It uses no `libwayland`, because it speaks the Wayland protocol in C#. [Backends and platforms](backends-and-platforms.md#go-deeper) shows how it finds the socket.

| Library file | Used for | When it is missing |
| --- | --- | --- |
| `libfontconfig.so.1` | Finding fonts | RPF looks only for DejaVu and Liberation files. |
| `libxkbcommon.so.0` | Text from key presses | Optional. Keys produce no text. |
| `libEGL.so.1`, `libGLESv2.so.2` | Drawing on the graphics card | RPF tries Vulkan, then the CPU. |
| `libvulkan.so.1` | Vulkan drawing | RPF draws on the CPU. |
| `libgtk-3.so.0` | File dialogs and desktop colors | A file dialog throws `PlatformNotSupportedException`. |
| `libpulse-simple.so.0` | Sound output | RPF cannot open the sound output. |

**Fonts.** RPF looks for a font in this order:

1. The file named by the matching `RPF_FONT_*_PATH` variable.
2. The font that fontconfig matches.
3. DejaVu or Liberation files in the usual Debian and Fedora folders.

**Input methods.** `RPF_IM_MODULE` set to `ibus` or `wayland` chooses one. Otherwise RPF uses IBus when `GTK_IM_MODULE` is `ibus`. It also uses IBus when the compositor offers no text input protocol.

### Exceptions and edge cases

| Situation | Result |
| --- | --- |
| A `RPF_FONT_*_PATH` file cannot be read | `InvalidOperationException`, "The configured font is unreadable". |
| No font is found | `InvalidOperationException`, "No requested font variant is installed". |
| No Servo engine is found | `InvalidOperationException`, "The external Servo engine is missing". |

RPF looks for the Servo engine at `RPF_SERVO_ENGINE_PATH` first. That path must be absolute. Then it looks in `runtimes/<rid>/native/` and beside your app.

### Extend or replace it

**Choose the font files.** These variables also work on Windows and macOS.

| Variable | Font it sets |
| --- | --- |
| `RPF_FONT_PATH` | Regular text |
| `RPF_FONT_BOLD_PATH` | Bold text |
| `RPF_FONT_ITALIC_PATH` | Italic text |
| `RPF_FONT_BOLD_ITALIC_PATH` | Bold italic text |

```sh
RPF_FONT_PATH=/opt/myapp/fonts/Regular.ttf ./MyApp
```

**Add desktop integration.** Two options add Linux features, and both are off by default. One adds [D-Bus](../platform/linux.md) messaging and one adds screen reader support.

```xml
<PropertyGroup>
  <RPFEnableLinuxDbus>true</RPFEnableLinuxDbus>
  <RPFEnableLinuxAtSpi>true</RPFEnableLinuxAtSpi>
</PropertyGroup>
```

> [!WARNING]
> **Watch out: screen reader support does not start by itself.** The property only adds the support. Your code must also start it. See [Project options](project-options.md) and [Accessibility](../platform/accessibility.md).

Both options need the portable backend. If your project targets `net11.0-windows`, also set `RPFBackend` to `Portable`.

The [other environment variables](project-options.md) are listed with the project options.

### Source

- `src/RPF.Platform.Linux/LinuxWpfBootstrap.cs`
- `src/RPF.Wpf.Skia/SkiaFontProvider.cs`
- `src/RPF.Wayland/XkbKeyboard.cs`
- `src/RPF.Platform.Linux/IBus/LinuxInputMethodChoice.cs`
- `src/RPF.Browser.Servo/ServoBrowserBackendFactory.cs`

## See also

- [Build and publish](build-and-publish.md)
- [Troubleshooting](troubleshooting.md)
- [Linux](../platform/linux.md)
