# System.Security.Permissions type forwards

WPF's `WindowsBase` assembly forwards `System.Security.Permissions.MediaPermission`, `MediaPermissionAttribute`, `MediaPermissionAudio`, `MediaPermissionImage`, `MediaPermissionVideo`, `WebBrowserPermission`, `WebBrowserPermissionAttribute` and `WebBrowserPermissionLevel` to the `System.Security.Permissions` assembly. Its `System.Xaml` assembly forwards `System.Xaml.Permissions.XamlLoadPermission` the same way. RPF's `WindowsBase` and `System.Xaml` assemblies declare forwards for the same nine type names. An earlier net11 candidate forwarded to version 10.0.0.0 destination assemblies, while WPF 11 names version 11.0.0.0. A later uncommitted candidate names version 11.0.0.0 for these nine forwards and `XamlAccessLevel`; the complete package closure and WPF 11 binary binding behavior remain unverified.

## How it is built

- Both projects reference `System.Security.Permissions` 10.0.15 as a private compile and copy-local input. Its NuGet dependency requires `System.Windows.Extensions` 10.0.15 or later, while these projects currently pin their privately owned Extensions input to 10.0.13. The compatibility of this combination in a packed consumer has not been established; the Extensions ownership migration remains open. The permissions version is in `Directory.Packages.props`.
- `RPF.System.Xaml` packs `System.Security.Permissions.dll` next to `System.Windows.Extensions.dll`, so consumers of the package get the assembly the forwarders point to. Consumers do not receive a dependency on the official package.
- The forwarders add no executable code, no reflection and nothing that Native AOT or trimming has to preserve. The permission types themselves are the obsolete code-access-security types; RPF does not add behaviour to them.
- The `System.Xaml` pack target accepts a NuGet cache path with or without a trailing directory separator. It collects the permission assembly, XML documentation and third-party notice from that cache.

## Tests

`SecurityPermissionsForwardingTests` in `tests/RPF.WindowsBase.Tests` lists the forwarded types of both assemblies and resolves each type by an assembly-qualified name that names WindowsBase or System.Xaml.

`SecurityPermissionsPackTests` checks both cache-path forms and the requested framework destinations. `ExtensionsPackFrameworkTests` checks outer input resolution with either single framework and both framework orders. Windows and Fedora packages built with `TargetFrameworks=net10.0` or `net11.0` contain only the requested library assets, including the permission and extensions assemblies; the normal dual-target package retains both framework directories. A clean Windows pack with only `TargetFramework=net11.0` still asks for the absent .NET 10 build output; the same command fails with NU5026 for a plain multi-target .NET SDK control project. Use `TargetFrameworks` to restrict the package. These checks do not verify the complete showcase package closure.

On 6 December 2026, all four focused tests passed without skips on Windows and
Fedora 45 using fresh `net11.0` Release builds. These source-project tests do
not verify the packed-consumer dependency closure or Native AOT. macOS remains
unverified.

On 7 December, an external TUnit consumer restored fresh single-framework
System.Xaml packages and checked the XamlLoadPermission forwarder, the SHA-256
hashes of Permissions 10.0.15 and the owned Extensions 10.0.13, and the
Extensions access-level factory. It passed on Windows and Fedora 45 under
both .NET 10 and .NET 11. The packages and consumer were built on Windows;
Fedora ran the same consumer binaries. This checks one forwarder and one
Extensions behavior, not the full dependency closure or all permission APIs.
The declared Extensions minimum mismatch remains unresolved. The scratch
consumer is at `C:/Temp/rpf-permissions-consumer-proof-1207`.

For the proposed Extensions servicing update, the repository's public-member
inventory reported no differences in either direction between the Windows
runtime assets for 10.0.13 and 10.0.15. Its metadata loader can omit unresolved
forwarded types, so this is not a complete API comparison. A separate TUnit
replay recovered from the earlier servicing audit checked the seven Drawing
forwarders and a bounded set of public XamlAccessLevel factory inputs; all
three audit tests passed on Windows and Fedora 45 with .NET 10 and .NET 11.
Fedora ran the Windows-built audit binaries. The adapted audit and Windows
receipts are at `C:/Temp/rpf-extensions-servicing-replay-1207`; Fedora receipts
are under `/home/rpf/.cache/rpf-extensions-servicing-replay-net*-1207`.
These checks do not validate the candidate as RPF's package owner, its full
public behavior or deployment modes. The production owner remains 10.0.13.

## Uncommitted WPF 11 candidate

The separate validation checkout now declares `System.Security.Permissions`
11.0.0 as a public dependency instead of embedding that assembly. Its scoped
Extensions resolution passed focused real-package consumers on Windows and
Fedora for net10 and net11, including matching runtime identifiers. The
package-manifest regression test passes on both systems and verifies that the
permissions DLL is not embedded. This candidate is not committed; the full
release feed, Native AOT, broader package graphs and performance remain open.
