# Base URI validation

Linux, net10.0, SDK 11.0.100-rc.2.26504.105. Reference WPF 10.0.13;
source dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

`declarations.json` and `nullable.json` compare BaseUriHelper's scoped API and
reference slots. `parent-hook-declarations.json` isolates only GetUIParentCore on
UIElement, ContentElement, FrameworkElement and FrameworkContentElement; it also
records successful external subclass callers against RPF and the genuine reference.
Other members of those four types remain incomplete. These checks exclude binary
identity, complete attributes and runtime behavior.

The strict integrated build passed with zero warnings/errors. Twelve tests passed
with zero failures/skips: BaseUriHelperTests (8), UIParentCoreTests (4). Tests cover
actual pack URI resolution on Linux and custom protected parent-hook overrides.

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/BaseUriHelperTests/*' --progress off --no-ansi
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/UIParentCoreTests/*' --progress off --no-ansi
```
