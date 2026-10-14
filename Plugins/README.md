# RPF plugins

## RPF XAML Designer for JetBrains Rider

A Visual Studio style split code/design editor for RPF XAML that runs on **Windows, Linux and macOS** (x64 and arm64).

| Project | Purpose |
| --- | --- |
| [RPF.Designer.Host](RPF.Designer.Host) | Cross-platform .NET 10 console host. Compiles a XAML document with the real `RPF.Xaml.Compiler` (plus Roslyn), instantiates it and renders it with `RPF.Wpf.Skia`. Speaks line-delimited JSON on stdin/stdout. |
| [RPF.Rider](RPF.Rider) | Kotlin IntelliJ Platform plugin (Rider). Provides the split editor, design surface, toolbox, outline and property grid, and talks to the host. |

### Features

- Code + design split for `Window`, `UserControl`, `Page` and other visual roots (`Application` and `ResourceDictionary` have no surface).
- Live preview using RPF's own renderer, so output matches the runtime. `d:DesignWidth`/`d:DesignHeight` are honoured; `d:`/`mc:` content and event handler attributes are stripped for the preview.
- Select by clicking; the caret and selection stay in sync both ways. Drag to move, handles to resize, arrow keys to nudge, Delete to remove.
- Drag controls from the toolbox (or double-click) into the surface. Canvas drops set `Canvas.Left/Top`, Grid drops set alignment and `Margin`.
- Outline tree, property grid (add, edit, remove attributes), wrap-in-container, zoom, grid overlay, dark surface.
- Every design action is a normal document edit, so undo/redo and VCS work.
- Enabled automatically for projects using `RPF.Sdk` or `RPF.*` packages (setting to enable for all XAML).

### How the preview is built

1. Parse the document, give every designable element a generated `x:Name`, strip design-time and event attributes.
2. Copy the project's XAML into a temp directory and run `RPF.Xaml.Compiler`; compile the generated C# with the project's `.cs` files (so converters and view models resolve). If the full project does not build, fall back to the page alone and report both errors.
3. Load the assembly in a collectible `AssemblyLoadContext`, run `InitializeComponent`, measure/arrange, render with Skia to PNG and return element rectangles with their source positions.

### Requirements

- Rider 2025.2 or newer (built against 2026.2), .NET 10 runtime or newer on the machine.
- The plugin bundles the host, so no RPF packages need installing for the designer itself.

### Build

```text
cd Plugins/RPF.Rider
./gradlew buildPlugin                       # build/distributions/rpf-xaml-designer-*.zip
./gradlew test
./gradlew runIde -PopenProject=<path to .csproj or folder>
# Offline / use an installed Rider instead of downloading one:
./gradlew buildPlugin -PriderLocalPath=/path/to/Rider
```

`buildPlugin` runs `dotnet publish` on the host (framework-dependent, only win/linux/osx native Skia runtimes kept, ~43 MB zip). The JDK used must be 21 or newer (Rider's bundled JBR works). Install via *Settings | Plugins | Install from Disk*.

### Limitations

- The preview covers what the portable RPF compiler/runtime supports; unsupported markup shows the compiler's diagnostic and keeps the last good image.
- Custom controls resolve from project sources compiled with the page; controls from external assemblies are not referenced yet.
- In Rider remote development the host runs on the frontend machine, so project sources may be unavailable and only the isolated page is rendered.
- Triggers, animations and templates are rendered in their initial state; there is no property-element or resource editor yet.
- Pointer interaction (drag/resize/drop) was not exercised in a live IDE session here; the host, parsing and edit logic are covered by build and unit tests.
