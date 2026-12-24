# ReactiveUI.RPF.Sdk

This is the project SDK for RPF apps and control libraries. An SDK is a set of build rules and default packages for a project. It builds WPF-style XAML and C# for Windows, Linux and macOS.

## When you need it

Name it in the first line of your project file. Do not add it as a `PackageReference`.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

`VERSION` is the version of this package.

## Choose the backend and options

| Property | Effect |
| --- | --- |
| `RPFBackend` | `Portable` uses RPF's own runtime. `WindowsWpf` uses Microsoft's WPF, on Windows only. |
| `RPFEnableWebBrowser`, `RPFEnableMedia`, `RPFEnableViewport3D` | On by default for portable apps. Set to `false` to leave one out. |
| `RPFEnableLinuxDbus`, `RPFEnableLinuxAtSpi` | Off by default. Set to `true` to add the Linux packages. |

## Limits

- RPF is a development preview. Some WPF behavior is partial.
- The XAML compiler needs the .NET 10 runtime.
- Linux needs Wayland. macOS needs a `-macos` target framework.
- Windows Forms interop does not work with the portable backend.

## Documentation

- [Install the SDK](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/installation.md)
- [Project options](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/project-options.md)
- [Documentation home](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/README.md)

## License

MIT license. External libraries keep their own licenses.
