# XAML object writer, services and XML markup validation — 2026-10-17

The final actual .NET 10 System.Xaml composition passes the strict v289 product build, all 85 selected writer/settings/factory/services metadata rows, the unchanged 200 writer and 151 services observations, and the v292 combined 359 XML writer cases. All required scoped executable-line and branch gates pass at 100%. Expected API exceptions are recorded oracle outcomes, not failing tests.

| Check | Accepted result | Retained evidence |
| --- | --- | --- |
| Strict Release System.Xaml .NET 10 build | 0 warnings, 0 errors; 14.85 seconds | `evidence/build/writer-services-v289/build.log` |
| Additional strict Release builds (build-only v295) | net8: 0 warnings/errors, 17.04 s; net9: 0 warnings/errors, 16.93 s; net11: 0 warnings/errors, 15.61 s; source guards PASS | `evidence/build/writer-services-v295/` |
| Source guards across product build | PASS, unchanged | Same directory, `sources-before.sha256` and `sources-after-check.txt` |
| Strict metadata | PASS; writer 25, settings 44, factory 2, services 14 member rows; no differences; `sourceDeclaredOwnerExempt: false` | Same directory, `metadata-actual.json.gz`, `metadata-comparison.json`; canonical/scope in `inputs/metadata/` |
| Writer frozen replay | 200 unique ordered cases: 110 successes, 90 expected API failures; exact PASS | `evidence/runtime/writer/writer-audit.json`, complete candidate JSON and unchanged frozen-verifier receipt |
| Writer coverage | 547/547 lines, 334/334 branches; all 15 whole executable new writer/settings files plus complete existing `XamlException.SetLineInfo` method | `evidence/runtime/writer/writer-coverage-gate.json.gz` |
| Declaration-only factory | Two abstract methods; RVA zero, no PDB sequence points; coverage N/A | Same gate, `declarationOnlyFactory` |
| Services frozen replay | 151 unique ordered cases: 87 successes, 64 expected failures; zero stable differences | `evidence/runtime/services/services-audit.json.gz`, complete actual and comparison JSON |
| Services coverage | Whole `XamlServices.cs`: 79/79 lines, 16/16 branches; changed existing `XamlWriter` unknown-node throw: 1/1 line, zero branches (branch percentage N/A) | `evidence/runtime/services/services-coverage-gate.json` |
| XML frozen replay | Unchanged old265 + new94 = 359; zero stable differences; new94 has 92 returns and 2 expected throws | `evidence/runtime/xml/coverage-observations.combined.json`, full independent old/new comparisons and observations |
| XML changed-scope coverage | 126/126 lines, 152/152 branches; each changed-file scope and all eleven complete new private helpers separately 100% | `evidence/runtime/xml/coverage-gate.json.gz`; pinned diff/source/helper inventory in `inputs/xml-scope/` |
| XML final Focused build | 0 warnings, 0 errors; 4.77 seconds | `evidence/build/xml-markup-v292/focused-build.log`; reused launcher/gate build logs in `xml-markup-v289/` |
| Actual collection | One unfiltered TUnit test passes in each independent writer/services/XML runner; zero failures/skips | Per-run TUnit stdout and complete JSON reports |
| Execution attribution and restoration | Actor/caller/source hashes, paired PDB/source checksums, loaded paths/MVIDs, independently parent-observed live kernel lineage, and restoration PASS | Per-run full manifests, audits, process-tree and restoration receipts |

The three writer source-guided supplement groups, five services probes and four XML public-writer probes are independent product assertions. Their passing results are retained separately or explicitly labeled in runner output; they never enlarge, replace or relearn the genuine frozen corpora. The XML probes cover schema-only/unannotated positional initialization, nested initialization commitment and a buffered attachable argument in the default namespace.

## Actor, scope and comparison policies

The additional v295 .NET 8, 9 and 11 strict builds pass with unchanged System.Xaml source guards. These are compilation results only; actual metadata, frozen runtime comparison and coverage acceptance in this record remain .NET 10 only.

All three accepted runs identify the same actual System.Xaml DLL SHA-256 `f162efcd4e6ae367a5900fa10a72a7f2f68e2f85c6215fc8d291265258e537f0`, MVID `870a7ae9-68a2-42ef-a4d1-73f783444ecf`, and paired PDB SHA-256 `d8a9987146a109273f9b145f823466339bbac844082fd2b4baa18577ddb7ca13`. Writer uses `/workspace/scratch/writer-services-v289/actor`; services and XML use the independent `/workspace/scratch/writer-services-v289/services-actor`. Complete dependency/runner inventories and before/during/after guards remain in the original receipts.

Writer comparison excludes only the canonical typed `Error.Raw` and recursive `Inner.Raw` diagnostics. Services excludes recursive raw/stack diagnostics and messages only for exactly `XamlParseException`, `XamlObjectWriterException`, `XamlXmlWriterException` and `XamlObjectReaderException` when error types agree. Messages for other exception types remain exact. XML old265 retains its original typed raw/stack diagnostic exclusions; new94 excludes only `Stack` on exact six-field typed recursive error objects. All other fields, ordered IDs, traces, graph identity/state and XML strings remain significant. Complete raw diagnostics and diagnostic differences are retained without normalization.

