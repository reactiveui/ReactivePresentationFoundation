# Markup primitive contracts v1859

This unit supplies only the canonical `WindowsBase` abstract definitions
`System.Windows.Markup.Primitives.MarkupObject` and `MarkupProperty`. The
Microsoft SDK exposes no accessible constructor for either type. External C#
subclassing must remain rejected. No `MarkupWriter` or serialization pipeline
is supplied or claimed by this unit.

The production owner is `src/RPF.WindowsBase.Facade`, with its existing project
references. Both internal constructors, the internal abstract
`GetProperties(bool mapToConstructorArgs)`, the internal collection-property
getter, and the internal verification virtual are retained from the official
WPF v10.0.0 source. `#nullable disable annotations` preserves the SDK's oblivious
contract. No attributes are suppressed during comparison.

## Fixtures

- `GenuineCaller` compiles typed calls against four byte-pinned official
  Microsoft.WindowsDesktop.App.Ref 10.0.13 reference assemblies. The build
  verifies both resolved paths and SHA-256 values.
- `CallerHost` loads an actual sealed eight-assembly candidate closure. Each
  assembly is checked for file presence, disk identity, SHA-256, loaded path,
  loaded identity, loaded hash and the default AssemblyLoadContext. The four
  WPF identities have their canonical version and public key token checked.
- The host emits test-only subclasses of the **real** production types, using
  a test-only `IgnoresAccessChecksToAttribute` on each dynamic test assembly.
  Each emitted constructor calls the real internal base constructor. Abstract
  slots supply sentinel data; concrete default getters/methods are inherited
  and executed, not copied. A second subclass verifies virtual override
  dispatch. The SDK consumer accepts these host-created instances and invokes
  the public API through its genuine Microsoft-compiled MemberRefs.
- `NegativeDerivation` and `NegativeCandidate` compile identical external C#
  abstract subclasses against official and candidate references respectively;
  both are expected to fail because the internal constructors are inaccessible.
- `Metadata extract` retains every public/protected/private-protected raw
  contract component, including attributes, nullability, names, parameter
  flags, virtual slots and owner. `compare` performs exact JSON contract
  equality and mutation checks without normalization. `extract-all` additionally
  inventories internal/private members for inspection; reference assemblies
  may strip nonpublic implementation-only members, so that mode is not an
  excuse to normalize the public contract.
- `Metadata pe` is a candidate-only audit of all 25 method rows and all 20
  property rows, with raw signature, parameter, flags, RVA and IL reporting.
  The 12 abstract slots must have RVA zero. The 13 concrete bodies require
  measured coverage; they cannot be labelled declaration-only.

## Replay prerequisites

Supply `OfficialReferenceDirectory` to genuine projects and `CandidateDir` to
candidate projects. No official desktop implementation fallback is allowed.
The host targets core 10.0.13 with roll-forward disabled.

The fixtures check enumerable identity without eager enumeration, null results,
true/false internal arguments, original exception identity, context identity,
property/attribute identity and public/internal virtual overrides. `ArrayOnlyType`
is a test-only TypeDelegator exercising the final array predicate independently
of IList/IDictionary; null PropertyType verifies NullReferenceException.

The planned unit removes 39 frozen1711 missing declaration rows when accepted.
Fresh inventory publication, packages and any external consumer pipelines are
outside this proposal and must not be claimed based on these fixtures alone.

## Recorded verification

The strict v1880 production facade and framework builds completed with zero
warnings and zero errors. Fresh v1884 exact raw public/protected metadata
comparison passed without attribute or nullability normalization: MarkupObject
rejected 209 leaf mutations and 113 cardinality mutations; MarkupProperty
rejected 652 leaf mutations and 338 cardinality mutations.

The byte-pinned genuine-SDK caller ran successfully in the v1886 candidate
host with its sealed eight-assembly closure. The primitive host was rebuilt
successfully in v1887. The v1890 plain focused run passed both tests (2/2);
the v1895 covered run selected the Contracts test and passed (1/1).
The v1895 whole-file gate selected both production files with no line ranges:
18/18 executable source lines and 4/4 branches, both 100%, passing the 98%
minimum. These counts describe the selected complete files, not assembly-wide
or repository-wide coverage.

The v1899 metadata verifier build succeeded with zero warnings and zero errors.
Its candidate PE audit is retained in
`/tmp/markup-contracts-v1899-primitives-pe.json`, for WindowsBase SHA-256
`2e4a70be07742a665952d424ea873087e495b39a379b1ebc31c376cc8918e346`.
It reports 25 method rows: MarkupObject has 5 abstract slots and 2 concrete
bodies; MarkupProperty has 7 abstract slots and 11 concrete bodies.
Only the 12 abstract RVA-zero slots receive individual coverage N/A.
The 13 concrete bodies, including both constructors, remain covered production
code. The audit also checks the complete 20-property table.

The verifier's exact expected method-flag sets now include
`MethodAttributes.CheckAccessOnOverride` for internal abstract
`MarkupObject.GetProperties(bool)` and internal virtual
`MarkupProperty.VerifyOnlySerializableTypes()`. This is an exact verifier
expectation correction to match the emitted candidate PE; it does not change
production accessibility. The internal constructors, internal abstract
enumeration boundary, internal collection getter and internal verification
virtual remain internal. Test-only emitted subclasses do not establish an
external C# construction or derivation API.

Both external negative compilations rejected construction of MarkupObject and
MarkupProperty with CS1729 (`v1915`). Thirteen named MarkupObject and twelve
MarkupProperty metadata mutations were rejected; whitespace controls passed
(`v1908`). Fifteen damaged-closure cases were rejected, the pristine guard passed,
and original DLL/PDB hashes remained unchanged (`v1906`). The
[retained evidence](../../docs/validation/markup-primitives-2026-10-18/README.md)
binds these results to the frozen source closure. These receipts establish this bounded contract fixture;
they do not establish a public factory, MarkupWriter, end-to-end XAML
serialization, package publication, or a broad consumer pipeline.
