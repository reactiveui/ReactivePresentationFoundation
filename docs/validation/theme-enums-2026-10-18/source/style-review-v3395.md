# Independent theme source review v3395

Private source review of v3274 and v3386 against v3268 metadata/source and v3379 selection evidence. No live edits, managed execution, builds, tests, authored-script execution, or Git operations were performed.

## Corrections

`correction.patch` applies after v3386's admission patch. It contains only seven enum-source edits and six new package README files. Equivalent replacement files are in `proposal/`; separate `style-correction.patch` and `package-readmes.patch` are also available.

1. Raw upstream source conflicts with enabled build diagnostics: SST2237 (block namespaces), SST1633 (repository header), SST1653 (short multiline summaries), SST1629 (missing terminal periods), SST1028 (trailing spaces), Classic SST1005/SST1505 (comment spacing/blank opening), and ThemeColor CS1591/SST1602/SST1516 (undocumented adjacent members). The correction retains the upstream license lines, adds repository headers, uses file-scoped namespaces and one-line punctuated summaries, cleans whitespace, and documents ThemeColor members. This addresses source-visible diagnostic risks; root must obtain actual analyzer results. No suppressions are needed for these presentation changes.
2. Every new project lacks README.md, but current `Directory.Build.targets:63` requires it for packing. `PackageReadmeInspector.Validate` also requires the package README to match its checked-in project source. Six concise package-specific READMEs satisfy that source prerequisite without publication or runtime claims. Inherited targets already pack them; no project edit is necessary.

The correction preserves all seven public enum names, five distinct ScrollGlyph owners, 51 literal names/order/implicit values, Int32 backing types, and absence of declaration attributes. No public API stubs or rendering code are introduced. All original full upstream files and hashes remain untouched in v3268. Normalized product files must no longer be described as byte-for-byte upstream copies; their differences are presentation, licensing headers and added member documentation only.

## Admission conclusions

- All six exact physical assembly/project/package identities are correct. AeroLite remains the three-member 0/1/2 shape; the other four ScrollGlyph owners remain seven-member 0–6 shapes. Repeated FQNames are genuine; baseline SDK references should keep their natural ambiguity. No implicit aliases should be introduced.
- v3386 SDK.targets is byte-identical to the v3379 SDK proposal. Both CPM/version branches add all six for portable WPF Library and Exe. Each source replacement has its own exact Exists guard and RPF_SOURCE_VERSION condition. Pinned FrameworkList evidence supports all-six compile selection.
- Source counting confirms exactly 33 IDs in PackageProjectMap, inspector catalog, release catalog and release-test catalog. Physical owner mappings use the existing default mapping correctly; solution registration has all six projects.
- Focused fixture source has four sets of ten Arguments plus two plain Test cases: expected discovery is 42. Eight archive mutations and eight strict identity/path mutations per owner yield expected 80+80 probes, plus ten wrong-owner probes. These are expectations, not observed results. SDK fixture still has 8 selection + 3 exclusion cases.
- Original four enum-owner dispatches are retained; new dispatches enumerate all six exact package IDs. Existing archive-policy bodies and canonical identity bodies are unchanged, including four exact DLL paths, v10.0.0.0, neutral culture, pinned full public key, exactly PublicKey flags and physical-owner/path checks. UIAutomationTypes and unrelated fallback policies are untouched. No broad theme-prefix admission is added.
- Release payload names use exact ordinal comparisons; loader owner selection uses six explicit OrdinalIgnoreCase comparisons and retains existing fail-closed behavior.

Root still owns application against the accepted 27-package commit, analyzer/build results, all-four-TFM API and runtime-attribute comparison, real package validation, expected 42 focused tests, SDK execution, full 33-package feed acceptance, missing-source scenarios, actual compile-reference/ambiguity evidence, >=98% changed executable line/branch coverage, signing and publication. Enum-only zero executable denominators are N/A. No Windows rendering or behavior result follows from this source review.
