# TextOptions validation — Linux, 22 October 2026

`before-nullable.json` records nine top-level reference annotation mismatches; `nullable.json` records their removal. `declarations.json` compares accessible declarations against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies and compiles `NullableCaller.cs.txt` against both reference sets with nullable warnings as errors. Null calls are compiled but not executed. No extra/missing declarations remain within this type's recorded audit scope.

Build `SourceAudit.csproj` outside repository output directories and run its output with the net10.0 framework reference directory, candidate assembly list (PresentationCore, PresentationFramework, WindowsBase and System.Xaml), WPF reference assembly list, `types.txt`, caller DLL output path and `NullableCaller.cs.txt`. `NullableAudit.cs` is the standalone annotation auditor taking the first four arguments.

`build.txt` records the dependency/tests build; `tests-build.txt` records the final tests-only build after the new test file was added. Per-class logs and `core-tests.json` record the focused nullable/null-name tests, existing property validation/inheritance tests and XAML integration test. These do not certify rendered text pixels.
