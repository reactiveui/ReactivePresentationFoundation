# XAML schema foundation cohort

This validation directory records the declaration and focused runtime evidence
for the managed XAML schema foundation: `XamlSchemaContext`, `XamlLanguage`,
`IXamlSchemaContextProvider`, `XamlType`, `XamlMember`, the XAML invocation
helpers, name/type definitions, and the reader-facing foundation. The linked
guides describe each consumer-facing contract:

- [Schema contexts and language catalog](../../docs/xaml-schema-context.md)
- [XamlType reflection and converters](../../docs/xaml-type.md)
- [XamlMember and directives](../../docs/xaml-members-directives.md)
- [XAML invocation](../../docs/xaml-invocation.md)
- [Type names and definitions](../../docs/xaml-type-names-definitions.md)
- [Reader and loader](../../docs/xaml-reader-loader.md)

## Accepted evidence

The canonical metadata gate covers **21 types and 490 reference rows**. It
compares declarations with the WindowsDesktop **10.0.13 reference assemblies**
as metadata; it does not execute those assemblies. The focused behavior oracle
is the official managed System.Xaml **10.0.12 runtime on .NET 10**. The runtime
and reference versions are distinct inputs.

The accepted composed Release actor is v66. Its `System.Xaml.dll` SHA-256 is
`197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162` and its
MVID is `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`. The strict actor build completed
with zero warnings and errors in 9.60 seconds. A full source Module rebuild in
v67 also completed with zero warnings and errors in 10.07 seconds; its actual
metadata comparison passed without a declared-owner exemption.

The v66 focused run matched all **6,296 ordered rows** across the seven frozen
caller corpora: context (157), type (1,082), member (183), invocation (101),
names/definitions (435), reader (42), and context supplement V4 (4,296). The
same unfiltered actual-run coverage report includes all 28 new executable
source files, each meeting the 98% per-file line and branch gate. Its overall
totals are 1,995/1,999 executable lines and 1,856/1,871 branches. All four
generated serializer calls also pass their coverage gate against that same
report. Method-body coverage is not applicable to the interface and three enum
files: PE/PDB inspection found no executable bodies or source points in them.
`MemberDefinition`'s executable constructor remains included in coverage.

An independent v69 root review replayed the same v66 actor and preserved v61
caller package. It exited 0 with no failed or skipped tests, verified that the
runner files and manifest were restored unchanged, and passed the per-file
coverage gate. The v69 whole-report SHA-256 is
`6DBE5F1E0E07180EA910E28862937060BA3426EABD7B34F9789CDB39CDFCE6C7`.
The v62 protected collection-lookup mismatch remains in its original failure
record; it is superseded by the accepted v66 and independent v69 runs. Earlier
source-only preflight failures also remain preserved rather than being
rewritten as passing evidence.

## Reproduction and records

For the declaration gate, use the canonical-metadata instructions in
[`Metadata/README-v49.md`](Metadata/README-v49.md). They build the metadata tool,
emit canonical or candidate metadata, compare the candidate, and run negative
fixtures. The corresponding v49 logs and source hash are retained beside the
canonical metadata record.

For a focused replay, build the `FocusedTests` and `Launcher` projects in
Release, stage the frozen actor, runner output, and caller package as separate
directories, then invoke the launcher with those four paths: actor directory,
runner directory, frozen caller directory, and a new record prefix. Append the
desired .NET test-runner options after the prefix. The launcher checks actor
and caller bytes and MVIDs before starting the test process, then checks file
restoration and manifest stability afterward. The accepted independent replay
and its checks are recorded under
[`records/root-review-v69/`](records/root-review-v69/); the accepted actual
coverage package and per-file receipts are under
[`records/actual-attempt1-v66/`](records/actual-attempt1-v66/). The composed
actor and v69 runner artifacts are retained under
[`artifacts/xaml-schema-composed-v66/`](../../artifacts/xaml-schema-composed-v66/)
and [`artifacts/xaml-schema-actual-v69/`](../../artifacts/xaml-schema-actual-v69/).

The serializer relocation audit in
[`SerializerRelocationAuditV61/README.md`](SerializerRelocationAuditV61/README.md)
records three namespace/import-only helper moves, four qualified template
calls, byte restoration of the legacy bodies, PE/PDB checks, and generated-call
coverage. This evidence does not claim a changed generator algorithm, complete
XAML parser behavior, native Windows parity, or end-to-end document loading.
