# IEditableCollectionView declaration contract v1784

Accepted declaration contract. The production delta defines the canonical public
`System.ComponentModel.IEditableCollectionView` and its required
`NewItemPlaceholderPosition` enum directly in the existing WindowsBase facade.
Their defining assembly therefore remains canonical `WindowsBase, Version=10.0.0.0,
PublicKeyToken=31bf3856ad364e35`. No forwarding, physical owner substitution or
metadata normalization is needed for these new definitions.

The interface has eight properties and seventeen abstract methods/accessors: the
frozen inventory's twenty-five member rows. It has no inherited interfaces and
does not inherit or depend on `ICollectionView`. The enum has the three canonical
Int32 literals `None=0`, `AtBeginning=1`, `AtEnd=2`, plus its `value__` field.
The retained official source includes both types. Object signatures deliberately
retain the canonical oblivious nullability, with no invented annotations or
attributes.

This declares a consumer contract. It does not create a CollectionView or provide
editing, transaction, filtering, sorting, grouping, placeholder or native backend
behavior. There are no executable production method bodies; production line and
branch coverage are **N/A**, never 100%. The explicit implementation in
`GenuineCaller/Contracts.cs` only records consumer dispatch in the fixture.

## Root execution plan

1. Build the normal product source privately with this cohort integrated. Keep
   the new interface and enum in `RPF.WindowsBase.Facade`. Seal the actual physical
   eight-assembly runtime independently as `CANDIDATE-SHA256SUMS` using basename
   entries. Keep the historical and current baseline pins distinct from that
   candidate manifest. No baseline binary is a replacement for a candidate output.
2. Build `Metadata/Metadata.csproj` with installed SDK11/runtime11 RC2. Run
   `baseline /tmp/recovery-v1790-actor` to verify the actual eight baseline hashes
   embedded in `BaselineGuard.cs`. `source/BASELINE-SHA256SUMS` is the captured
   current baseline; `source/HISTORICAL-BASELINE1767-SHA256SUMS` preserves the
   initial baseline. Neither is a candidate manifest.
3. Set `OFFICIAL_DESKTOP_REF` to the genuine WindowsDesktop10.0.13 `ref/net10.0`
   directory and `OFFICIAL_CORE_REF` to the genuine core10.0.13 `ref/net10.0`
   directory. Run `extract <actual WindowsBase.dll> <full type name>` separately
   for the canonical and candidate interface and enum. Preserve all four raw
   outputs. Run `compare <reference.json> <candidate.json>` for each pair.
   Equality must be complete, including owner, abstract/newslot/final flags,
   return and parameter metadata, effective nullability, all custom attributes,
   accessor association, enum constants, backing type and array cardinalities.
   No sourceModule/default replacement or nullable/attribute filtering is used.
4. Run `pe <official WindowsBase.dll>` and `pe <candidate WindowsBase.dll>`.
   The PE gate requires canonical assembly identity, one direct definition of
   each type, exact type/member table cardinalities and method flags, all
   interface method RVAs zero, and exactly three Int32 enum constants. The
   ordinary full metadata comparator preserves signatures and accessor detail.
5. For the interface run metadata `control <reference.json> <new-output.json>
   <kind>` followed by `compare <reference.json> <new-output.json>` for every
   negative kind: `owner`, `inheritance`, `abstract`, `missing-method`,
   `extra-method`, `missing-property`, `accessor`, `attribute`, `nullable`,
   `flags`, `parameter`, `return`, `protected`. Require a nonzero comparison exit
   for each. For the enum use `owner`, `attribute`, `enum-value`,
   `enum-underlying`, `enum-extra`, `enum-missing`. The `whitespace` positive
   control must pass. Each compare also mutates every leaf and adds/removes
   entries at every array to prove exact comparison/cardinality enforcement.
6. Build `GenuineCaller/GenuineCaller.csproj` in a private directory, passing
   `OfficialReferenceDirectory` explicitly. The project uses only the four
   SHA256-pinned real Microsoft10.0.13 reference assemblies. It verifies resolved
   references and retains `resolved-references.txt`. The complete explicit
   consumer implementation must compile against these actual SDK contracts.
   A separate negative private build with `DefineConstants=OMIT_CANCEL_EDIT`
   must fail for the omitted `IEditableCollectionView.CancelEdit` implementation.
7. Build `CallerHost/CallerHost.csproj` passing the isolated actual `CandidateDir`.
   The SDK-compiled caller DLL is reused without compilation against the
   candidate. Run the host beside the exact physical eight assemblies and the
   sealed candidate manifest. The guard verifies every disk and loaded hash,
   identity and loaded path before calling the consumer. It rejects missing,
   truncated, duplicate, changed and fallback closure entries. The host defaults
   to net10/runtime10.0.13; a root-owned runtime override may select the installed
   net11 runtime without changing the genuine caller's reference compilation.
8. Retain a guard-only run and separate negative runs after removing each physical
   assembly, duplicating a manifest entry, corrupting one manifest hash, and
   adding an unknown ninth entry. Each must fail before dispatch. Keep every
   negative mutation in a separate private copy.

Root verification passed: strict build with zero warnings/errors; complete raw metadata comparisons (570/274 interface and 36/27 enum leaf/cardinality controls); all public methods/accessors and enum constants; genuine SDK consumer dispatch; 13 interface and six enum semantic controls, two whitespace controls; missing-CancelEdit CS0535 rejection; eleven damaged-closure rejections and restored positive. The [joint evidence dossier](../../docs/validation/collection-view-contracts-2026-10-18/README.md) retains the independently verified v1817 source snapshot. These declarations contain zero executable production bodies; coverage is N/A.
