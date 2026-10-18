# Enum Serializable proposal v3517

Two product copies under `proposed/src/` add only `[Serializable]` to TabletHardwareCapabilities and JournalOwnership. No literals, comments, names, or other attributes change. No managed code, builds, Git, or live writes were performed.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, pinned source root `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`; upstream URL https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d . MIT license retained verbatim in evidence/LICENSE.TXT. UPSTREAM-SHA256SUMS hashes original complete source files; RETAINED-SHA256SUMS hashes retained exact source/ref excerpts.

Retained source mapping, beneath `src/Microsoft.DotNet.Wpf/src/`:
- TabletHardwareCapabilities.source.cs: complete PresentationCore/System/Windows/Input/Stylus/Common/TabletHardwareCapabilities.cs.
- JournalOwnership.source-excerpt.cs: PresentationFramework/System/Windows/Controls/Frame.cs lines 1–3 and 26–54, concatenated without edits.
- TabletHardwareCapabilities.ref-excerpt.cs: PresentationCore/ref/PresentationCore.cs lines 1–3 and 4566–4575, concatenated without edits.
- JournalOwnership.ref-excerpt.cs: PresentationFramework/ref/PresentationFramework.cs lines 1–3 and 12117–12122, concatenated without edits.

Existing root actual audit `/tmp/enum-full-audit-results-v3514/summary.json` records exactly these two runtime discrepancies as `/contract/flags`, runtime expected `Public, Sealed, Serializable`, candidate actual `Public, Sealed`; both compare equal against reference. Adding these flags is expected to fix both runtime discrepancies while adding two explicit reference flag discrepancies. No normalization or exclusions are proposed. Source/ref excerpts independently show Serializable present in implementation source and absent in generated ref source. They do not independently prove runtime metadata or Windows behavior.

Root must apply after concurrent builds, rebuild and obtain actual PE metadata proof for both runtime matches and both explicit reference differences, including unchanged enum literals. There are no authored methods; coverage is pending root confirmation of zero executable lines and branches, then N/A. This proposal does not assert any new build/test/audit pass.
