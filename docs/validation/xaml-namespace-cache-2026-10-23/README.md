# Shared namespace cache validation

Linux, net10.0, SDK 11.0.100-rc.2.26504.105.
Source baseline: dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

`build.txt` records the strict integrated build. `tests.json` and the accompanying
logs record 27 passing tests, zero failures and zero skips. The new emitted-assembly
test checks a shared cached miss after a later load, fresh URI discovery, the
containing assembly identity and compatibility attribute discovery. Existing mapper,
ParserContext, mapper parsing and runtime XAML suites also ran against the change.
No complete WPF runtime or binary compatibility claim follows from this cohort.

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/XamlNamespaceCacheTests/*' --progress off --no-ansi
```
