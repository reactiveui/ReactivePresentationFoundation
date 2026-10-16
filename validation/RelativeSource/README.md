# RelativeSource validation fixtures

The same physical `Shared/Caller.cs` compiles against genuine WPF reference assemblies and the actual RPF SDK with nullable analysis and warnings treated as errors. `Shared/Matrix.cs` additionally covers all modes, initialization, enum values and the canonical `ConstructorArgument("mode")` attribute. Its constructor-edge expectations are explicit RPF portable policies pending a Windows oracle.

From the repository root, with the pinned .NET/WPF reference packs installed:

```sh
dotnet build validation/RelativeSource/Genuine/Genuine.csproj -c Release
dotnet build validation/RelativeSource/SourceSdk/SourceSdk.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/path/to/rpf-products
dotnet build validation/RelativeSource/MatrixGenuine/MatrixGenuine.csproj -c Release
dotnet build validation/RelativeSource/MatrixSdk/MatrixSdk.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/path/to/rpf-products
dotnet run --project validation/RelativeSource/RuntimeHost -- /absolute/path/to/rpf-runtime /absolute/path/to/fixture.dll
```

`RuntimeHost` executes only RPF in a private load context. It checks the actual presentation owner, fixture hashes, a separate healthy-constructor control and marker 31. Genuine WPF assemblies are compilation references; the host does not execute Microsoft implementations. The runtime directory must include the normal RPF managed dependency closure. Explicit fixture references have `Private=false` to avoid redundant deployment copies; this does not change compiler reference selection.

`DashboardSdk` compiles the actual sample window and the local-CLR-type ancestor page through the RPF SDK. `DashboardNavigationSdk` also compiles the enclosing App/MainWindow/DesktopControlLab using already-built dashboard libraries; it is a compile integration gate, not a native application launch. `VisualProbe` executes generated click handlers, lays out the actual dashboard and renders through Skia. It accepts the dashboard fixture DLL, an output directory and a normal Skia runtime directory; the platform native library search path must point to that runtime's native assets.

`Costs` accepts `CandidateRuntimeDirectory` at build time and runs beside the normal managed closure. It includes a 24-byte positive control, first private-registration and helper costs, warm delivery, and positive/negative GC ownership controls. The original allocation actors and failed 21/38-case receipts are retained by hash in the validation evidence; full suite reports stay ignored.

`Metadata` is a specialized public/protected metadata audit with pinned 10.0.13 reference-pack locations under `/workspace/toolchains/nuget`. Its C# source is retained unchanged from the executed audit. It requires the .NET 10.0.401 SDK's `System.Reflection.MetadataLoadContext.dll` (the project records that exact hint path). It never reads Microsoft method bodies. This audit environment is intentionally specified; it is not a prerequisite for an RPF end-user application.

See [the feature guide](../../docs/relative-source.md) and [the compact validation receipt](../../docs/validation/relative-source/README.md). Linux managed and raster checks do not certify native Windows/macOS behavior.
