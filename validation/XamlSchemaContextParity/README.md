# XamlSchemaContext, XamlLanguage, and provider parity

This directory contains the managed oracle callers and reproduction projects
for `System.Xaml.XamlSchemaContext`, the `XamlLanguage` catalog, and
`IXamlSchemaContextProvider`. The caller records compare RPF behavior with the
official managed System.Xaml runtime. The canonical API target is the
WindowsDesktop **10.0.13 reference assembly**; the genuine runtime oracle is
**System.Xaml 10.0.12** on .NET 10. Those are separate inputs. No source-control
queries or Source Link data are used by the oracle callers.

## Evidence

The main context corpus contains 157 ordered cases. Supplement V4 contains
4,296 cases, including array-name parsing, lookup, caching, concurrent
publication, namespace mapping, load failures, and collectible-assembly
behavior. All cases in both the main context corpus and Supplement V4 matched
the official runtime. The original V2 supplemental probe is retained with its
failure at `parallel.namespaces.publication`; the earlier supplemental probe
also records `parallel.enumeration.publication` failing. V2's next attempt
records the duplicate `XmlnsCompatibleWithAttribute` fixture error. V3 expands
the replay and shows matching observations in all five preserved repeats,
including the lazy/cache-state and collectible-context observations. The
original output files remain unchanged, so these failures and later matching
runs stay visible together.

The current metadata gate covers **21 new types and 490 reference rows** and
passes. The composed Release actor used for actual attempt 1, version v66, has
MVID `6a7b636d-3983-4424-a2e6-6fbe5fc607b7` and SHA-256
`197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162` for
`System.Xaml.dll`. The strict actor finished in 9.60 seconds with zero warnings
and errors. A full source Module rebuild in v67 also passed with zero warnings
and errors in 10.07 seconds. Its source metadata comparison passed without a
declared-owner exemption.

Actual attempt 1, v66, passed with exit code 0. The focused context corpus (157
cases) and Supplement V4 corpus (4,296 cases) matched; the full foundation
cohort recorded **6,296 passing rows**. All 28 new executable source files met
the 98% per-file coverage gate in the same unfiltered actual-run report, with
1,995/1,999 executable lines and 1,856/1,871 branches covered. The per-file
receipts show `XamlSchemaContext.cs` at 100/100 lines and 80/80 branches and
`XamlLanguage.cs` at 344/344 lines and 242/243 branches. The interface has no
executable method body; its PE/PDB RVA and sequence-point counts are zero and
are not applicable to coverage. The same v66 report covers all four generated
serializer calls.

The independent root review, v69, replayed the same actor and v61 caller
package. It exited 0 with no failed or skipped tests, verified restoration and
an unchanged manifest, and passed the 98% per-file coverage gate. Its context
and Supplement V4 observations remain consistent with the v66 results. Cohort
acceptance is **complete**. The earlier v62
`Type:protected.runtime.DuckWrappedList` failure remains preserved in its
original records and is superseded by the passing v66 and v69 runs. The v69
whole-report SHA-256 is
`6DBE5F1E0E07180EA910E28862937060BA3426EABD7B34F9789CDB39CDFCE6C7`; its
receipt is retained at
`../XamlSchemaFoundationParity/records/root-review-v69/coverage-receipt.json`.
The v66 generated-call receipt is pinned to the same actual coverage report as
the four serializer-call checks:
`094C399B6C547AA59CB134FF33D9B96BC80AA35BB35B84F14A0558AC9DBE254C`.

## Reproduction and retained records

Build and replay the genuine oracle callers with the scripts in this
directory:

```sh
./rerun-oracle.sh
./rerun-supplement-v4-oracle.sh
```

The scripts use the installed .NET SDK and resolve the managed reference
runtime package through NuGet. They do not install or inspect native Windows
binaries. Oracle identity, caller hashes, output JSON, and the historical V2,
V3, and V4 replay records are under `records/`. The independently recorded
serializer relocation audit is in the neighboring
`../XamlSchemaFoundationParity/SerializerRelocationAuditV61/` directory; it
documents the three namespace/import-only source moves and four template
qualifiers, with PE/PDB checksum checks and generated-call coverage evidence.

The v67 serializer relocation audit records three import/namespace-only file
moves and four template qualifiers. The legacy bodies restore byte for byte,
and all four generated calls are covered by the v66 report. The evidence makes
no parser, native runtime, or end-to-end XAML claim.
