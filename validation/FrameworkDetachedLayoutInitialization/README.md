# Detached framework layout initialization

The oracle links the same TUnit tests as the candidate runner and uses native Windows WPF 11. The cases cover empty FrameworkElement, Control, Button, StackPanel, Border, ContentControl, Calendar and DatePicker instances. Measure, Arrange and UpdateLayout leave detached instances uninitialized, including collapsed elements. EndInit or logical attachment subsequently raises Initialized exactly once. Raw visual attachment initializes its child without initializing the detached visual owner.

Run the native baseline on Windows:

```powershell
dotnet run --project validation/FrameworkDetachedLayoutInitialization/Oracle/Oracle.csproj -- --progress off
```

Build the candidate framework, then run the same tests plus the existing framework initialization regression tests:

```powershell
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj
dotnet run --project validation/FrameworkDetachedLayoutInitialization/FocusedTests/FocusedTests.csproj -- --progress off --coverage --coverage-output-format cobertura
```

The focused runner references prebuilt candidate assemblies. Set `CandidateDir` and `TargetFramework` to select other product outputs. The runner can also execute on Linux using the portable candidate binaries. No Native AOT or macOS verification is implied by these tests.
