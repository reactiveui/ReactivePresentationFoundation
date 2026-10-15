# Property callback contract validation

This isolated worker starts at main
`3ca206619a69577161aeb9be8cda6b8fbbb486cc`, after a locked, fast-forward-only
public main pull. Its source-matched baseline is the guarded 18-file
dependency-property-identity closure: WindowsBase implementation SHA-256
`45bbddcd8deb3479d161c7de015eb6f81cd5127df9c8e93d27e38832c1ceed0b`.
The candidate WindowsBase implementation is
`1f814cd1064e18537f8d5265962cc7bdf408f93b41e9f507369fdd5621bbef9a`;
facade and PresentationFramework were rebuilt coherently. Product manifests name
every member of both six-family closures. Later Dispatcher or root integration
builds are separate evidence epochs.

Only these product declarations change:

- One `CoerceValueCallback` row leaves `schema/wpf-events.json`; the handwritten
  delegate has canonical `d`/`baseValue` names and oblivious reference positions.
- `PropertyChangedCallback` uses canonical `d`/`e` names and oblivious owner input.

Each handwritten boundary disables nullable **annotations** only for its delegate
header and restores them immediately. Application warnings and implementation
analysis stay enabled. `ValidateValueCallback`, `DependencyPropertyChangedEventHandler`,
generator logic and the dependency-property algorithms remain unchanged.

The metadata audit reads only public Microsoft WPF 10.0.13 declarations. It
compares type flags, base/interface identities, constructors,
`Invoke`/`BeginInvoke`/`EndInvoke`, runtime method flags, names, parameter flags and
defaults, recursive nullable positions, and compiler/noncompiler attributes.
Only the mapped owning assembly and snapshot labels are excluded. Before the
change, two of three callback types differ; afterward all three match exactly.
`ValidateValueCallback` is the unchanged control. Microsoft implementation bodies
were neither read nor executed. The separate private-field audit reads RPF only.

| Gate | Result |
| --- | --- |
| Same physical caller, genuine WPF strict compile | 0 warnings/errors |
| Same caller, baseline actual RPF SDK | Six callback contract errors |
| Same caller, corrected actual RPF SDK | 0 warnings/errors |
| Same genuine binary, baseline and corrected private RPF | Marker 31 on both |
| Corrected SDK binary, corrected private RPF | Marker 31 |
| Exact public delegate metadata | 3 matched, 0 differing |
| Strict WindowsBase, facade and PresentationFramework | 0 warnings/errors |
| Fresh strict WindowsBase test actor | 176 passed, 0 failed/skipped |
| Retained source-matched presentation test actor | 1,488 passed, 0 failed/skipped |
| Generated own execution bodies/initializers | 25 identical token entries |
| Own DependencyObject declared fields | 13 identical field projections |

The final caller SHA-256 is
`98c547353cd356d52c3e109f08e31fac82b832e0583f265b3d8a9893ba3d4f32`;
its genuine binary is
`32971fbfcb87e19988da422ef81c36ab2b087a5db6a55fda6b2e29dc56d5dab4`.
Both were frozen before product edits and remain unchanged. Baseline errors are
`CS1746`/`CS1739` for canonical names, `CS8622` for the coercion method group, two
`CS8605` unboxing errors and `CS8625` for the oblivious owner input. There is no
baseline execution failure: the genuine actor already returns `31`. This repairs
SDK source compatibility while retaining existing execution behavior.

Earlier fixture drafts are retained in ignored worker artifacts, not relabeled as
the final unchanged caller. The first draft additionally exposed two unrelated
nullable `DependencyPropertyChangedEventArgs` value errors. The bounded caller
uses ordinary `Equals` comparisons for those values before freezing. A subsequent
draft returned `31` but did not load PresentationFramework, so the generic host's
identity gate was false; the final draft constructs FrameworkElement and proves
the actual private closure. Neither draft is a claimed runtime feature failure.

The baseline producer manifest has 521 entries: 512 existing C# files, six source
projects, schema, generator and build target. The candidate adds one C# delegate,
giving 522 entries and 519 C#/project inputs. Of the existing entries, only the
property-callback declaration and schema change. The generated-source diff removes
one eight-line declaration/namespace block; the remaining 25 own body/initializer
token sequences match exactly. Handwritten delegates have no execution bodies.
The complete DependencyObject source hash and its 13 compiled declared fields
match; no object state is added. These are source/body-token and field checks,
not a claim of byte-identical IL or PDBs after moving a declaration.

Existing regressions cover actual coercion, property change delivery, inherited
values and failure handling. No new mirror tests or allocation benchmark were
introduced for this declaration-only change. The Linux x64 results do not certify
native Windows/macOS execution, async delegate invocation behavior, or full WPF
coverage. Browser code and signing Python are untouched.

Use the [portable C# fixture commands](../../../validation/PropertyCallbackContracts/README.md)
to reproduce source compatibility. The [user guide](../../property-callback-contracts.md)
explains migration from the earlier RPF-only `sender`/`args` named arguments.
