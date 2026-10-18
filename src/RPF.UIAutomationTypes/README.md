# RPF.UIAutomationTypes

Portable definitions of twenty-five `System.Windows.Automation`, `System.Windows.Automation.Text`, and `System.Windows.Automation.Provider` enumerations and two `System.Windows.Automation.Provider` interfaces, owned by the canonical `UIAutomationTypes` assembly. The interfaces are `IRawElementProviderSimple` and `ITextRangeProvider`; their Provider namespace does not change their defining assembly. Applications supply implementations of their abstract members. UI Automation clients, provider implementations, identifiers, event delivery, COM activation, accessibility trees, and operating-system integration remain outside this package's implemented scope.

RPF is a development preview. Obtain the matching package set from a verified release artifact or a local feed and keep RPF package versions aligned. The portable WPF profile of `RPF.Sdk` selects this package. For a portable-only or headless project, add `<PackageReference Include="RPF.UIAutomationTypes" Version="YOUR_ARTIFACT_VERSION" />`.

The assembly version is `10.0.0.0` with public-key token `31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance. These contracts require no added project references or native dependencies. `ITextRangeProvider.GetBoundingRectangles` returns `double[]`; it introduces no `WindowsBase` geometry dependency. Retained COM and marshaling attributes describe contracts and do not establish native COM activation.

Adapted .NET Foundation source is covered by the accompanying MIT license and notice. The package also includes the repository MIT LICENSE and RPF product icon.
