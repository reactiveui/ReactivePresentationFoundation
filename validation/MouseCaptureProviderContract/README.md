# Provider capture contract

This TUnit fixture tests source-scoped explicit mouse capture without opening desktop windows. The provider fixture uses fresh dispatchers, fake presentation sources and real managed WindowPresentationSources over fake hosts. The Platform fixture links the dispatcher regression tests and the existing capture-cancellation/pointer-lifecycle suites.

The baseline is [WPF v11.0.0 MouseDevice.cs](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/MouseDevice.cs): acquisition resolves the new owner's source/provider (249–363); reevaluation is coalesced at input priority and checks the current owner against the current active source (600–733); capture-within flags precede captured flags and loss/gain events (943–1050); native cancellation/deactivation is source-qualified (1290–1340). The [native WPF provider](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/InterOp/HwndMouseInputProvider.cs) establishes active input when acquiring capture (131–158).

Every attached Window source keeps explicit ownership independently of an implicit press gesture. It composes the optional, documented RPF `IMouseCaptureWindowHost` capability when native capture is available. Hosts without that capability retain successful managed capture and gain the same source-scoped ownership and queued reevaluation; no native grab is claimed. Generic PresentationSources whose internal provider is null retain the preexisting portable behavior, including transition back to their recorded pointer source.

The tests cover detached-subtree capture followed by an intervening move, temporary detach/reattach, current-owner replacement, same-owner reparent/recapture, old-source loss, independent native capture/button-gesture generations, no-activation release, content/3D owners, source retirement, managed-host compatibility and reentrant callbacks. Same-owner recapture retains WPF's mode/events while refreshing the actual provider for owner-safe native release. A custom host's release failure still retires matching logical ownership and propagates its error; a replacement acquired reentrantly is preserved.

Windows supplies optional native acquisition/release and managed-only queued-event provenance. An ongoing implicit button gesture can retain its native grab after explicit logical release until button-up. Base Wayland `wl_pointer` does not provide arbitrary explicit global capture, and the macOS backend has no corresponding optional capability in this change. Their managed compatibility behavior does not establish native capture parity. This fixture does not exercise actual OS capture or establish public API parity or Native AOT support; native backend tests are separate.

The [hidden Windows bridge](WindowsNative.md) and [headless Wayland host](Wayland/README.md) fixtures exercise the platform integration within their documented limits.

Run with the .NET 11 GA runtime and collect coverage:

```powershell
dotnet run --project validation/MouseCaptureProviderContract/Rpf.csproj -- --coverage --coverage-output-format cobertura
dotnet run --project validation/MouseCaptureProviderContract/Platform/Platform.csproj -- --coverage --coverage-output-format cobertura
```

Use the Mtpunittestmcp coverage tools to inspect the resulting Cobertura report. The connected server currently offers coverage inspection but no test execution tool.
