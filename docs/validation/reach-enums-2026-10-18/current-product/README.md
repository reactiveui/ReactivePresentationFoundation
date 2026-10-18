# RPF.ReachFramework

Portable definitions of 28 printing and XPS enumerations with 323 Int32 literal fields, owned by the canonical `ReachFramework` assembly. The contracts comprise eighteen `System.Printing` enums, `System.Printing.Interop.BaseDevModeType`, five `System.Windows.Xps.Packaging` enums, and four `System.Windows.Xps.Serialization` enums. The package supplies enumeration values and their type attributes. Printing, print ticket processing, DEVMODE conversion, XPS packaging, serialization, signatures, and font processing remain outside this package's implemented scope.

RPF is a development preview. This enum-only package is proposed; availability through a release artifact, package feed, or `RPF.Sdk` profile is not established. Package and SDK delivery require verification of the final package selection policy.

The physical assembly identity is `ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance. The enumeration contracts require no presentation project or native dependencies.

The declarations preserve the pinned implementation source's `ComVisible(false)` attributes on `ConflictStatus`, `BaseDevModeType`, and `PrintTicketScope`; the reference declarations omit these attributes. Source comparison does not establish compiled metadata parity or Windows behavior. Independent reference and runtime metadata validation is required to resolve this scope difference. The [ReachFramework enum contract guide](../../docs/wpf-reach-enum-contracts.md) and [validation dossier](../../docs/validation/reach-enums-2026-10-18/) are proposed documentation targets; validated documentation must be published before package acceptance.

The declarations adapt .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Source attribution is in [NOTICE.txt](NOTICE.txt), and the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt). The repository MIT license is in [LICENSE](LICENSE).
