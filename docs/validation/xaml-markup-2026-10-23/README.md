# Markup foundation validation

Machine: Linux; target: net10.0; SDK: 11.0.100-rc.2.26504.105.
Reference contract: Microsoft.WindowsDesktop.App.Ref 10.0.13.
Source baseline: dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

`declarations.json` compares declared accessible symbols and compiles nullable
callers with warnings as errors. `nullable.json` compares the selected reference
annotation slots. Each file records its comparison scope. Neither is a whole-WPF
parity report. In particular, assembly identity, complete custom attributes,
recursive nullability and runtime compatibility are outside those checks.

The build log records the strict Presentation test-project build. Test logs and
`tests.json` record focused execution, including pre-existing runtime XAML tests.
Re-run with:

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/XamlTypeMapperTests/*' --progress off --no-ansi
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/ParserContextTests/*' --progress off --no-ansi
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/MapperParsingTests/*' --progress off --no-ansi
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/RuntimeXamlServicesTests/*' --progress off --no-ansi
```

`product-build.txt` preserves the integrated build attempt: product compilation
completed, followed by a test-only formatting diagnostic. `tests-build.txt` is the
subsequent successful test-project build after that diagnostic and the reserved
namespace expectation were corrected; project references were already built.
