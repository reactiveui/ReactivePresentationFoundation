# System.Printing enum metadata — 2026-10-18

Status: actual reference contract PASS (14/14); actual runtime contract FAIL (14/14). This record retains root-run evidence; it does not admit or certify runtime equivalence. There are 14 public Int32 enums, 139 literal fields and 14 backing fields.

## Actual evidence

- `build/`: verbatim v3308 receipt/stdout/stderr. Exit 0, zero warnings/errors; Release net8.0, net9.0, net10.0, net11.0. Receipt elapsed 13.7406461 seconds. Metadata below is from net10.0 only.
- `metadata/<full-type-name>/`: all 14 v3314 directories, each preserving candidate/reference/runtime extracts, both comparison JSON results, and stderr files. All 14 reference comparisons have `passed=true, rawEqual=true`; all 14 runtime comparisons retain `passed=false, rawEqual=false`.
- Candidate SHA-256: `187a08835d779cfdb732d0d62272f4a860359738f3ea501c8c72b74890d1de7f`; input path `/tmp/four-enum-owner-build-v3301/bin/RPF.System.Printing/release_net10.0/System.Printing.dll`. Genuine REF/runtime paths and hashes are recorded independently in every raw extract.
- `gate/`: complete source of enum-metadata-gate-v3147, project and README. Gate source SHA-256 appears in `SHA256SUMS.txt`. This record retains gate source, not a newly executed gate or a new acceptance seal.

Every runtime comparison's sole symbolic contract difference is type flags: candidate/reference `Public, Sealed` (0x101), runtime `Public, Sealed, BeforeFieldInit` (0x100101). The delta 0x100000 is a TypeDef bit, distinct from `System.FlagsAttribute`. Five types have matching `[Flags]` custom attributes and nine have none. The failing comparisons remain unchanged; no flag normalization or waiver was applied.

The gate resolves field signatures against pinned owner and Core.Ref 10.0.13 bytes and includes type/field custom attributes, raw attribute blobs, constants and modifiers. Fields are sorted ordinally by name; attributes and interfaces also have deterministic ordering. `rawEqual` is the gate's name for equality of its complete serialized symbolic contract object; it does not assert PE bytes, metadata tokens, raw field signature bytes or field declaration order are equal. Retained `review/older-inventory-review-v3279.md` describes the earlier inventory's field-order and raw-token differences and missing checks. v3314 resolves the earlier inventory's symbolic field signature, field attribute and method-proof gaps, while field-order/PE-byte equality remain outside this gate's representation.

Every candidate extract proves `enumOnlyAssembly=true`, `checkedAssemblyEnumTypes=14`, `assemblyPeTypes=15`, `assemblyPeMethodDefinitions=0`, and `assemblyPeExecutableBodies=0`; each selected enum has zero declared methods. Thus the whole candidate is enum-only with no executable code. Executable line/branch denominators are zero and coverage is N/A, never 100%.

## Retained authority and source

`authority/` preserves the full original System.Printing reference source, complete upstream MIT license, provenance, reference inventory and original hash manifests from v3256. `authority/original-two-enum-packet/` preserves the earlier v3195 authority packet. Both pin dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, file `src/Microsoft.DotNet.Wpf/src/System.Printing/ref/System.Printing.cs`, SHA-256 `d405e0edf31fec9871d9e3d390c9dd9847df67e543c75d6029655dffa91889dc`. Upstream: https://github.com/dotnet/wpf .

`product-source/` is a byte-preserved snapshot of the current live `src/RPF.System.Printing` at documentation preparation: 14 enum sources, owner project, README, NOTICE and complete MIT license. Historical source proposals are provenance, not the current measured candidate. `System.Windows.Xps.XpsDocumentNotificationLevel` uses namespace `System.Windows.Xps` but belongs physically to `System.Printing.dll`.

`SHA256SUMS.txt` identifies retained bytes, not a behavioral or acceptance seal. `.gitattributes` disables text conversion for this evidence directory so logs, sources and JSON can be admitted byte-for-byte.

## Unresolved boundary

Runtime TypeDef parity remains blocked. The v3318 metadata emitter design is source-only and unaccepted; it supplies no passing runtime artifact. Any future source/build fix needs fresh root build and complete raw comparisons, followed by fresh documentation. The common record below supplies later SDK and caller evidence. No printing backend, spooler, native driver, access enforcement or Windows execution claim follows from these declarations or metadata checks.

## Later SDK integration

The [common SDK/package admission record](../enum-sdk-admission-2026-10-18/README.md) tracks later 27-package source registration, actual SDK selection tests and actual 18-case package/admission results and actual 46 typed bindings and passing changed-scope coverage. Earlier pending statements describe this metadata packet's boundary. This cross-link adds no passing metadata result or runtime behavior claim; original raw comparison failures remain unchanged.
