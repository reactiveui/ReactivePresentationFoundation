# Derived callers and operational gates

This evidence covers the API extensibility repair against frozen RPF products
`final-007`. It distinguishes Microsoft-reference caller compilation, execution
against RPF on Linux, and remaining unsupported behavior. It is not a native
Microsoft WPF execution or a claim of complete API parity.

## Caller evidence

`callers-provenance.txt` identifies the first compiled caller DLLs, source ledgers,
and actual compiler reference ledgers. The genuine fixtures compiled with 206
Microsoft .NET 10.0.13 reference assemblies, without RPF references. The same
caller binaries were then executed against the old and repaired RPF products.

`genuine-eight-before.json` and `genuine-eight-final.json` record eight derived
class probes. All eight final probes return marker 31 without an exception, with
the actual replacement assembly owner confirmed. The unchanged host's legacy
owner check expects PresentationFramework: its raw exit is consequently 1 for
the three PresentationCore probes. The records preserve that raw result and
separately require the correct observed owner; they do not relabel the host exit.

`genuine-dictionary-before.json` preserves the successful existing base-class
control and the derived caller's sealed-parent TypeLoadException.
`dictionary-and-known-limits-final.json` records both working plain dictionary
callers and the two actual generated dictionary/factory probes. The generated
caller uses real InitializeComponent, fields, keys and independent instances.

## Managed gates

Both test projects built with analyzers and warnings as errors, without rebuilding
their project references. The SDK build completed with zero warnings/errors in
9.91 seconds; the final Presentation build completed with zero warnings/errors
in 90.58 seconds. Both have explicit exit-code-0 receipts. The Presentation build
input runtime/reference assembly ledgers passed again after compilation.

| Frozen actor | Final result | Duration | Process exit |
| --- | --- | --- | --- |
| Original SDK003, including the formerly failing classed dictionary row | 384/384; zero skipped | 136.020 s | 0 |
| Current SDK, including restored row and six new derived dictionary cases | 390/390; zero skipped | 141.196 s | 0 |
| Current Presentation, including nine new operational/lifecycle cases | 1,439/1,439; zero skipped | 8.864 s | 0 |

The original 384-case actor is an unchanged regression replay, not 384 additional
distinct tests. Final logs, explicit process exits, complete runtime before/after
guards, actor identities and raw TRX counters are published here. All guarded
files passed after execution. `nine-operational-lifecycle-results.txt` preserves
the actual individual results for derived Trigger/DataTrigger activation and
retirement, retained DrawingVisual dispatch, FontFamily equality/base calls,
and DrawingContext cleanup, failure identity and publication idempotence.

The first original-actor run passed 378/384 and failed six cases because its copied
runtime omitted native assets. That failure is preserved. Corrected setup added
only the two Linux native libraries; all 65 existing files remained identical.
Earlier corrected runs logged 384/384 and 390/390, but their process exits were
not observed across the interruption. They remain labeled accordingly. Final
unchanged-actor replays used a 240-second process bound and explicitly returned 0.

Presentation's initial closure check also rejected three absent WindowsBase
facade files before any tests executed. Adding those three immutable final
products allowed all 18 product-file checks to pass before the final test run.
Strict Presentation analyzer failures (13 diagnostics, then two diagnostics) and
the interrupted build's partial log are retained separately from the final clean
build. The final test assertions and source identities are preserved.

## Boundaries and deliberate compatibility correction

The genuine ResourceDictionary `OnGettingValue` hook probes remain unsupported:
they now load, return marker 1 without an exception, and do not call the missing
override hook. Their original sealed-parent TypeLoadExceptions are historical
baseline evidence, not their final result.

The old RPF-only `FontFamily.Equals(FontFamily)` caller is a deliberate binary
compatibility break: its former marker 31 becomes MissingMethodException after
removing that extra typed method and IEquatable implementation. The canonical
object equality method now permits ordinary derived equality and base calls.
This legacy caller was compiled against RPF, not Microsoft references.

`controlled-before-and-limits.txt` preserves both limitations, the original
generated dictionary CS0509 failure, and the separate richer detached-resource
StaticResource compiler gap. The successful generated tests do not cover or
repair that richer compiler case.

## Identity and review

The three `final-*.sha256` ledgers identify 23 changed product sources, all 520
compiler input sources, and the 18 frozen DLL/PDB/XML products. The product patch,
strict build history and independent source review receipts preserve the actual
repair and earlier rejected analyzer/overload drafts. Published files contain no
Microsoft implementation source or product binaries.

`files.sha256` covers every other file in this directory. Paths in raw receipts
refer to the original repository and artifact workspace; those artifact binaries
are intentionally not published.
