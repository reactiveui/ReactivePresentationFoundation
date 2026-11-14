# Deferred control theme lifecycle

`DefaultControlStyle.Register` accepts an optional template. Each element defers that template until its first initialization boundary (`EndInit` or logical/visual parent attachment), or an explicit `UpdateDefaultStyle` call. Initialization activates it before `Initialized` runs. Detached `ApplyTemplate` and `Measure` do not activate it. Explicit theme refresh does not set `IsInitialized`.

The template remains a `DefaultStyle` dependency-property value and never becomes a local assignment. Local templates, explicit null templates, implicit resource styles, and explicit styles retain precedence. Existing brush and content-alignment defaults retain their existing eager behavior.

This adds infrastructure only. It does not register production Calendar or DatePicker default templates, remove their inventory entries, or establish their complete presentation parity.

The same TUnit test source runs against genuine WPF 11 and RPF. The native probe derives from Calendar and inherits its real theme; the RPF probe registers an isolated test-only template through reflection so shipping controls remain unchanged. Separate cases check the initial detached state of actual Calendar and DatePicker controls. All assertions use TUnit.

```powershell
dotnet run --project validation/DeferredControlTheme/Oracle/Oracle.csproj -- --progress off
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj
dotnet run --project validation/DeferredControlTheme/FocusedTests/FocusedTests.csproj -- --progress off --coverage --coverage-output-format cobertura
dotnet restore validation/DeferredControlTheme/FocusedTests/FocusedTests.csproj -p:TargetFramework=net11.0
dotnet run --no-restore --project validation/DeferredControlTheme/FocusedTests/FocusedTests.csproj -p:TargetFramework=net11.0 -- --progress off --coverage --coverage-output-format cobertura
```

The focused runner consumes prebuilt candidate assemblies. Set `CandidateDir` to select another product output, including a portable Linux build. Native WPF verification requires Windows; the RPF tests support Windows and Linux. These fixtures make no Native AOT or macOS verification claim.

On 2026-11-14, the genuine WPF 11 oracle passed 13 cases on Windows. The focused runner passed all 149 lifecycle, initialization, style and resource cases on Windows for both .NET 10 and .NET 11. The framework built for both targets with zero warnings and errors. Mtpunittestmcp inspection reported complete line and branch coverage for the added template-registration, collection and activation-query helpers; the full registry class retains an uncovered existing duplicate-registration exception.
