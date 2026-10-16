# Reference extension public API validation

`Probe.csproj` compiles one unchanged C# probe against genuine Microsoft
WindowsDesktop 10.0.12 `System.Xaml` references. The same compiled probe executes
against the official managed runtime and RPF. It calls only public constructors, getters, setters and
`ProvideValue`, with an application-owned `IXamlNameResolver`. Reflection reads
only public API shape and custom attributes; no implementation bodies, private
members or native APIs are inspected or invoked.

The official managed asset came from:

- URL: `https://api.nuget.org/v3-flatcontainer/microsoft.windowsdesktop.app.runtime.win-x64/10.0.12/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg`
- Package SHA256: `68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a`
- Entry: `runtimes/win-x64/lib/net10.0/System.Xaml.dll`
- Assembly SHA256: `dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48`

The package and extracted binary are local ignored artifacts under
`artifacts/reference-extension-oracle`. They are not repository source. Linux
.NET 10 executes the portable managed path with ReadyToRun disabled; this is not
a native Windows runtime claim.

Build with an absolute path to the genuine reference assembly. Stage the
official runtime beside the compiled probe, then capture its clean output:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/ReferenceExtension/Probe.csproj \
  -c Release -m:1 -p:SystemXamlPath=/absolute/path/to/reference/System.Xaml.dll
cp /absolute/path/to/official/runtime/System.Xaml.dll \
  validation/ReferenceExtension/bin/Release/net10.0/System.Xaml.dll
COMPlus_ReadyToRun=0 dotnet validation/ReferenceExtension/bin/Release/net10.0/Probe.dll \
  > artifacts/reference-extension-oracle/official-observations.json
```

Replace the staged `System.Xaml.dll` with the RPF product from
`src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll` and execute the unchanged
probe again, capturing `rpf-observations.json`. The two JSON files compare constructor and
evaluation outcomes, exception types/parameter names, public callback traces,
current names and public class metadata. English diagnostic messages are outside
the comparison.

The retained [official observations](records/official-observations.json) and
[RPF observations](records/rpf-observations.json) are byte-identical: all 21
behavioral scenarios and the selected public class shape match. The probe source
SHA256 is `7253b3c30f2ceaa67be71b9191687a1a70f5d2390de6e6196f998f745dd95bef`;
the candidate assembly SHA256 for that run is
`8e8d2e54ab269b0c46f6d3e69b338f34095d82c889361a4557319ac183d59f73`.
The Microsoft reference assembly SHA256 is
`e016865f0c142bb0e15f7fd5c4954ff181ca3721f154120ebb3e001276d9d213`;
the unchanged genuine-reference compiled probe SHA256 is
`d0304658e453fa9ac707f4ed08e12cd93cf8b1ef7138a78528c3b6c4021e24ee`.

The isolated focused module links the same seven source tests used by the
WindowsBase suite, references only the current System.Xaml product, and imports
the repository's full analyzer policy. Its Release net10 build passes with zero
warnings or errors; all seven tests pass with zero skipped. Build System.Xaml
first, then run without rebuilding WindowsBase or geometry prerequisites:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/ReferenceExtension/FocusedTests/FocusedTests.csproj \
  -c Release -p:TargetFramework=net10.0 -m:1 -p:UseSharedCompilation=false
dotnet validation/ReferenceExtension/FocusedTests/bin/Release/net10.0/FocusedTests.dll \
  --treenode-filter '/*/*/ReferenceTests/*'
```

Resolver dictionary/token policies belong to these fixtures. No automatic loader
service or deferred-assignment engine is implemented by the probe.
