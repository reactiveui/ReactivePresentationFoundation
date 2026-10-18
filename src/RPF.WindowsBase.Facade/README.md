# RPF.WindowsBase.Facade

Dependency-only compatibility entry point. This package contains no DLL: it carries exactly `lib/net8.0/_._`, `lib/net9.0/_._`, `lib/net10.0/_._` and `lib/net11.0/_._` plus package metadata and licensing assets.

Existing package references can retain `RPF.WindowsBase.Facade` at the exact matching artifact version. It depends on the unsigned `RPF.WindowsBase` shim, which reaches canonical WindowsBase and PresentationFramework and their complete transitive graph. The former Facade's 12 accessible definitions now live in `RPF.WindowsBase.Canonical` (`WindowsBase.dll`). There is no separate Facade assembly to deploy.

Ordinary XAML applications should resolve the graph through `RPF.Sdk`. For headless foundation-only use select `RPF.WindowsBase.Canonical`; for direct PresentationCore APIs select `RPF.PresentationCore`. The historical facade-only missing-PresentationCore result belongs to the earlier graph and does not describe this dependency graph.

RPF is a development preview. Keep all first-party versions aligned and validate each application's supported APIs and deployment. Matching assembly identities do not supply Windows interop or complete WPF behavior. See [foundation migration](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/foundation-ownership.md) for actual graph/runtime evidence and actual main build/759-test results, completed bounded context binding and mechanical archive checks; fresh archive review V2901 and scoped managed acceptance pass.

The package includes the repository MIT LICENSE and product icon; external dependencies retain their own licenses.