The 22-owner source archive contains 16 new writer/settings/factory files, existing `XamlException`, new `XamlServices`, existing `XamlWriter`, and the three changed existing XML files. Coverage covers whole executable new files, the full line-info method, the changed throw span, and the XML diff/helper union as stated above. The full XML helper scopes overlap the changed-file scopes and are not added twice to the aggregate. Whole collection/assembly totals are context only. The previous v183 XML five-file coverage figures belong to that older snapshot and are not current whole-file coverage.

## Genuine capture and implementation provenance

Declarations come from Microsoft WindowsDesktop reference 10.0.13; behavior comes from unmodified genuine 10.0.12 managed runtime PEs executed through public calls on this Linux host. References are metadata-only. Original source/caller/PDB identities, package and loaded-runtime guards, capture/replay receipts, public observation policies and documented setup limitations are retained in `provenance/` and in the unchanged canonical fixture directories. The original writer corpus independently replayed identically; services final/replay/confirmation were byte-identical. Their recorded native-blocked and executed-reference counts are zero for the sampled cases.

The original genuine setup required the full official `WindowsBase` and executable `System.Windows.Extensions`, rather than transitive reference copies, and `COMPlus_ReadyToRun=0` for genuine managed execution. The services provenance preserves its early bootstrap/JIT/reference dependency and duplicate-ID exploration failures as pre-freeze history. These conditions and the genuine guards were not bypassed. The additional XML94 capture, outer identity/loaded records and official/source pre/post guards remain in `provenance/xml94/original-capture/`; its original host and caller remain frozen. No Microsoft private runtime state or assembly method bodies were inspected to establish this evidence.

The writer's original design and implementation followed the retained public metadata and public observations. Services later also used MIT-licensed public dotnet/wpf source/resource guidance, whose exact retrieved bytes, URLs, SHA-256 and license are retained in `provenance/services/Guidance/`. That public source guidance and all source-guided assertions remain separate from genuine-runtime observations.

## Boundaries and history

Acceptance applies to this composed managed source/actor snapshot. It does not establish a clean-main artifact, all-target-framework runtime parity, complete packages, native Windows/macOS execution, full WPF object graphs or serializer behavior, performance, or whole-WPF/API completion. The SDK used for the net10 build was an installed preview SDK; the target and behavioral runtime were .NET 10. The canonical runtime was 10.0.12, not a claim of 10.0.13 runtime execution.

Writer behavior outside the frozen cases and independent supplements remains bounded, including deferred loaders, schema converter/interception attributes, qualified factory names, custom name-scope boundaries, unusual fixup lists, uncommon directive streams and completed-object ambient history. Ambient lookup currently searches active frames for both search policies. Settings metadata/storage does not certify complete access-control enforcement. Services evidence does not cover exhaustive attached/event members, custom markup grammar, XML DTD/security, reentrant/adversarial readers or concurrency. The XML case set covers the recorded markup-extension representations and namespace/argument fallbacks, not exhaustive XAML serialization.

`history/pre-final-docs/` preserves the previous READY/helper handoffs verbatim, including their original preparation-only HOLD language and dated v275 successful writer/services results with coupled XML still held. `history/rejected-xml-v282/` retains the actual earlier combined receipt with **73 new94 differences and `pass: false`**, alongside full differences, audit, process lineage, restoration and test output. That run is rejected historical evidence; the final v292 source-pinned result above is the accepted result. Earlier exploratory and original canonical fixture records remain unchanged in their existing directories.

## Retention and verification

Large JSON is losslessly compressed with deterministic gzip metadata. `provenance/retention-index.json` maps every copied file to its original absolute path, original byte count and SHA-256; `evidence/uncompressed-originals.sha256` records original bytes. `inputs/scoped-sources.tar.gz` is a deterministic archive of the 22 product owners, paired with repository-relative source hashes. No product binary/PDB, bin/obj tree or rebuilt caller is included.

The three full, original, unfiltered Cobertura reports remain external. Their exact absolute paths, byte counts and hashes are recorded in [external-coverage-reports.json](external-coverage-reports.json) and `external-coverage-reports.sha256`; the full gate and raw observation/result receipts are retained here. External report availability is required to inspect or re-run coverage parsing; this bundle does not pretend to contain those XML bytes.

From this directory, `sha256sum -c SHA256SUMS` verifies retained bytes. From the repository root, `sha256sum -c docs/validation/xaml-object-writer-services-2026-10-17/inputs/scoped-sources.sha256` compares live product owners with the snapshot. See [reproduction](REPRODUCE.md), [object writer](../../xaml-object-writer.md), [services](../../xaml-services.md) and [XML writer](../../xaml-xml-writer.md). This documentation curation ran no product build, test or validation harness and changed no product source or frozen oracle.
