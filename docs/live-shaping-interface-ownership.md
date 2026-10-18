# Live-shaping interface ownership

The 2026-10-18 correction defines `System.ComponentModel.ICollectionViewLiveShaping`
directly in `WindowsBase, Version=10.0.0.0, Culture=neutral,
PublicKeyToken=31bf3856ad364e35`. The declaration belongs to
`src/RPF.WindowsBase.Facade/ComponentModel/ICollectionViewLiveShaping.cs`.
The project name contains “Facade”; its output owns this TypeDef directly.
The old declaration in `RPF.WindowsBase` and the WindowsBase forwarder are
removed. `IItemProperties` remains defined in `RPF.WindowsBase` and forwarded
through WindowsBase. Other ownership debt is unchanged.

## Consumer compatibility

This is a breaking development-preview ABI correction. Binaries compiled
against the old, incorrect `RPF.WindowsBase` live-shaping identity must be
rebuilt against the canonical WindowsBase contract. Consumers compiled against
the canonical WPF WindowsBase identity retain that defining owner.

No compatibility forwarder from Base to Facade is invented. WindowsBase already
depends on `RPF.WindowsBase` and PresentationCore; adding the reverse reference
would create a cycle. The correction adds no project references. Production
builds leave `RPFTestProbeSource` unset.

## Verified bounded contract

The strict v1880 build and frozen v1881 candidate support direct canonical
ownership. The v1907 full metadata comparison is raw equality without owner,
attribute or nullability normalization: all 581 leaf mutations and 290 array
cardinality mutations are rejected. All thirteen named semantic controls fail
as expected, while the whitespace-only control passes (v1940). SourceGuard
passes. PE/PDB inspection proves nine properties, twelve abstract RVA-zero
accessors, zero executable production methods and zero sequence points.
Coverage is **N/A**, because this interface has no production IL.

The three read-only `bool` capabilities, three nullable `bool` states with
getters/setters, and three read-only `ObservableCollection<string>` properties
retain the canonical contract. `null`, `false` and `true` remain distinct.
Collection references remain nullable-oblivious under `#nullable disable`.

The unchanged genuine-reference caller and the source consumer built through
the actual RPF SDK both pass guarded, bounded dispatch runs (v1939). Each host
receipt verifies all eight candidate assemblies and two dependencies before
and after invocation. The SDK consumer build reports zero warnings/errors
(v1934); resolved evaluation confirms portable `net10.0`, `UseWPF=false`, and WindowsBase at `/tmp/recovery-v1881-actor/WindowsBase.dll` (v1946).
That producer SDK is the verified producer, not a claim about latest main.
The isolated AssemblyLoadContext host repair (v1914/v1939) permits the two
explicit caller identities.

The original eight-assembly cohort passes verification against the actual
v1833 manifest recovered from the immutable old-helper baseline ledger
(v1934). Substituting the candidate as original fails (v1940); original
expectations were not replaced with candidate hashes. Fifteen standard
closure controls and three additional controls for a missing manifest, wrong
canonical owner and wrong loaded path fail as expected; positive checks pass
and original DLL/PDB hashes remain unchanged (v1943).

These runs establish consumer-owned interface dispatch, including nullable
states, explicit and public implementations and collection notifications.
They do not implement an RPF live-view engine. No genuine WindowsDesktop
runtime oracle comparison was performed: the host's `-` oracle argument
explicitly skips that comparison. Do not describe these results as WPF
execution or equality to a genuine runtime oracle.

The default-ALC failure (v1910), missing-runtime attempt (v1909) and
wrong-CompilerPath attempt (v1932) were harness/environment setup failures.
The original terminal diagnostics for the first two were not retained; the
wrong-CompilerPath log is retained. No missing diagnostic was reconstructed.

## Evidence boundaries

The source-bound v1881 snapshot maps 1,134 product source documents across six modules. Its shared receive archive has SHA256 `0758dafb3e789a8286e9553b8051c877cc85a24125fa0a0aa38bd5d9d5d15d89` and verified source closure. Keep exact archive
identity and receipt details in the verifier's packet; do not infer newer
source acceptance from these frozen results. The
[retained evidence](validation/live-shaping-owner-2026-10-18/README.md) includes
a final replay with both callers' DLL/PDB hashes sealed before execution and
verified afterward, plus refreshed C# metadata verification. The
[single-interface fixture](../validation/LiveShapingOwnerParityV1855/README.md)
describes the checks and their limits.

The [historical combined parity record](../validation/CollectionViewInterfacesParity/README.md)
and frozen `records/root-v34` packet retain their original identities, MVIDs,
hashes and results. Their prelaunch manifest is dated **2026-10-16 UTC**.
They normalized canonical WindowsBase ownership to physical `RPF.WindowsBase`
for both interfaces and do not validate this ownership correction. A relocated
historical Preflight source link does not rerun or rewrite those results.
