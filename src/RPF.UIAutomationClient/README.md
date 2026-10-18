# RPF.UIAutomationClient

Portable `System.Windows.Automation` contracts owned by the canonical `UIAutomationClient` assembly: the `AutomationElementMode`, `ClientSideProviderMatchIndicator`, and `PropertyConditionFlags` enumerations, plus `ClientSideProviderDescription` and its typed `ClientSideProviderFactoryCallback` delegate. The description implements invariant lowercase normalization and stores matching data and the callback; constructing or reading it does not invoke the callback. See the [description guide](../../docs/client-side-provider-description.md) for behavior and validation status.

The callback returns the real `IRawElementProviderSimple` interface in `UIAutomationTypes`, supplied through a direct project reference. Provider registration, discovery, COM activation, accessibility trees, and operating-system integration remain outside this package's implemented scope.

RPF is a development preview. The description and callback pass four-target builds, exact public REF/runtime metadata comparisons, 22 focused tests, 100% measured executable line and branch coverage, and 22-case genuine-reference caller checks against both RPF and official runtime assemblies. SDK selection and historical package checks do not establish release availability for this new payload.

The physical assembly identity is `UIAutomationClient, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance.

The contracts adapt .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Source attribution is in [NOTICE.txt](NOTICE.txt), and the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt). The repository MIT license is in [LICENSE](LICENSE).
