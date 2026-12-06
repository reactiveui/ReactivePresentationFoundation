# System.Security.Permissions type forwards

WPF's `WindowsBase` assembly forwards `System.Security.Permissions.MediaPermission`, `MediaPermissionAttribute`, `MediaPermissionAudio`, `MediaPermissionImage`, `MediaPermissionVideo`, `WebBrowserPermission`, `WebBrowserPermissionAttribute` and `WebBrowserPermissionLevel` to the `System.Security.Permissions` assembly. Its `System.Xaml` assembly forwards `System.Xaml.Permissions.XamlLoadPermission` the same way. RPF's `WindowsBase` and `System.Xaml` assemblies now declare the same nine `TypeForwardedTo` attributes, so an assembly compiled against WPF that names one of these types through `WindowsBase` or `System.Xaml` binds to the type.

## How it is built

- Both projects reference the official `System.Security.Permissions` 10.0.13 package as a private compile and copy-local input (the same version family as the pinned `System.Windows.Extensions` 10.0.13 that the package depends on), so the owned `System.Windows.Extensions` closure and its ownership validator are unchanged. The package version is in `Directory.Packages.props`.
- `RPF.System.Xaml` packs `System.Security.Permissions.dll` next to `System.Windows.Extensions.dll`, so consumers of the package get the assembly the forwarders point to. Consumers do not receive a dependency on the official package.
- The forwarders add no executable code, no reflection and nothing that Native AOT or trimming has to preserve. The permission types themselves are the obsolete code-access-security types; RPF does not add behaviour to them.

## Tests

`SecurityPermissionsForwardingTests` in `tests/RPF.WindowsBase.Tests` lists the forwarded types of both assemblies and resolves each type by an assembly-qualified name that names WindowsBase or System.Xaml.

The four forwarding tests pass on Windows and Linux with .NET 11. macOS runtime verification is pending.
