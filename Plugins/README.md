# RPF plugins

- **VS Code**: [RPF.VSCode](RPF.VSCode) — XAML editor + live preview for WPF and RPF projects, reusing the same designer host as Rider.

CI packages both plugins with canonical RPF icons and the release version. Rider uses a native ZIP signature; VS Code includes detached Certum author provenance sidecars, which do not grant Microsoft Marketplace trust. See [release signatures and verification](Signing/README.md).
- **Rider**: described below.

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
- Click any component to get a property editor for it: every property the RPF runtime exposes for that type, grouped (Common, Text, Brush, Layout, Other), with typed editors (text, number, True/False and enum drop-downs, colour picker, thickness), attached properties for the parent panel, a search box and a "Set only" filter. Values written in the XAML are bold; unset ones show the runtime default.
- Edits (typing, property editor, drag, drop) re-render the view automatically; a half-typed or invalid document keeps the last good image and reports the error line. The artboard follows the editor size (UserControls size to their content, or `d:DesignWidth`/`d:DesignHeight`).
- Only supported controls and properties are offered: the host reports which element types the RPF compiler accepts, drops anything marked or known to be unsupported on the current OS (e.g. Win32 interop on Linux/macOS) and controls whose native libraries are not shipped (MediaElement, WebBrowser, Viewport3D).
- Outline tree, wrap-in-container, zoom, grid overlay, dark surface.
- Every design action is a normal document edit, so undo/redo and VCS work.
- Enabled automatically for projects using `ReactiveUI.RPF.Sdk` or `RPF.*` packages (setting to enable for all XAML).

### How the preview is built

1. Parse the document, give every designable element a generated `x:Name`, strip design-time and event attributes.
2. Copy the project's XAML into a temp directory and run `RPF.Xaml.Compiler`; compile the generated C# with the project's `.cs` files (so converters and view models resolve). If the full project does not build, fall back to the page alone and report both errors.
3. Load the assembly in a collectible `AssemblyLoadContext`, run `InitializeComponent`, measure/arrange, render with Skia to PNG and return element rectangles with their source positions.

### Requirements

- Rider 2025.2 or newer (built against 2026.2), with the .NET 10 runtime on the machine. A later runtime alone does not satisfy the bundled host's .NET 10 requirement. The minimum IDE version is a metadata target; verify the plugin on the Rider version you deploy.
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

### Tests

| Test | What it proves |
| --- | --- |
| `Plugins/tests/sweep.py <host-dir> <repo> <out-dir> [dotnet]` | Renders every `samples/**/*.xaml` through the published host and writes PNGs. Run on Windows and Linux; `Application` and `ResourceDictionary` roots correctly report "no design surface". |
| `RPF.Rider` `DesignerEditorIntegrationTest` | Real editor stack on a real platform: provider selection, split editor, host process, render of 9 sample views, click-to-select with caret sync, property edit, resize, toolbox drop, delete, undo restoring the original text, syntax-error handling. |
| `XamlScannerTest` | XAML text scanner and JSON protocol. |

Headless platform tests cannot run on Rider itself (its services need a backend solution), so they run on a sibling JetBrains IDE of the same platform build: `./gradlew test -PriderLocalPath=<RustRover or IDEA install>` or `-PtestPlatform=idea` to download IntelliJ IDEA.

### Limitations

- The preview covers what the portable RPF compiler/runtime supports; unsupported markup shows the compiler's diagnostic and keeps the last good image.
- Custom controls resolve from project sources compiled with the page; controls from external assemblies are not referenced yet.
- In Rider remote development the host runs on the frontend machine, so project sources may be unavailable and only the isolated page is rendered.
- Triggers, animations and templates are rendered in their initial state; there is no property-element or resource editor yet.
- The preview is RPF's portable (Skia) rendering, not Microsoft WPF. Visual Studio's designer renders with real WPF, so pixels are not identical: fonts differ per OS, and the portable runtime currently draws some controls differently (e.g. checked CheckBox glyph, Label padding). Layout and structure match closely.
