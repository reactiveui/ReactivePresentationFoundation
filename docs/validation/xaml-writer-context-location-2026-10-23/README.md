# Writer context source location validation

Linux, net10.0, SDK 11.0.100-rc.2.26504.105. Source baseline:
dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

Strict integrated build: zero warnings/errors. Fifteen tests passed with no
failures/skips: XamlWriterContextLocationTests (2), XamlObjectSourceInfoTests (3),
RuntimeXamlServicesTests (9), MapperParsingTests (1).

The nested constructor test verifies both child and delayed parent callbacks
report the latest child's StartObject coordinates. The external derived writer
test supplies a different callback value, advances live line info without a new
StartObject, and calls the hook after Clear; all retain the saved context location.
No public declarations change and this cohort does not establish whole-WPF parity.

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/XamlWriterContextLocationTests/*' --progress off --no-ansi
```
