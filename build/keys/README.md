# WPF compatibility public key

`microsoft-wpf-public.snk` contains only the public-key metadata blob extracted
with `System.Reflection.Metadata` and `PEReader` from the installed official
`Microsoft.WindowsDesktop.App.Ref/10.0.12/ref/net10.0/PresentationFramework.dll`.
Its public-key token is `31bf3856ad364e35`.

`microsoft-ecma-public.snk` contains the public-key metadata blob from the same
official reference pack's `System.Xaml.dll`. Its token is `b77a5c561934e089`;
the System.Xaml, System.Windows.Controls.Ribbon and System.Windows.Input.Manipulations compatibility assemblies retain
that distinct identity.

The portable WPF compatibility assemblies use public signing to preserve the
assembly identities referenced by existing Microsoft WPF binaries. Public signing
does not provide a Microsoft signature or Microsoft provenance. No Microsoft
private key is present or required. The repository-owned `RPF.WindowsBase` engine
keeps its independent unsigned identity; the `WindowsBase` facade forwards to it.

The assembly version is fixed at `10.0.0.0` by `WpfAssemblyIdentity.props`, while
MinVer continues to control package, file, and informational versions.
