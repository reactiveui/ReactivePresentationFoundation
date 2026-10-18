# RPF.UIAutomationClient

Portable definitions of three `System.Windows.Automation` enumerations: `AutomationElementMode`, `ClientSideProviderMatchIndicator`, and `PropertyConditionFlags`, owned by the canonical `UIAutomationClient` assembly. The package supplies enumeration values and their type attributes. UI Automation clients, providers, identifiers, events, COM activation, accessibility trees, and operating-system integration remain outside this package's implemented scope.

RPF is a development preview. This enum-only package is proposed; availability through a release artifact, package feed, or `RPF.Sdk` profile is not established. Package and SDK delivery require verification of the final package selection policy.

The physical assembly identity is `UIAutomationClient, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance. The enumeration contracts require no presentation project or native dependencies.

The declarations adapt .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Source attribution is in [NOTICE.txt](NOTICE.txt), and the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt). The repository MIT license is in [LICENSE](LICENSE).
