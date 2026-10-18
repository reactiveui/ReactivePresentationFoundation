# IKeyFrame declaration contract v1944

`System.Windows.Media.Animation.IKeyFrame` is declared directly by canonical
PresentationCore. It has two read/write properties (`KeyTime KeyTime`, `object
Value`) and four abstract RVA-zero accessors. Value's nullable-oblivious Unknown
metadata supplies no null policy. Existing KeyTime belongs to that same assembly.
The declaration has no executable bodies; production line/branch coverage is N/A.

The [consumer guide](../../docs/key-frame-contract.md) demonstrates consumer-owned
storage. No interpolation, animation scheduling or pipeline integration is supplied.

## Retained verification

The [evidence dossier](../../docs/validation/key-frame-2026-10-18/README.md) binds the
strict zero-warning/zero-error v1952 product build to the frozen v1957 candidate,
six matched DLL/PDB pairs and all 1,136 PDB source documents in its full source
closure. It makes a scoped source-bound claim, not an exact-current-main claim.

Exact raw official/candidate metadata equality passed with 200 leaf and 101
array-cardinality mutations rejected, sixteen named negatives rejected and a
whitespace positive accepted. No assembly identity, attribute or nullability
normalization is performed. Both PE checks confirm the direct owner, two
properties, four abstract RVA-zero accessors and no executable production bodies.

The genuine SDK caller was built RIDless against four hash-pinned official 10.0.13
references. A separate linux-x64 host replayed that unchanged caller against the
eight pinned candidate files. The bounded v1962 run passed 35 value/time
combinations and all four accessor counts using consumer storage: null, object
and boxed values, and Uniform, Paced, percent and time-span key times. Caller
DLL/PDB pins before and after are retained. This is declaration/dispatch evidence;
no genuine Windows WPF execution or animation-engine behavior is claimed.

The v1963 physical closure controls passed one positive and rejected fifteen
isolated negatives with original inputs unchanged. Separate OMIT_GETTER and
READONLY_CONTRACT compiler controls each failed with CS0535 for the missing
KeyTime getter or setter, respectively.

## Reproduction

Use Metadata extract/compare/pe against the genuine official reference and actual
candidate owner. `run-metadata-controls.sh` preserves each changed JSON and result.
Compile GenuineCaller RIDless with OfficialReferenceDirectory pointing to genuine
10.0.13 desktop references; CandidateReferences.props expects RIDless output.
Build CallerHost separately with explicit CandidateDir and linux-x64 RID as needed.
Run `--guard-only`, then normal dispatch, followed by `run-closure-controls.sh`.
`run-compiler-controls.sh` retains isolated compiler-positive and negative outputs;
accept negatives only for their missing-interface-member diagnostic.

SourceFixture is supplemental and cannot replace actual product validation.
Historical fixture preparation language does not override the dated receipts.
Root independently reviews and seals the source-only evidence packet; no binaries
or Microsoft implementation bodies are distributed in it.
