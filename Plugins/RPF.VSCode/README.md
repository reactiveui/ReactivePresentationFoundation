# RPF & WPF XAML Designer for VS Code

A XAML editor with a **live rendered preview**, outline, toolbox and property inspector for **WPF** and **Reactive Presentation Foundation (RPF)** projects. Runs on **Windows, Linux and macOS** (x64 and arm64).

It reuses [RPF.Designer.Host](https://github.com/ChrisPulman/ReactivePresentationFoundation/tree/main/Plugins/RPF.Designer.Host), the same engine as the [Rider plugin](https://github.com/ChrisPulman/ReactivePresentationFoundation/tree/main/Plugins/RPF.Rider): the document is compiled with the real `RPF.Xaml.Compiler`, instantiated and rendered with `RPF.Wpf.Skia`. Supported WPF XAML renders through the same pipeline; the badge in the toolbar shows whether the nearest project is **RPF** (`ReactiveUI.RPF.Sdk` / `RPF.*` packages) or **WPF** (`UseWPF`). The preview is RPF's portable Skia rendering, so fonts and some control glyphs differ from Visual Studio's designer.

## Use

Open a `.xaml` file, then run **RPF: Open XAML Preview to the Side** (editor title button, explorer context menu, or `Ctrl+K Ctrl+Shift+V` / `Cmd+K Cmd+Shift+V`).

- Edit the XAML in the normal VS Code editor; the preview re-renders as you type (or on save, see `rpf.designer.refreshOn`). Invalid XAML keeps the last good image, shows the error and adds it to the Problems panel.
- Click an element to select it; the caret moves to it. Moving the caret selects the element in the preview.
- Drag handles to resize (sets `Width`/`Height`); drag inside a `Canvas` to move (sets `Canvas.Left/Top`); arrow keys nudge, `Delete` removes.
- Drag a control from the **Toolbox** onto the artboard (or double-click to add to the selection). Only controls the host's compiler supports on the current OS are offered.
- The **Outline** tab shows the element tree. The property inspector lists every runtime property for the element (bold = set in XAML), with typed editors and attached properties for the parent panel. "Wrap in…" and "Delete" are available per element.
- Every action is a normal document edit, so undo/redo and source control work.

## Requirements

- VS Code 1.90 or newer.
- A trusted workspace. The designer is disabled in Restricted Mode because previewing compiles and runs workspace project code.
- The **.NET 10 runtime** on the machine (`dotnet` on `PATH`, `DOTNET_ROOT`, or `rpf.designer.dotnetPath`). A later runtime alone does not satisfy the bundled host's .NET 10 requirement.

## Settings

| Setting | Purpose |
| --- | --- |
| `rpf.designer.dotnetPath` | User-level path to `dotnet`; workspace settings cannot override it. |
| `rpf.designer.hostPath` | User-level `RPF.Designer.Host.dll` (or folder); workspace settings cannot override it. |
| `rpf.designer.refreshOn` / `refreshDelay` | Render on change (debounced) or on save. |
| `rpf.designer.darkSurface` | Dark artboard. |
| `rpf.designer.defaultWidth` / `defaultHeight` | Artboard size when the root has none (`d:DesignWidth/Height` and explicit sizes win). |
| `rpf.designer.projectKind` | Force `wpf` or `rpf` instead of auto-detection. |
| `rpf.designer.autoOpen` | Open the preview beside each XAML file you open. |

## Build

```text
cd Plugins/RPF.VSCode
npm ci
npm run host        # dotnet publish of RPF.Designer.Host into ./host (needs the repo's .NET SDK)
npm run compile
npm test            # scanner/edit unit tests + a real render through the host (skipped without dotnet)
npm run package     # rpf-xaml-designer-<version>.vsix
```

`F5` in VS Code (folder `Plugins/RPF.VSCode`) starts an Extension Development Host; without `npm run host` it falls back to `Plugins/RPF.Designer.Host/bin/{Release,Debug}/net10.0`. Set `RPF_HOST_PATH` to test against another host build.

## Limitations

- Same as the Rider plugin: only what the portable RPF compiler/runtime supports renders; custom controls resolve from the project's own `.cs` files, not external assemblies.
- Triggers, animations and templates render in their initial state; there is no resource/property-element editor yet.
- No native Microsoft WPF rendering on Windows; WPF projects are rendered by the RPF runtime.
