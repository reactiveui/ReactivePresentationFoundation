# FixedPage NavigateUri WPF oracle

Run on Windows with the Microsoft.WindowsDesktop.App 10.0.13 runtime installed:

```powershell
dotnet run --project validation/FixedPageNavigationOracle/FixedPageNavigationOracle.csproj -c Release
```

The tests assert that PresentationFramework is loaded from the 10.0.13 Windows Desktop runtime. They cover the attached property's selected metadata and public accessor signatures, null element arguments, and cursor and value behavior for representative eligible and ineligible elements, including repeated assignments and clearing.

The oracle does not exercise navigation events, input handlers, URI coercion beyond these assignments, or other runtime versions and platforms. It does not test RPF.
