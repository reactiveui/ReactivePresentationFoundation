# InkCanvas event oracle

This Windows-only TUnit oracle characterizes genuine WPF 10.0.13. It has no RPF runtime references. `UseWPF` supplies the Microsoft Windows Desktop framework, and `RuntimeFrameworkVersion=10.0.13` with `RollForward=Disable` pins the Microsoft.NETCore.App and Microsoft.WindowsDesktop.App runtimes. The tests also check the loaded WPF assembly product version.

`RPFEnableRuntimeRegistrationGenerator=false` prevents the repository's automatic RPF generator project reference from entering this independent WPF oracle. Repository analyzers remain enabled without suppressions.

From the repository root, with the .NET 10.0.13 core and Windows Desktop runtimes installed:

```powershell
dotnet run --project validation\InkCanvasEventOracle\InkCanvasEventOracle.csproj --artifacts-path validation\InkCanvasEventOracle\artifacts -- --report-trx --results-directory validation\InkCanvasEventOracle\TestResults
```

The three tests verify:

- Both event argument classes are public and nonsealed, with internal constructors and no public constructors.
- `InkCanvasStrokesReplacedEventArgs : EventArgs` has internal constructor `(StrokeCollection newStrokes, StrokeCollection previousStrokes)`. Null validation checks `newStrokes` before `previousStrokes`, using those parameter names. Its getter-only collection properties preserve reference identity.
- `InkCanvasStrokeErasingEventArgs : CancelEventArgs` has internal constructor `(Stroke stroke)`, rejecting null with parameter name `stroke`. Its getter-only `Stroke` preserves reference identity. `Cancel` starts false and can be changed in either direction.
- Both public delegates return `void` and accept `(object sender, corresponding event arguments e)`.
- `NullabilityInfoContext` reports `Unknown` for read and write states of reference-type event properties, internal constructor parameters, and delegate `Invoke`, `BeginInvoke`, and `EndInvoke` reference parameters.
- Declared public property types, accessors, and the absence of extra public methods, fields, and events match these contracts.

Verified on Windows x64 against genuine WPF 10.0.13: 3 passed, 0 failed, 0 skipped. The build passed repository analyzers without suppressions. Linux and macOS cannot execute genuine WPF. An additional coverage run passed; Mtpunittestmcp inspection found no project entry in its N/A coverage report, so no coverage percentage is claimed.
