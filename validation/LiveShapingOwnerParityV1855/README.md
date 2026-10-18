Single-interface validation fixture. The root verifier has executed the frozen-candidate checks summarized below. Reproduction remains the verifier’s responsibility. All builds/runs must use isolated output and intermediate directories, with actual products copied into a separate eight-assembly closure. Preserve and hash genuine typed caller DLL/PDB before candidate tests. Hash all source, metadata, runtime and caller inputs before and after execution.

1. Capture and independently seal the actual authoritative original eight-assembly cohort before building the candidate. Apply the proposal to an isolated source copy, including deleting the old Base file. Build Base, PresentationCore, PresentationFramework and Facade coherently. Reuse unchanged Core/System.Xaml/third-party assemblies only when their input hashes agree. Retain actual complete closure of PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. Seal those eight candidate DLLs separately in CANDIDATE-SHA256SUMS using each actual file's SHA256. Keep matched production PDBs. Build the dedicated C# SourceGuard project in isolated output/intermediate directories, then run its DLL with the isolated migrated repository root as its only argument; inspect actual evaluated Compile/ProjectReference lists too, using RPFTestProbeSource unset. The public harness contains only C# and project/configuration files; exclude the private packet preparation scripts from published source archives.

2. Build Metadata with the pinned SDK. OFFICIAL_DESKTOP_REF must point to the genuine WindowsDesktop 10.0.13 ref/net10.0; OFFICIAL_CORE_REF points to the matching available genuine core reference directory (the retained prior inspection used core 10.0.12, whose assembly identities are 10.0.0.0). The metadata helper accepts:

   extract <WindowsBase.dll> System.ComponentModel.ICollectionViewLiveShaping
   compare <official.json> <candidate.json>
   control <official.json> <mutant.json> <kind>
   pe <candidate/WindowsBase.dll> <candidate/RPF.WindowsBase.dll>
   closure <candidate-directory>
   baseline <authoritative-original-directory> <independently-sealed-original-manifest>

The complete contract comparison retains exact defining assembly simple and full identity, layouts, type/member/parameter flags, generic constraints, constructor-aware attributes including constructor owners and argument types, custom modifiers, recursive nullability, defaults, accessors, inherited interfaces and nested public/protected rows. It uses raw JsonNode.DeepEquals without owner/attribute/nullability filters. Every metadata leaf and every array cardinality is independently mutated and must be rejected. Additionally generate named controls: owner, protected, nullable, flags, parameter, return, inheritance, abstract, missing-method, extra-method, missing-property, accessor and attribute. Each comparison must fail; whitespace-only control must pass. PE verification independently requires canonical direct TypeDef, exact 9-property/12-accessor count, no fields/events/constructor/inheritance/generic/method implementations/annotations, all abstract RVA0 methods, no exported forwarder, no Base duplicate or invented forwarder, and no Base assembly reference to WindowsBase. Matched PDBs additionally prove zero sequence points.

3. Build GenuineCaller once with -p:OfficialDesktopRef=<genuine-ref-directory>, and inspect resolved-references.txt to prove that its WindowsBase reference is the actual 10.0.13 official pack (not the core empty facade or candidate). PublicCalls.cs contains only this interface and consumer-owned implementations; no IItemProperties or neighboring API is exercised. Seal and reuse the exact GenuineCaller DLL/PDB.

4. Build OfficialHost; run on the genuine managed WindowsDesktop runtime directory (runtime, never a reference DLL). Arguments: <official-runtime-directory> <sealed-genuine-caller.dll>. Its stdout is the official oracle JSON; stderr binds runtime/caller path, identity, MVID and SHA256. Record true runtime version and provenance. A reference assembly cannot execute this caller.

5. Build CallerHost. Run with <physical-eight-assembly-dir> <sealed-genuine-caller.dll> <official-oracle.json>. The host verifies all eight sealed inputs before and after, loads the exact physical closure with no official fallback, asserts the interface physically belongs to canonical WindowsBase, and invokes the unchanged typed genuine caller. Stdout is the public JSON. Calls inside that genuine caller use compiled interface dispatch for all nine properties/twelve accessors, nullable null/false/true transitions, an independently implemented derived interface, public and explicit implementations, null property collections and ObservableCollection mutations/notifications. This demonstrates only consumer dispatch, not an RPF live-view engine.

