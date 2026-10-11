# RPF.WindowsBase

Compatibility package preserving the old unsigned `RPF.WindowsBase.dll` identity, version 0.0.0.0. The implementation now lives in `RPF.WindowsBase.Canonical` (`WindowsBase.dll`); this source project is `RPF.WindowsBase.LegacyShim`.

Existing consumers may retain `<PackageReference Include="RPF.WindowsBase" Version="YOUR_ARTIFACT_VERSION" />` with the exact matching feed version. The shim depends on canonical WindowsBase and PresentationFramework. It has zero accessible implementation definitions and 90 raw exported names: 87 resolve to canonical WindowsBase and three (`CornerRadius`, `Thickness`, `PropertyPath`) to PresentationFramework. The 90 rows include 88 Forwarder-bit rows and two nested zero-flag carriers.

New headless foundation consumers should reference `RPF.WindowsBase.Canonical`; ordinary XAML applications should use `ReactiveUI.RPF.Sdk`. Remove stale private copies of the former implementation DLL and validate precompiled callers separately. Old strong WindowsBase references to the three PresentationFramework types require rebuilding; the unsigned shim routes remain supported by the bounded replay evidence.

RPF is a development preview. Keep package versions aligned. Scoped legacy caller results do not establish compatibility with every serialized assembly-qualified name, reflection dispatch pattern, WPF API or platform. See [foundation migration](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/foundation-ownership.md) for current evidence and actual main build/759-test results, completed bounded context binding and mechanical archive checks; fresh archive review V2901 and scoped managed acceptance pass.

The package includes the repository MIT LICENSE and product icon; external dependencies retain their own licenses.
