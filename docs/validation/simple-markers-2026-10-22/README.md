# Simple marker validation — Linux, 22 October 2026

`build.txt` records the final net10.0 tests build. Dependencies were built with the same target during integration; the final tests-only build uses `BuildProjectReferences=false`. `core-tests.json` and the per-class logs record 237 passing cases without failures/skips.

The metadata audit compares the current RPF PresentationCore/WindowsBase/System.Xaml outputs with genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies and the matching net10.0 framework references. Its scope is recorded in the JSON. Build `SourceAudit.csproj` outside the repository output directories, then run the resulting tool with framework-reference directory, candidate assembly-list file, WPF assembly-list file, `types.txt`, caller DLL output path and `MarkerCaller.cs.txt`. The caller DLL is emitted against WPF, not RPF. `NullableAudit.cs` is the separate top-level reference-annotation auditor using the first four arguments.

`BinaryCallerHost.csproj` loads that unchanged caller into an isolated AssemblyLoadContext preferring RPF assemblies. Run it with the RPF PresentationCore output directory and the caller DLL. Its output records matching PresentationCore identity and successful marker checks. It does not test Windows runtime behavior or font rendering.

The culture fallback was verified against WPF's `Shared/System/Windows/Markup/TypeConverterHelper.cs`: the misleadingly named `InvariantEnglishUS` field is initialized to `CultureInfo.InvariantCulture`.
