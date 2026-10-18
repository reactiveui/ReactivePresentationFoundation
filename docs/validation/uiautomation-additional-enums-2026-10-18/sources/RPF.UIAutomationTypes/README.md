# RPF.UIAutomationTypes

Portable definitions of twenty-five `System.Windows.Automation`, `System.Windows.Automation.Text`, and `System.Windows.Automation.Provider` enumerations, owned by the canonical `UIAutomationTypes` assembly. The package supplies enumeration values and their type attributes. UI Automation clients, providers, identifiers, events, COM activation, accessibility trees, and operating-system integration remain outside this package's implemented scope.

RPF is a development preview. Obtain the matching package set from a verified release artifact or a local feed and keep RPF package versions aligned. The portable WPF profile of `RPF.Sdk` selects this package. For a portable-only or headless project, add `<PackageReference Include="RPF.UIAutomationTypes" Version="YOUR_ARTIFACT_VERSION" />`.

The assembly version is `10.0.0.0` with public-key token `31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance. The enumeration contracts require no presentation project or native dependencies.

Adapted .NET Foundation source is covered by the accompanying MIT license and notice. The package also includes the repository MIT LICENSE and RPF product icon.
