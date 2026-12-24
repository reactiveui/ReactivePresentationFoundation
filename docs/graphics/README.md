# Graphics, animation and media

[Docs](../README.md) > Graphics, animation and media

This section shows you how to draw shapes, paint them, move them, show pictures and text, and play sound and video. It also covers 3D scenes.

The pages use the XAML and C# of WPF.

> [!IMPORTANT]
> **Limit: the portable XAML compiler accepts only some graphics elements.** Each page says which parts you write in C#.

## Pages

| Page | What it covers |
| --- | --- |
| [Shapes](shapes.md) | Rectangles, ellipses, lines and paths. |
| [Brushes and pens](brushes.md) | Colors, gradients, picture fills and outlines. |
| [Transforms](transforms.md) | Move, resize, rotate and slant things. |
| [Geometry](geometry.md) | Describe outlines, combine them and test what is inside them. |
| [Images and bitmaps](images-and-bitmaps.md) | Show, create and save pictures. |
| [Animation](animation.md) | Change a value smoothly over time. |
| [Text and fonts](text-and-fonts.md) | Choose fonts, lay out text and draw it. |
| [Drawings and visuals](drawings-and-visuals.md) | Draw your own graphics in code. |
| [Effects and caching](effects.md) | Blur, drop shadow, custom pixel shaders and bitmap caching. |
| [Advanced animation](animation-advanced.md) | Key frames, easing, paths, clocks and frame callbacks. |
| [Media playback](media-playback.md) | Play video and sound. |
| [3D graphics](3d.md) | Cameras, lights and 3D models. |
| [How RPF draws](rendering.md) | The rendering engine, the graphics processor and pixel snapping. |

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    content(["Shapes, pictures, text, 3D, video"]):::view
    look(["Brushes, geometry, transforms, effects"]):::vm
    motion(["Animation"]):::vm
    render(["How RPF draws"]):::model
    look -->|"change how it looks"| content
    motion -->|"changes values over time"| look
    content -->|"drawn by"| render
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Where to start

If you are new to WPF, read these pages in order:

1. [Shapes](shapes.md)
2. [Brushes and pens](brushes.md)
3. [Transforms](transforms.md)
4. [Animation](animation.md)
5. [Images and bitmaps](images-and-bitmaps.md)
6. [Text and fonts](text-and-fonts.md)

Then pick the page for the task you have. Read [How RPF draws](rendering.md) last.

## Units on screen

Every size on these pages is in [device-independent units](../core-concepts.md#what-a-window-is-made-of). At 100% scaling, one unit is one pixel. At 200% scaling, one unit is two pixels.

## See also

- [Documentation home](../README.md)
- [Fundamentals](../fundamentals/README.md)
- [Controls](../controls/README.md)
- [Glossary](../glossary.md)
