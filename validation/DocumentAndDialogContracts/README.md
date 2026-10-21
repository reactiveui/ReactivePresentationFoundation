# Document and dialog compatibility fixtures

These C# fixtures accompany [document and dialog contracts](../../docs/document-and-dialog-contracts.md). Use the repository-pinned .NET SDK and the Fedora prerequisites in the getting-started documentation.

## Source and binary callers

```sh
for framework in net8.0 net9.0 net10.0 net11.0; do
  dotnet build validation/DocumentAndDialogContracts/FocusedTests/FocusedTests.csproj -c Release -f "$framework"
  dotnet "validation/DocumentAndDialogContracts/FocusedTests/bin/Release/$framework/FocusedTests.dll"
done
```

The .NET 10 host additionally executes `GenuineCaller`, which references only the official WPF 10.0.13 reference assemblies. Its unchanged DLL runs on RPF Linux. Supply `OfficialReferenceRoot` if those assemblies are not in `artifacts/verification-packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0`. The resolved reference paths are recorded in `GenuineCaller/obj/Release/net10.0/resolved-references.txt`. A reference compile and Linux execution are not a genuine Windows-runtime oracle.

## Independent packaged SDK consumer

Create an isolated feed at `artifacts/document-dialog-validation/feed` containing the freshly built first-party package set. The checked-in `NuGet.Config` uses this feed and a separate cache. Build packages with the repository's documented `dotnet run tools/Build.cs -- pack --allow-partial-native` workflow, then copy the resulting `.nupkg` files from `artifacts/packages` into the isolated feed. Copy the generated `samples/global.json` to `validation/DocumentAndDialogContracts/global.json` so that the SDK version matches the packages; this local file is ignored.

```sh
dotnet build validation/DocumentAndDialogContracts/PackageTests/PackageTests.csproj -c Release

dotnet validation/DocumentAndDialogContracts/PackageTests/bin/Release/net10.0/PackageTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-settings "$(pwd)/validation/DocumentAndDialogContracts/production-coverage.runsettings" \
  --results-directory "$(pwd)/artifacts/document-dialog-validation/package-coverage"
```

The nine package tests comprise seven public behavior tests, the unchanged reference-compiled caller and the packaged SDK view. No RPF source project supplies the SDK view's framework types. Include auto-properties in coverage and require all four complete new production files, `GenuineCaller/Caller.cs` and `SdkSwitch/View.xaml.cs` to be present with at least 98% line and branch coverage. Zero raw branch points are N/A; a missing class or empty report is a failure.

`SdkSwitch.csproj.before` is the original WPF project declaration. The portable project changes only `Sdk` and adds `RPFBackend=Portable`; its C# and XAML files are shared. The retained 21 October 2026 local comparison reused the existing SDK/dependency version `0.1.0-preview.0.914`, repacked only the changed owner into the isolated feed, and kept the original package set and its cache separate. All four owner DLLs byte-matched the strict solution build. The normal full-package workflow above produces a fresh package set for subsequent development.

For before/after verification, build the same `SdkSwitch.csproj`, `View.xaml` and `View.xaml.cs` against an isolated pre-fix package feed and cache. It must fail because the four new types are absent, while identical view source builds and executes against the current owner package. Keep caches distinct when comparing rebuilt development packages with the same version.

This fixture verifies managed descriptors, collection behavior and package/API binding. It does not display a native file dialog or render a fixed document.
