# IKeyFrameAnimation declaration contract

`System.Windows.Media.Animation.IKeyFrameAnimation` is declared directly by canonical `PresentationCore`. It declares one read/write `System.Collections.IList KeyFrames` property with two abstract accessors. Nullable-oblivious signatures specify no null policy. Consumers own storage, reference handling and list validation.

The [consumer guide](../../docs/key-frame-animation-contract.md) demonstrates reference storage that permits null. No collection engine, interpolation, animation scheduling or key-frame pipeline integration is supplied.

## Retained verification

The [dated dossier](../../docs/validation/key-frame-animation-2026-10-18/README.md) records the v1973 strict product build and v1977 SDK builds with zero warnings/errors, retaining the preceding v1969 strict failure. The required collection setter has a scoped Design/SST2305 suppression; SuppressMessage is not emitted.

Raw metadata equality rejected 102 leaf and 56 cardinality mutations, sixteen named negatives and accepted a whitespace positive. Both PE checks confirm canonical ownership, one read/write property, two abstract RVA-zero accessors, exact IList System.Runtime 10.0.0.0/b03f5f7f11d50a3a identity and zero executable production bodies. Production line/branch coverage is N/A.

The v1980 genuine SDK generic caller passed null/list reference storage and accessor dispatch without enumeration. The v1981 physical closure run passed one positive and rejected fifteen isolated negatives with original inputs unchanged. OMIT_GETTER and READONLY_CONTRACT each failed with CS0535 for the missing KeyFrames getter or setter respectively. These bounded consumer checks supply no animation engine and do not establish actual Windows WPF execution.

Six matched module pairs bind all 1,137 PDB source documents to the retained v1976 source closure; the executed harness is v1977. This is source-bound evidence, not an exact-current-main provenance claim. Before/after caller pins and full source/tool manifests are retained in the source-only archive.

## Retained inputs and checks

`source/` retains the complete upstream declaration, MIT license, provenance, SHA256SUMS, archived declaration and frozen worklist. Preserve these files in full.

`Metadata` extracts and compares complete raw official/candidate metadata, including assembly identities, attributes, nullability and accessor signatures. Its PE check requires direct canonical ownership, one read/write property, two abstract RVA-zero accessors and exact BCL `IList` identity. `run-metadata-controls.sh` exercises named negatives, a whitespace positive and raw metadata mutations.

`GenuineCaller` is designed to compile RIDless against four pinned official 10.0.13 references. Its generic interface caller uses consumer storage for null, ArrayList, List<object> and a list whose enumerator throws. It checks reference identity and accessor counts without enumeration; these are bounded consumer behavior checks, not interface guarantees or animation behavior. `run-compiler-controls.sh` requires a positive compile and CS0535 for each missing-accessor control.

`CallerHost` guards all eight physical candidate files, identities, locations and hashes before replaying the unchanged caller. `run-closure-controls.sh` exercises isolated closure negatives and a positive. These tools do not establish execution of genuine Windows WPF.

## Reproduction

Build the actual product projects and seal their eight candidate assemblies in `CANDIDATE-SHA256SUMS`. Build Metadata, extract complete official and candidate metadata, compare it, and run PE inspection against both assemblies. Retain the full raw results and mutation/control logs.

Compile GenuineCaller RIDless with `OfficialReferenceDirectory` set to the genuine 10.0.13 desktop reference directory and an empty `RuntimeIdentifier`. Preserve its DLL unchanged. Build CallerHost separately with `CandidateDir` and its linux-x64 RID; run `--guard-only`, normal replay and the closure controls. Run compiler controls separately and inspect the required missing-member diagnostics.

SourceFixture is supplemental and cannot replace actual product closure validation. Record dated results only after independent verification; fixture preparation instructions are not verification receipts.
