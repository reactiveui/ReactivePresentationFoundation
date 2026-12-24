# RPF & WPF XAML Designer for VS Code

A XAML editor with a live preview, outline, toolbox and property inspector for WPF and RPF projects. It runs on Windows, Linux and macOS.

## Requirements

- VS Code 1.90 or later.
- The .NET 10 runtime. A later runtime alone is not enough.
- A trusted workspace. The preview compiles and runs code from your project, so it is off in Restricted Mode.

## Install

1. Get the VSIX file from the `signed-plugins` release artifact.
2. In VS Code, run **Extensions: Install from VSIX** and select the file.

## Use

Open a `.xaml` file, then run **RPF: Open XAML Preview to the Side**. The shortcut is `Ctrl+K Ctrl+Shift+V` (`Cmd+K Cmd+Shift+V` on macOS).

- The preview updates as you type. Invalid XAML keeps the last good image and adds the error to the Problems panel.
- Click an element to select it. The caret moves to it.
- Drag handles to resize. Drag inside a `Canvas` to move. Arrow keys nudge and Delete removes.
- Drag a control from the Toolbox onto the surface.
- Use the Outline tab and the property inspector to inspect and change elements.

A badge shows whether your project is RPF or WPF. Both are drawn by RPF.

## Settings

| Setting | Purpose |
| --- | --- |
| `rpf.designer.dotnetPath` | Path to `dotnet`. User setting only. |
| `rpf.designer.hostPath` | Path to `RPF.Designer.Host.dll`. User setting only. |
| `rpf.designer.refreshOn` | Render on change or on save. |
| `rpf.designer.refreshDelay` | Wait after typing, in milliseconds. |
| `rpf.designer.darkSurface` | Use a dark background. |
| `rpf.designer.defaultWidth`, `defaultHeight` | Size when the root element sets none. |
| `rpf.designer.projectKind` | `auto`, `wpf` or `rpf`. |
| `rpf.designer.autoOpen` | Open the preview with each XAML file. |

## Limits

- The preview shows what RPF supports, so it can differ from Microsoft's WPF.
- Controls from external assemblies are not loaded.
- Triggers, animations and templates show their first state.
- There is no resource or property element editor.

## Build the extension

You need Node, npm and the .NET SDK.

```sh
cd Plugins/RPF.VSCode
npm ci
npm run host
npm run compile
npm test
npm run package
```

Press `F5` in VS Code to start a test window. Set `RPF_HOST_PATH` to use another host build.

## License

MIT license. External libraries keep their own licenses.
