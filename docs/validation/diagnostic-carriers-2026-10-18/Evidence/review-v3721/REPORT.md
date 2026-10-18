# Diagnostic carrier cohort review v3721

## Decision

**REJECT the current live cohort for admission.** The executable source shape is acceptable, the focused project reaches the intended tests, and the test design can reach every constructor/getter/private-setter body. The live evidence bundle is incomplete: `validation/DiagnosticCarriersParityV3640` contains only the focused `.csproj`, while both product headers cite nonexistent `validation/DiagnosticCarriersParityV3607/Guidance/...` directories. No retained upstream source/reference/license manifest, raw metadata result, focused test result, genuine-reference caller result, or coverage receipt exists in the live cohort.

The `proposed/` overlay repairs the source-only provenance defect. It changes only the two provenance comment paths in product source and adds a v3640 Guidance packet. It does not change executable C# or the tests. Admission still requires root-owned execution and result retention.

## Contract review

The live implementation matches the retained WPF 10.0.13 implementation source and the public reference metadata in all source-verifiable respects:

| Type | Owner and type shape | Constructor | Properties |
| --- | --- | --- | --- |
| `System.Windows.Diagnostics.VisualTreeChangeEventArgs` | `PresentationCore`; public, unsealed, nonabstract `EventArgs` | public `(DependencyObject parent, DependencyObject child, int childIndex, VisualTreeChangeType changeType)` | public get/private set `Parent`, `Child`, `ChildIndex`, `ChangeType` |
| `System.Windows.Diagnostics.StaticResourceResolvedEventArgs` | `PresentationFramework`; public, unsealed, nonabstract `EventArgs` | internal `(object targetObject, object targetProperty, ResourceDictionary rd, object key)` | public get/private set `TargetObject`, `TargetProperty`, `ResourceDictionary`, `ResourceKey` |

The parameter names, types, order and accessibility are exact. The parameterless internal PF constructor in the reference C# is a reference-assembly placeholder; the four-parameter upstream implementation constructor is the correct implementation contract. Both implementations store inputs directly, including null references, signed integer extrema and undefined enum values.

`#nullable disable annotations` preserves oblivious reference annotations. The tests correctly expect `NullabilityState.Unknown` for all reference parameters/properties. No optional/default/`params` behavior is introduced.

The genuine implementation source declares no custom attributes. The live source adds scoped `SuppressMessage` uses for `SST2241`, `RCS1170` and `SST2332`. These are appropriate to preserve the explicit constructor and canonical private auto-setters. Repository/root project files do not define `CODE_ANALYSIS`, so normal compilation should omit the conditional suppression attributes from shipping metadata. Auto-properties intentionally preserve compiler-generated backing fields and getter/setter attributes. An actual raw product/reference/runtime metadata comparison is still required; the current tests do not verify custom attributes, method/return attributes, backing fields, or compiler-generated attributes.

## Analyzer and test review

The live `SST2332` suppressions are necessary: the prior unsuppressed owner build recorded four `SST2332` errors for the PC properties. Existing strict net10 owner-build receipts after the suppressions report 0 warnings and 0 errors for both owners. Those receipts are useful analyzer evidence but are not a final cohort seal because they do not bind all reviewed source/test/validation hashes and do not execute this focused project.

The focused project is correctly isolated: default compile items are disabled; it references the real PC/PF projects; and it links exactly the two live tests with the required `System.Reflection` and `System.Windows` global usings. Expected discovery is six methods and ten argument-expanded cases: six PC cases and four PF cases.

The behavioral coverage is strong. It exercises all null combinations for the visual references, integer extrema, defined and undefined change values, all-null/all-distinct static-resource references, boxed identity, both constructors, all public getters, and all eight private setters through reflection. The reflection calls make the private setters reachable for coverage without changing the public API. The product files contain no conditional branches, so a measured zero branch denominator is N/A.

Remaining test/evidence gaps are admission blockers rather than source behavior defects:

- neither test file nor the focused project has a retained execution result;
- no measured whole-file line coverage exists, so the required >=98% result is unproved;
- no raw attribute/backing-field/accessor comparison exists;
- no caller compiled against the genuine WPF reference assemblies has been run against the RPF owners;
- only prior net10 owner builds are retained; the focused multi-target matrix has not been demonstrated.

## Provenance repair overlay

The overlay adds complete affected upstream implementation files, exact declaration excerpts from the full retained reference C# files, complete upstream MIT license text, the WPF commit and reference-binary pins, and a guidance manifest under the validation directory already used by the focused project. The proposed product files point to that populated directory.

Pinned upstream source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

Pinned genuine WPF 10.0.13 reference inputs:

- `PresentationCore.dll`: `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`
- `PresentationFramework.dll`: `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`
- retained PC implementation source: `e4eaf3503a7b2f60fd55e8ee846c834ce2dee4ce818a6a3f4343979ad6121769`
- retained PF implementation source: `936584fc57fecd02265390e17dccdc8ffc67a240004db03768df05f2a6603692`

## Reviewed live SHA-256 pins

- `src/RPF.PresentationCore/Diagnostics/VisualTreeChangeEventArgs.cs`: `4a46842e40a7cf0bdd4f9e32745dcbbc225a6583f23391e631beeff69fa509db`
- `src/RPF.PresentationFramework/Diagnostics/StaticResourceResolvedEventArgs.cs`: `895d40d7767ac7ce1aa8653b11765cf112b8fcc0e71392f928ec05724e0a7820`
- `tests/RPF.Presentation.Tests/VisualTreeChangeEventArgsTests.cs`: `a3f4734cc387631d60daca57dc301bb51570df45a1d35dc45c7e1439d9748fa4`
- `tests/RPF.Presentation.Tests/StaticResourceResolvedEventArgsTests.cs`: `14dc3d91ca8fc131846bc3dfbb1e5b28e5bc6765c4909761a474c38d78e6d788`
- `validation/DiagnosticCarriersParityV3640/FocusedTests/DiagnosticFocusedTestsV3640.csproj`: `2dd31b0a16d023f5e41f37f8df0ca8d1d317d0d12696a9ac27be47510f90429b`
- genuine reference declaration inventory used for public shape: `200be3a753b892f2d26e75aaea8f3c5e2dc74af949e1c18acf464c99a1cc9407`

Prior analyzer receipt pins:

- PC strict-build receipt: `3148e7224164fe8d7c3d390aa9fc463f9453c5cf4a16410edf65be6b15f2f01c`
- PC strict-build stdout: `69878b4c3dfbf7d707aff2448f058bd761b79d33596c0f55e7f81e69ffdb3f91`
- PF strict-build receipt: `378379b8b5a227b4d1843c09815afab9809baa412b7b4c725c428eba0c8fdc59`
- PF strict-build stdout: `e6e58ee88a8bba1b0ec6765325a231b93cee83e51ed8fd8cfa09d5fd59c0730a`

No build, test, managed program, metadata tool, authored script, Git operation, or network access was performed by this review.
