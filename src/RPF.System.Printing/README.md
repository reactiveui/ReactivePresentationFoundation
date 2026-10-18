# RPF.System.Printing

Portable definitions of fourteen enumerations with 139 Int32 literal fields, owned by the canonical `System.Printing` assembly. Thirteen enums use the `System.Printing` namespace; `XpsDocumentNotificationLevel` uses `System.Windows.Xps`. The package supplies enumeration values and their type attributes, including five flags declarations. Printing, print queues, print jobs, spooler access, XPS document notifications, and operating-system integration remain outside this package's implemented scope.

RPF is a development preview. This enum-only package is proposed; availability through a release artifact, package feed, or `RPF.Sdk` profile is not established. Package and SDK delivery require verification of the final package selection policy.

The physical assembly identity is `System.Printing, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves compatibility identity; it does not provide a Microsoft signature or Microsoft provenance. The enumeration contracts require no presentation project or native dependencies.

Pinned runtime enum metadata includes `BeforeFieldInit`, which the reference enum metadata omits; ordinary C# enum declarations cannot encode this runtime-only bit while preserving zero declared methods. Runtime and reference declaration order also differ. The declarations follow runtime type and field order, but exact reference and runtime metadata equivalence remains subject to independent validation and review of these differences. No printing or Windows behavior is established. The [System.Printing enum contract guide](../../docs/wpf-printing-enum-contracts.md) and [validation dossier](../../docs/validation/printing-enums-2026-10-18/) are proposed documentation targets; validated documentation must be published before package acceptance.

The declarations adapt .NET Foundation source from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13. Source attribution is in [NOTICE.txt](NOTICE.txt), and the complete upstream MIT license is in [DOTNET-WPF-LICENSE.txt](DOTNET-WPF-LICENSE.txt). The repository MIT license is in [LICENSE](LICENSE).
