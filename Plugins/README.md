# RPF editor plugins

The plugins add a XAML editor with a live preview to your editor. XAML is the markup language that describes a WPF window.

| Plugin | Editor | Guide |
| --- | --- | --- |
| RPF XAML Designer | JetBrains Rider | [Rider](RPF.Rider/README.md) |
| RPF & WPF XAML Designer | Visual Studio Code | [VS Code](RPF.VSCode/README.md) |

Both use the same preview host, `RPF.Designer.Host`. It compiles your XAML with the RPF XAML compiler and draws it with RPF's own renderer. The result is not identical to Visual Studio's designer.

Release packages are signed. See [sign and check the plugins](Signing/README.md).

## Projects in this folder

| Folder | What it is |
| --- | --- |
| `RPF.Designer.Host` | The .NET 10 console program that renders the preview. It reads and writes one JSON message per line. |
| `RPF.Rider` | The Rider plugin, written in Kotlin. |
| `RPF.VSCode` | The VS Code extension, written in TypeScript. |
| `Signing` | How release packages are signed. |
| `tests` | A .NET tool that renders every sample XAML file with the designer host. |

## Render the samples

From the root of a trusted checkout, run `dotnet run --project Plugins/tests -c Release`. The tool uses the referenced host directly, skips linked files and directories, and prints the location of a fresh temporary directory for the PNGs. It reports each file, including application and resource dictionaries with no design surface, and returns a nonzero exit code if any file fails.

## How the preview is built

1. The host reads the document and removes design-time and event attributes.
2. It compiles the XAML with your project's `.cs` files, so converters and view models resolve. If the project does not build, it renders the page alone and reports the errors.
3. It runs `InitializeComponent`, lays out the elements and renders them to an image.
