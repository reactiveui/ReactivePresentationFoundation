# XAML base directive validation

Linux, net10.0, SDK 11.0.100-rc.2.26504.105. Source baseline:
dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

Strict integrated build: zero warnings/errors. Twenty-one tests passed without
failures/skips: XamlBaseDirectiveTests (8), XamlObjectSourceInfoTests (3),
RuntimeXamlServicesTests (9), MapperParsingTests (1).

The new cohort checks late root assignment, duplicate rejection with ordinary
checks disabled, retained writer URI after Clear, relative URI constructor failure,
nested XML base rejection, URI availability before AfterBeginInit, wrapped setter
failure and propagation of the critical SecurityException category. Failed writer
scopes are cleared explicitly before disposing the writer.

Only private implementation and behavior change. This cohort is not a complete
WPF loader, resource-resolution or binary-compatibility proof.

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/XamlBaseDirectiveTests/*' --progress off --no-ansi
```
