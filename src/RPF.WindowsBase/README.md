# RPF.WindowsBase.Canonical

Real portable foundation definitions in `WindowsBase.dll`, version 10.0.0.0, public-key token `31bf3856ad364e35`. The source project remains `RPF.WindowsBase.csproj`; its package ID is `RPF.WindowsBase.Canonical`, the new 22nd package in the planned release set.

Reference `RPF.WindowsBase.Canonical` at the exact matching artifact version for headless dependency properties, Freezable, dispatcher and foundational geometry. Ordinary XAML applications should use `ReactiveUI.RPF.Sdk` to select the backend and complete graph. Keep all first-party package versions aligned.

Canonical WindowsBase has 106 public top-level type definitions, including the 12 former Facade definitions. It depends on Core/System.Xaml, with no PresentationCore, PresentationFramework or legacy-shim AssemblyRef. `CornerRadius`, `Thickness` and `PropertyPath` are real PresentationFramework definitions. The three old noncanonical strong WindowsBase routes for those types are removed; affected precompiled callers require rebuilding against PresentationFramework. Their unsigned legacy routes remain available through `RPF.WindowsBase`.

Public signing uses publicly available identity metadata; it supplies neither a Microsoft private signature nor Microsoft provenance. This defined subset does not establish complete WPF parity, Windows runtime behavior or release readiness. Packages remain development previews; use the matching local feed or verified release artifact.

See [foundation ownership and migration](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/foundation-ownership.md) and its dated validation dossier for actual main build/759-test evidence, completed bounded context binding and mechanical archive checks; fresh archive review V2901 and scoped managed acceptance pass. The package includes the repository MIT LICENSE and product icon; external dependencies retain their own licenses.

[Thread-message callbacks](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/ready-delegate-contracts.md) provide `System.Windows.Interop.ThreadMessageEventHandler` for direct managed invocation with the existing `MSG` value. The linked evidence covers ref mutation, callback order and exception propagation; it does not establish ComponentDispatcher or a Windows message pump.

[Attribute-gated attached-property browsing](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/attached-property-browsable-when-attribute-present.md) provides `System.Windows.AttachedPropertyBrowsableWhenAttributePresentAttribute`, including retained type identity, equality/hash behavior, and its direct `TypeDescriptor` predicate. The linked dossier covers exact WPF 10.0.13 authority, four-target callers and package assets, focused behavior, and complete new-file coverage. Production descriptor/property-grid integration and Windows designer execution remain outside that scope.

[Runtime type registration](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/native-aot-type-registration.md)
adds generated lazy dependency-owner initialization and registered TypeDescriptor conversion for Native AOT applications.
For types unavailable to the generator, use `RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(MyOwner))` and
`RPF.RuntimeTypeRegistration<MyValue>.RegisterConverter()`. Ordinary untrimmed builds retain reflection discovery.
