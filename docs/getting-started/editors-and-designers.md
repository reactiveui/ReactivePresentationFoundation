# Editors and designers

[Docs](../README.md) > [Getting started](README.md) > Editors and designers

**In one line:** use your usual editor for RPF, and a designer to preview your XAML.

You can write an RPF app in Visual Studio, Rider or VS Code. A designer is a tool that shows your XAML as a picture while you edit it.

> [!IMPORTANT]
> **Limit: the Rider and VS Code previews are partial.** Triggers, animations and templates show their starting state. Custom controls appear only when their source is in your project. See [the limits of the previews](#check-the-limits-of-the-previews).

## Build once to get code completion

Build your project before you expect code completion:

```sh
dotnet build
```

The build creates the C# for your XAML, including the fields for each `x:Name`. Your editor can then find names such as `NameBox`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    name(["1. You add an x:Name in XAML"]):::view
    build(["2. You run dotnet build"]):::model
    files(["3. The build writes C# files in obj/rpf-xaml"]):::neutral
    complete(["4. Your editor completes the new name"]):::view
    name --> build
    build --> files
    files --> complete
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Use Visual Studio on Windows

Open your project as usual. If it targets a Windows framework, such as `net11.0-windows`, Visual Studio uses Microsoft's WPF designer.

> [!WARNING]
> **Watch out: the designer is not your backend.** For a Windows target, the editor works with Microsoft's WPF even when you set `RPFBackend` to `Portable`. Run the app to see how the portable backend draws it.

> [!IMPORTANT]
> **Limit: build a `Portable` app with `dotnet`.** A build inside Visual Studio stops with `RPF0011`. Run `dotnet build` or `dotnet run` in a terminal instead.

## Preview XAML in Rider

The RPF XAML Designer plugin adds a split view: XAML on one side, a picture on the other. It works on Windows, Linux and macOS.

You need Rider 2025.2 or newer and the .NET 10 runtime.

1. Get the Rider plugin ZIP file from an RPF release.
2. In Rider, open **Settings**, then **Plugins**.
3. Choose **Install Plugin from Disk** and select the ZIP file.
4. Restart Rider if it asks.
5. Open a XAML file and select the designer view.

If Rider cannot find `dotnet`, set its path in the RPF designer settings.

The Rider designer opens only for RPF projects. To use it elsewhere, open the RPF XAML Designer settings and turn on **Use the designer for every XAML file**. The same page sets the redraw delay and a dark background.

## Preview XAML in VS Code

The RPF and WPF XAML Designer extension shows a live preview. It works on Windows, Linux and macOS.

You need VS Code 1.90 or newer and the .NET 10 runtime.

1. Get the extension file (`.vsix`) from an RPF release.
2. In VS Code, run **Extensions: Install from VSIX** and select the file.
3. Trust your workspace. The preview runs your project code, so it is off in Restricted Mode.
4. Open a XAML file.
5. Run **RPF: Open XAML Preview to the Side**, or press `Ctrl+K Ctrl+Shift+V` (`Cmd+K Cmd+Shift+V` on macOS).

| Setting | What it does |
| --- | --- |
| `rpf.designer.dotnetPath` | Sets the path to `dotnet`. |
| `rpf.designer.refreshOn` | Redraws as you type or when you save. |
| `rpf.designer.darkSurface` | Uses a dark drawing area. |
| `rpf.designer.autoOpen` | Opens the preview for the first XAML file you open. |
| `rpf.designer.hostPath` | Uses another copy of the preview program. |
| `rpf.designer.refreshDelay` | Milliseconds to wait after typing. The default is 400. |
| `rpf.designer.defaultWidth` | Preview width when the XAML gives no size. The default is 640. |
| `rpf.designer.defaultHeight` | Preview height when the XAML gives no size. The default is 400. |
| `rpf.designer.projectKind` | Sets the project label: `auto`, `wpf` or `rpf`. |

Set `dotnetPath` and `hostPath` in your user settings. Workspace settings cannot change them. To size a preview, set `d:DesignWidth` and `d:DesignHeight` in your XAML.

## Edit a screen in either preview

- Show windows, user controls and pages. A user control is a reusable piece of screen.
- Select an element by clicking it, and jump to its XAML.
- Drag controls from a toolbox, move them and resize them.
- Show the element tree and edit properties.
- Keep the last good picture and show the error when your XAML has a mistake.

Every change in the designer edits your XAML, so undo works as usual.

## Check the limits of the previews

- They draw with the portable RPF renderer, not Microsoft's WPF. Fonts and some controls can look different.
- Controls from other compiled libraries do not load.
- `MediaElement`, `WebBrowser` and `Viewport3D` are not offered.
- A preview is not hot reload. It does not change an app that is already running.

## Go deeper

### How it works

**Code completion.** A design-time build is the quick build an editor runs to learn your code. The SDK skips the XAML compiler in that build.

The editor sees the `.g.cs` files that your last real build left in `obj/rpf-xaml/`. A new `x:Name` shows up after you build again.

On Windows, a design-time build of a `-windows` project with `UseWPF` uses `WindowsWpf`.

**The preview host.** `RPF.Designer.Host` is a .NET 10 console program. It reads one JSON request per line and writes one JSON response per line. The response holds a PNG image, the element tree and the diagnostics.

For each picture, the host builds your project in memory:

1. It looks for a `.csproj` file in the page's folder and up to seven folders above it.
2. It builds the referenced projects first.
3. It adds your `.cs` files, but skips `Program.cs`, `*.g.cs` and `*.Designer.cs`. The limit is 800 files.
4. It runs the RPF XAML compiler on your pages, with a limit of 300 files.
5. It adds the resources from `App.xaml` to the page you edit.
6. If the whole project does not build, it tries the one page alone and reports the errors.

Because the host uses the same compiler, a preview reports `RPF1001` for the same XAML as a build.

### Extend or replace it

The VS Code settings in [Preview XAML in VS Code](#preview-xaml-in-vs-code) replace the preview host or the `dotnet` path. An empty `dotnetPath` searches `DOTNET_ROOT`, `PATH` and the standard install folders.

### Differences from WPF

- The previews do not use Microsoft's designer. They draw with RPF, for WPF projects too.
- The host does not run your app's startup code. It creates the page and calls `InitializeComponent`.

### Source

- `Plugins/RPF.Designer.Host/`
- `Plugins/RPF.VSCode/`
- `Plugins/RPF.Rider/`
- `src/RPF.Sdk/Sdk/Sdk.targets`

## See also

- [Build your first app](your-first-app.md)
- [Troubleshooting](troubleshooting.md)
