# Platforms and architecture

[Docs](../README.md) > Platforms and architecture

Start here when your question depends on the operating system, such as how to run on Linux or how to copy to the clipboard. These pages also explain how RPF is put together.

> [!IMPORTANT]
> **Limit: RPF is a development preview.** Some platform features are partial. Each page states its limits where that matters.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Window(["Your window"]):::view
    Wpf(["WindowsWpf: Microsoft's WPF"]):::model
    Portable(["Portable: drawn with Skia"]):::model
    Windows(["Windows window"]):::view
    Linux(["Wayland window on Linux"]):::view
    Mac(["AppKit window on macOS"]):::view
    Window --> Wpf
    Window --> Portable
    Wpf --> Windows
    Portable --> Windows
    Portable --> Linux
    Portable --> Mac
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Pages

| Page | What it covers |
| --- | --- |
| [Windows](windows.md) | Both backends on Windows, and the APIs that only work on Windows. |
| [Linux](linux.md) | Wayland windows, title bars, fonts, D-Bus and file dialogs. |
| [macOS](macos.md) | What a macOS project needs and what is early. |
| [Accessibility](accessibility.md) | Screen reader support and UI Automation. |
| [Clipboard](clipboard.md) | Copy and paste text, images, files and your own data. |
| [Drag and drop](drag-and-drop.md) | Drag data between elements and between apps. |
| [Text input and IME](text-input-and-ime.md) | Typed text, input method editors and keyboard languages. |
| [Touch, stylus and manipulation](touch-stylus-and-manipulation.md) | Fingers, pens, pan, pinch and rotate. |
| [System settings](system-settings.md) | Colors, fonts, high contrast, scaling, light and dark. |
| [Web browser engine](web-browser-engine.md) | Ship the Servo engine for `WebBrowser`. |
| [Native dependencies](native-dependencies.md) | Libraries your users' computers need. |
| [Native AOT and trimming](native-aot-and-trimming.md) | Why portable apps cannot use them yet, and how to publish. |
| [Architecture](architecture.md) | The layers and every package. |
| [Precompiled WPF assemblies](precompiled-wpf-assemblies.md) | Advanced: use a WPF library you cannot rebuild. |
| [Windows interop](interop.md) | Advanced: `System.Windows.Interop` on each operating system. |

## Reading order for a newcomer

1. Read the page for the operating system you ship to: [Windows](windows.md), [Linux](linux.md) or [macOS](macos.md).
2. Read [Native dependencies](native-dependencies.md) before you give your app to someone else.
3. Read [System settings](system-settings.md) and [Accessibility](accessibility.md) so your app suits your users.
4. Read [Clipboard](clipboard.md), [Drag and drop](drag-and-drop.md), [Text input and IME](text-input-and-ime.md) or [Touch, stylus and manipulation](touch-stylus-and-manipulation.md) when your app needs them.
5. Read [Web browser engine](web-browser-engine.md) if your app shows web pages.
6. Read [Native AOT and trimming](native-aot-and-trimming.md) before you change publish settings.
7. Leave [Architecture](architecture.md), [Precompiled WPF assemblies](precompiled-wpf-assemblies.md) and [Windows interop](interop.md) until you need them.

New to RPF? Start with [Getting started](../getting-started/README.md).
