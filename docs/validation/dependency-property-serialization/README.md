# Serialization-hook validation

This isolated feature starts at `b4a7c07` with the root's frozen
`name-scopes-dependency-root/products` closure and its actual managed dependencies,
including AngleSharp 1.8.5. Microsoft WindowsBase 10.0.13 public reference metadata
and XML documentation supply the clean-room contract. Microsoft implementation
bodies and native WPF execution were not used.

The genuine caller is frozen before product edits as
`2a17e2f57b3f5df57f53daca03069982c2b5d4dac9946bf3398b3a5003717a74`.
The baseline passes `ExistingLocalSnapshot` with marker 31 and reports actual
`MissingMethodException` for all four serialization-hook entries. The identical
shared SDK source fails CS0115 because no suitable virtual hook exists. After
the addition, that unchanged genuine binary and the same source compiled through
the actual portable SDK pass all five entries with marker 31 and exit 0.
Strict source admission includes nullable forwarding and the `dp` named argument;
there are no fixture diagnostic suppressions.

The measured products are WindowsBase
`859730fc5b4d3ec3cc578af8f45f201de09e0ef8b7e5ac7165f655235942f5b2`
and PresentationFramework
`5448993f50e0f5223b9259020ffc5965aa3cac7366ce517c319b03018bfd43db`.
All 18 DLL/PDB/XML products are guarded. The metadata-only C# check confirms the
exact `FamORAssem, Virtual, HideBySig, VtableLayoutMask` hook, Boolean return,
`DependencyProperty dp` input and both nullable states against Microsoft metadata.
The new base implementation inspects existing local state; an internal framework
hook recognizes current local binding/resource origins without adding fields.

Strict product builds pass with zero warnings/errors, as do the strict source-SDK,
full WindowsBase test and focused Presentation test builds. Observed managed
tests are **156/156 WindowsBase**, **1,484/1,484 retained Presentation regression**
and **4/4 focused Presentation**, all zero failures/skips and process exit 0.
The eight new tests cover explicit null/default values, lower-layer exclusion,
read-only key assignments, no effective-value/coercion callbacks, null validation,
owner-thread checks, unresolved local bindings, binding replacement/clearing,
template binding/resource exclusion and missing local dynamic resource origins.
Full reports stay in guarded workspace artifacts; their SHA-256 identities,
actual run logs and runtime/source guards are published without duplicating large
TRX reports.

The unchanged C# allocation actor observes 120 B ordinary object construction,
0 B warm `GetValue` and 40 B one-entry local enumeration both before and after.
The new query costs 0 B; the 4,120 B positive control remains active. Elapsed
times are shared-host diagnostics, not native WPF performance claims.

Failed strict test-authoring builds remain alongside successful builds. No
production diagnostics were suppressed. Historical and current root stages are
separate; orchestration integration needs its own guards and replay. Existing
local-entry/binding-expression projection differences and other state APIs are
explicitly deferred in the [user guide](../../dependency-property-serialization.md).
Validation ran on Linux x64; Windows and macOS are unverified.

Evidence ledgers retain the original artifact paths. `files.sha256` uses paths
relative to this directory. No Microsoft reference binary is redistributed.

## Current composed root gate

The [root integration](root/README.md) preserves main parent `fe63318e72c59567834f63af573b08ed98bb6785`, builds the affected products and both edited test projects strictly, and passes 1,809 Linux tests. The [independent review](root-independent/README.md) records current canonical metadata/semantic attributes, unchanged genuine and actual SDK callers, private implementation ownership and allocation observations. Historical worker counts and products above are not relabeled as current execution.
