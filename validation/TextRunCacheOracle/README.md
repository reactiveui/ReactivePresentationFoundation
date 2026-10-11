# TextRunCache WPF oracle

Runs genuine WPF 10.0.13 with TUnit on Windows. Local Directory.Build files isolate this project from RPF generators, analyzers, and build ownership tasks. No RPF project is built or referenced. Package versions come from the repository central package file.

```powershell
dotnet run --project validation/TextRunCacheOracle/TextRunCacheOracle.csproj -c Release
```

The runtime configuration pins both Microsoft.NETCore.App and Microsoft.WindowsDesktop.App to 10.0.13 with roll-forward disabled. WpfRuntimeTests verifies the loaded PresentationCore path.

TextRunCacheContractTests.cs can be linked unchanged into an RPF TUnit project. It exercises the public sealed type shape, independent construction, all 125 combinations of five extreme integer values for Change on both fresh and invalidated caches, and repeated invalidation interleaved with extreme edits.

These operations need no TextFormatter, Dispatcher, STA executor, fonts, display, or native text services. Populated-cache behavior cannot be observed through TextRunCache's public members alone; formatter integration is outside this oracle's scope. The native WPF assembly has no instrumented source coverage, so coverage tools report no product coverage.
