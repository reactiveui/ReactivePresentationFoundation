# Currency navigation scenario tests

This TUnit harness links the exact `CurrencyNavigationScenario.cs` used by the showcase. It checks temporary `CurrentChanging` cancellation, handler removal, currency before and after the item range, empty filtered currency, recovery, and repeatability.

Run the native WPF comparison on Windows:

```powershell
dotnet run --project validation/CollectionViewWorkspaceSample/CurrencyTests/CurrencyTests.csproj -c Release
```

After building the RPF framework projects in Release for net10.0, run against those existing assemblies:

```powershell
dotnet run --project validation/CollectionViewWorkspaceSample/CurrencyTests/CurrencyTests.csproj -c Release -p:CurrencyBackend=Portable
```

The portable route deliberately references existing build outputs to avoid rebuilding shared projects while other work is running. Both routes passed two tests on Windows on 2026-11-14. The portable net10.0 output also passed both tests on Fedora 45 WSL using `/opt/rpf/dotnet/dotnet` (.NET 10.0.13), with the same Windows-built portable framework assemblies. After relocation into the dashboard, both portable tests also passed on Fedora 45 on source base `209d0c12`. Windows execution was not repeated for that relocation; macOS was not verified. The deterministic receipt was identical:

```text
currency[True] first=True,cancel=True,next=True,before=True,after=True,empty=True,restore=True
```

These checks verify collection behavior. The parent showcase smoke phase also opens the actual XAML control and raises the Next, Reject next move, and Previous button actions on Windows WPF, Windows portable RPF, and Fedora 45 WSL. It does not establish physical input or complete visual parity.