6. Build SourceSdk with -p:RpfRepoRoot=<isolated-migrated-repository> -p:CandidateDir=<sealed-closure> and a suitable -p:RPFCompilerPath. It imports the actual repository SDK props and targets; only package references are replaced by frozen physical candidate references. Inspect resolved-references.txt and SDK evaluation (portable net10.0, UseWPF false, actual WindowsBase path). Run its DLL through CallerHost with the same oracle to prove both unchanged binary and SDK source consumer results. Retain original GenuineCaller bytes and the separate SourceSdk DLL.

7. Guard controls: missing manifest, missing closure member, modified closure byte, wrong closure hash, wrong loaded path and wrong canonical owner must fail; restore each input exactly. Preserve failure transcripts and hashes. Freeze helper sources too; repeat hash verification after every run. Never reclassify abstract interfaces as 100% coverage. Coverage is N/A, supported by zero production IL and optional matched-PDB zero-sequence-point proof.

Legacy CollectionViewInterfacesParity frozen records remain historical. Their combined extractor assumes both interfaces physically reside in Base and normalizes owner identity; those assumptions are unsuitable for this migration. The one-line proposed Preflight link relocation keeps that project source-loadable without altering historical records.

The baseline command checks the actual eight hashes from the verifier's independently sealed authoritative original cohort manifest. Capture that manifest before building this migration candidate and retain its provenance and SHA256. The old v1833 capture in the private packet is historical evidence and supplies no current expectation: the original cohort for the eventual owner migration may be a later verified cohort. Candidate hashes are sealed separately and must never replace original expectations. Record any original cohort mismatch and investigate instead of resealing expectations to make a mismatch pass. The root verifier executed the baseline and control checks described in the verified snapshot below; the documentation preparer performed no builds or runs.

## Verified frozen-candidate snapshot — 2026-10-18

The strict v1880 build and frozen v1881 closure are the candidate for these
results. The v1907 raw full-owner metadata comparison passes with 581 rejected
leaf mutations and 290 rejected cardinality mutations, and SourceGuard passes.
PE/PDB inspection confirms nine properties, twelve abstract RVA-zero accessors,
zero executable production methods and zero sequence points: coverage N/A.
The thirteen named semantic controls reject their mutants; whitespace passes
(v1940). Actual original-cohort verification uses the v1833 manifest recovered
from the immutable old-helper baseline ledger and passes (v1934). The
candidate-as-original negative fails (v1940). Candidate sealing remains separate.

The genuine-reference caller and actual-RPF-SDK source caller pass bounded
runs through the repaired isolated-ALC host (v1914/v1939), which allows these
two explicit caller identities. Both receipts verify eight candidate assemblies
plus two dependencies before and after dispatch. The source SDK build reports
zero warnings and errors (v1934); v1946 resolved evaluation reports `net10.0`,
`UseWPF=false` and WindowsBase at `/tmp/recovery-v1881-actor/WindowsBase.dll`. These results describe the producer SDK used, not latest main.
Fifteen standard closure negatives plus missing-manifest, wrong-owner and
wrong-loaded-path controls fail as expected (v1943); positive checks pass,
and original DLL/PDB hashes are unchanged.

The executed bounded runs use `-` for the oracle argument. That explicitly
skips genuine WindowsDesktop runtime oracle comparison. The procedure above
for obtaining and comparing a genuine runtime oracle remains unfulfilled;
these results establish consumer dispatch only, not WPF execution, oracle
equality or an RPF live-view engine. The original missing-runtime v1909 and
default-ALC v1910 terminal diagnostics were not retained; the wrong-CompilerPath
v1932 log is retained. These were setup failures, not product failures.
The final v1958 replay seals both callers' DLL/PDB inputs before execution and
verifies them afterward. Refreshed C# metadata verification and these receipts
are retained beside the source archive in the
[evidence record](../../docs/validation/live-shaping-owner-2026-10-18/README.md).

Other owner debt and historical combined results remain unchanged. Old
`RPF.WindowsBase`-qualified live-shaping binaries must be rebuilt; no Base-to-
Facade reference cycle or invented compatibility forwarder is introduced.
