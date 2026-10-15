# Property-change event-args contract validation

The implementation section starts from a fresh detached worktree after a locked
fast-forward-only pull of main
`c9a1c9e534d5123b231901b86db1b7846309ae67`. Only
`schema/dependency-property-changed-event-args.cs.template` changes product code.
WindowsBase, its facade and PresentationFramework are freshly rebuilt from this
source. The retained Core, System.Xaml and PresentationCore products have 242
matching C#/project source guards. The candidate has a guarded 18-file six-family
closure; WindowsBase DLL SHA-256 is
`a879f313695b0afed924f9ae15724ba9d5c599a5e14ec332ecada6f4ba7dadaf`.

The selected-contract baseline is the older guarded root Dispatcher optimization
`products002` closure, WindowsBase
`9279d7fca2cb6013604deb4bfc7d3bd0d5cd76ebd9887f142c2954c613473e63`.
It predates subsequent application changes and is not described as a complete
build of the later main revision. The event-args template bytes are unchanged
across that audit, public main 849136e, and this section's c9a1c9e preimage. Fresh
fixture compilation through the c9a1c9e SDK confirms the same selected source
contract errors before editing the template.

Public Microsoft WPF 10.0.13 metadata identifies seven unique nullable differences:
the constructor's three inputs, the three property getter returns, and
`Equals(object)` input. WPF reference positions are Unknown; RPF previously exposed
NotNull or Nullable. Three property entries repeat the getter views. CLR types,
names, refness, defaults, modifiers, flags and non-nullable attributes already
matched. Afterward the entire public record, including raw compiler/noncompiler
attributes and recursive nullable positions, matches exactly with only mapped
owning assembly/snapshot labels excluded. The reused raw comparator's historical
JSON field `comparedDelegates` counts one event-args struct here.

| Gate | Result |
| --- | --- |
| Same physical caller, genuine WPF strict compile | 0 warnings/errors |
| Same caller, baseline actual RPF SDK | Two CS8605 casts and one CS8625 constructor input |
| Same caller, corrected actual RPF SDK | 0 warnings/errors |
| Same genuine binary, baseline and corrected private RPF | Marker 31 on both |
| Corrected SDK binary, corrected private RPF | Marker 31 |
| Public nullable positions/property views | 7 + 3 differences become 0 + 0 |
| Entire raw public metadata record | Exact match |
| Strict WindowsBase/facade/PresentationFramework/current WB actor | 0 warnings/errors |
| Fresh current WindowsBase actor | 203 passed, 0 failed/skipped |
| Retained source-matched presentation actor | 1,488 passed, 0 failed/skipped |
| Generated body/initializer tokens | 25 identical entries |
| Own event-args/internal-storage fields and nullable attributes | 1 + 3 identical fields |

The single physical caller SHA-256 is
`2a0c1f9e19ff13bd4606ee0592de7936b4a286fd53e16c4e8669494059e06b64`;
its genuine binary, frozen before product edits, is
`870e27c346de8a5b267b800939ce19e38e1338cf3800199f823db17e86bd7ca8`.
The earlier read-only audit used the same caller bytes but a separately named and
built genuine actor (`03f0ee8a…`); those epochs are not conflated. Constructor-null
input is compile-only. Oblivious annotations do not assert a null property is
valid at runtime, and no constructor guard or exception behavior is changed.

The template disables annotations only at selected headers and restores them
before executable bodies. The three expression properties become equivalent
explicit getters to restore body analysis. Private storage, all value-only
methods/operators and the existing equality implementation remain unchanged.
Normalized own-source body/initializer tokens match; this is not a claim of
byte-identical IL/PDBs. Field metadata includes actual attribute type names and
constructor/named arguments, rather than attribute object string placeholders.

The source/code-generation manifest explicitly pins the selected template and
other schema inputs (533 guarded C#/project/schema/generator/target entries).
Earlier general producer ledgers did not enumerate templates; they are not used
to claim a complete template-input closure. The generator and routing schema are
unchanged. The complete internal storage source hash is unchanged.

The final presentation actor is the guarded post-849 root `presentation-runtime003`
binary `4e61469541f52350c61ca039ae7a2a2e9af2c6a43ea8e3d6bc4e0759412ebeaa`.
All 206 tracked presentation test inputs, including 202 C# files, match current
source, and the 849-to-c9a test-source diff is empty. An initial replay selected
the older pre-849 `runtime002` actor and observed 11 failures from its outdated
application-activation assumptions. That rejected epoch receipt is preserved;
it is not a candidate pass or an event-args regression. The corrected actor
passes all 1,488 tests without product changes or weakened assertions.

The [audit source snapshots](audit-sources) record the small C# public metadata,
comparison and own-field helpers used by these local checks. Microsoft metadata
reads are public only; private field inspection is restricted to RPF's own types.
Microsoft bodies/reference assemblies are never executed. Strict caller commands
are in the [portable fixture](../../../validation/PropertyChangeArgsContracts/README.md).

No runtime algorithm, new state, benchmark, browser code or signing Python is
introduced. This annotation-only result retains existing execution behavior and
does not certify native Windows/macOS behavior or full WPF coverage.
