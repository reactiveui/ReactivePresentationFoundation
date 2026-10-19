# Query-continue-drag event validation — 18 October 2026

Status: **bounded accepted for the passive managed carrier, delegate, localized validation behavior, and typed dispatch**.

This dossier covers `System.Windows.QueryContinueDragEventArgs` and `System.Windows.QueryContinueDragEventHandler` in physical strong-named assembly `PresentationCore`, supplied by repository project `RPF.PresentationCore`. The [consumer guide](../../query-continue-drag-event.md) describes the bounded managed contract.

The retained root evidence was produced on Linux on 19 October 2026 with SDK `11.0.100-rc.2.26504.105` in Release configuration. It proves strict `RPF.PresentationCore` builds for all four target frameworks, a clean analyzer-corrected `net10.0` fixture build, six passing focused tests, 100% coverage of the two selected executable files, the final normal package layout and README identity, exact selected declared metadata against the official WPF runtime, cross-target candidate equality, package/build selected-profile equality, and the required symbolic IL patterns. [ROOT-RESULTS-PENDING.md](ROOT-RESULTS-PENDING.md) binds those claims to exact receipts and keeps every broader unproved gate visibly pending.

This final documentation overlay performed read-only source/evidence inspection and SHA-256 hashing. It did not run a managed program, build, analyzer, test, coverage collector, metadata extractor, Windows process, or network request. Its updates report retained evidence; they do not create a new execution result.

## Corrected-review outcome

The independent v3785 review disposition is **corrected overlay accepted for root verification**. The underlying v3774 contract was sound, but that packet could not be integrated unchanged:

1. Its `Action` predicate and parameter-name spelling violated error-level repository analyzers. The corrected source uses the repository's accepted pattern spelling, `nameof(value)`, and conditional parity suppressions without changing emitted diagnostic text, validation order, or public metadata.
2. Its external fixture depended implicitly on repository target-framework, package-version, analyzer, and editor-configuration policy that MSBuild would not inherit through `ProjectReference`. The corrected fixture pins `net10.0`, TUnit 1.75.0, Microsoft.Testing.Extensions.CodeCoverage 18.12.0, the four analyzer packages, and equivalent strict settings.
3. Its localized test derived expected formats from the candidate resources under test. The corrected test pins every neutral and satellite literal and requires exactly one canonical key per selected resource set.
4. Its evidence plan did not make the base-constructor target an explicit IL gate. The corrected evidence requires the zero-parameter `RoutedEventArgs::.ctor()` call and distinguishes the REF-only internal parameterless placeholder from the runtime/candidate internal two-parameter constructor.

All 14 resource files, the handler, and resource helper are byte-identical to v3774. The payload source changes only in analyzer-compatible source spelling and conditional suppressions. The focused test, self-contained fixture, and evidence requirements contain the other corrections.

That review disposition established source readiness only. Later root receipts establish the bounded build, focused-test, coverage, final-package, raw-metadata, and symbolic-IL results below and support bounded acceptance of this passive managed slice. They do not establish per-TFM no-load compiled-resource manifests, mutation sensitivity beyond the coverage controls, Windows behavior, the complete repository project matrix, a native drag service, or broader WPF parity.

## Exact API and runtime shape under review

| Item | Required contract |
| --- | --- |
| Owner | Namespace `System.Windows`; physical assembly simple name `PresentationCore`; strong-named WPF identity; repository project and package `RPF.PresentationCore` |
| Payload | Public, sealed, nonabstract, nongeneric `QueryContinueDragEventArgs`; `BeforeFieldInit`; direct base `RoutedEventArgs`; no interfaces or type custom attributes |
| Public construction | None |
| Genuine REF construction | One internal parameterless reference-assembly placeholder; it is not the runtime constructor |
| Runtime/candidate construction | One internal `.ctor(bool escapePressed, DragDropKeyStates dragDropKeyStates)` with exact parameter names and no defaults, custom modifiers, or attributes |
| Properties | Getter-only `bool EscapePressed`; getter-only `DragDropKeyStates KeyStates`; get/set `DragAction Action`; ordinary nonvirtual explicit accessors |
| Dispatch | Protected reuse-slot virtual override `void InvokeEventHandler(Delegate genericHandler, object genericTarget)` with exact names and nullable-oblivious references |
| Runtime storage | Exactly three private mutable instance fields: `_escapePressed : bool`, `_dragDropKeyStates : DragDropKeyStates`, and `_action : DragAction` |
| Delegate | Public sealed nongeneric `QueryContinueDragEventHandler : MulticastDelegate`, without `BeforeFieldInit` or authored body |
| Delegate call | `void Invoke(object sender, QueryContinueDragEventArgs e)` with exact names and nullable-oblivious references |

The delegate-generated surface must include its public runtime constructor plus runtime-implemented `Invoke`, `BeginInvoke`, and `EndInvoke`, with RVA zero and exact flags, returns, parameters, and names. The candidate must add no public constructor, event, public field, nested type, interface, generated public resource class, or `DragDrop` service shell.

## Construction and input snapshot

Runtime/candidate construction must call the zero-parameter `RoutedEventArgs::.ctor()` before derived stores. It must not call either the one- or two-parameter routed constructor. The resulting routed defaults are `RoutedEvent`, `Source`, and `OriginalSource` null and `Handled` false.

The constructor stores `escapePressed` and `dragDropKeyStates` unchanged. The defined key mask is:

```text
LeftMouseButton | RightMouseButton | ShiftKey | ControlKey |
MiddleMouseButton | AltKey = 0x3F
```

Undefined bits enter the genuine conditional `Debug.Fail("Invalid dragDropKeyStates")` path, but still reach storage. They do not throw, mask, normalize, substitute `None`, or prevent either input from being retained. Release IL may omit the conditional debug call. `Action` receives the CLR default numeric zero, which is `DragAction.Continue`.

## Action validation and atomicity

The setter accepts exactly numeric 0, 1, and 2: `Continue`, `Drop`, and `Cancel`. Any other underlying `Int32`, including `-1`, `3`, `Int32.MinValue`, and `Int32.MaxValue`, must fail before `_action` changes.

The failure path obtains `DragDrop_DragActionInvalid` using `CurrentUICulture`, then formats it using `CurrentCulture` with the literal argument `value`. It constructs `ArgumentException(String)`, so `ParamName` is null. It must not use an overload that supplies a parameter name, format the rejected integer, or store before validation.

The resource base name is exactly `System.Windows.QueryContinueDragEventArgsResources`. Every selected resource set contains exactly one key, `DragDrop_DragActionInvalid`. The proposed overlay contains the neutral catalog and 13 satellites:

| Culture | Exact composite format |
| --- | --- |
| neutral | `'{0}' DragAction is not valid.` |
| `cs` | `Akce {0} DragAction není platná.` |
| `de` | `{0}-DragAction ist ungültig.` |
| `es` | `DragAction '{0}' no es válida.` |
| `fr` | `DragAction '{0}' non valide.` |
| `it` | `DragAction '{0}' non valido.` |
| `ja` | `'{0}' DragAction は無効です。` |
| `ko` | `'{0}' DragAction이 잘못되었습니다.` |
| `pl` | `Akcja „{0}” DragAction jest nieprawidłowa.` |
| `pt-BR` | `DragAction '{0}' não é válido.` |
| `ru` | `Недопустимое действие DragAction "{0}".` |
| `tr` | `'{0}' DragAction geçerli değil.` |
| `zh-Hans` | `“{0}”DragAction 无效。` |
| `zh-Hant` | `'{0}' DragAction 無效。` |

[RESOURCE-CATALOG.tsv](RESOURCE-CATALOG.tsv) retains the corresponding proposal filename, key, exact format, and message rendered with the required literal. Root must inspect the main manifest and every satellite assembly, verify the exact one-key sets and values, verify `fr-FR` fallback to `fr`, and prove that no generated public strongly typed resource class expands the API.

## Typed routed dispatch

The protected override casts the generic delegate to `QueryContinueDragEventHandler`, then invokes it with `genericTarget` first and the same payload instance second. Sender and payload identity are preserved, including a null sender. Multicast handlers run in invocation order and observe prior `Action` mutations. Handler exceptions propagate unchanged and stop later callbacks.

No explicit guards alter ordinary delegate failure behavior. A wrong delegate type throws `InvalidCastException` at the cast; a null handler throws `NullReferenceException` at invocation. Direct nullable-oblivious delegate calls can pass null sender and payload references.

This override is the selected dispatch contract. It does not establish a `QueryContinueDrag` routed-event identifier, a `UIElement` event, route traversal, a drag producer, or any input/native behavior.

## Corrected inputs in the composed cohort

The live cohort contains the three reviewed product C# files, the neutral plus 13 localized RESX files, the tracked coverage selector, and the focused test. The product and resource bytes retain their v3785 hashes. Root added analyzer suppressions and completed delegate-shape assertions in the focused test; the executed test is 17,354 bytes with SHA-256 `4ab6e7a855b663325ac37963136f36fc69e7c08517cb836641be3a7b230288cd`. The executed standalone fixture is retained as `Evidence/root-v3857/tests/QueryContinueDragParityV3872.csproj`, 1,448 bytes with SHA-256 `b79242cc7c07da0fb9fdae7e6f6c83dbeb4827a00ed21cdeaeb644e2b700f05c`.

| Corrected input group | Count | Integration rule |
| --- | ---: | --- |
| Payload, delegate, resource helper | 3 C# files | Copy only the v3785 corrected bytes. |
| Neutral and satellite resources | 14 RESX files | Copy all catalogs; omitting a culture is outside the reviewed cohort. |
| Focused product test | 1 C# file | The root-corrected test retains pinned resource literals and adds analyzer justifications plus complete delegate assertions. |
| External fixture and metadata plans | 4 files | The executed fixture and the later source-retained Mono.Cecil profiler are retained as evidence. |

Exact reviewed and executed identities are in [PINS.md](PINS.md). Final atomic-integration, collision, generated-schema, duplicate-type, and `DragDrop`-shell receipts remain required before admission.

## Authored focused checks

The retained `net10.0` run discovered and executed all six parameterless `[Test]` methods: 6 passed, 0 failed, and 0 skipped. The analyzer-corrected fixture build completed with 0 warnings and 0 errors.

| Focused test | Retained result |
| --- | --- |
| `ConstructorPreservesEveryValidState` | **PASS** — every named flag, mixed/all masks, both Escape values, default `Continue`, and canonical routed defaults. |
| `UndefinedKeyStateIsRetained` | **PASS** — undefined bit 64 survives construction without replacement or validation exception. |
| `ActionAcceptsExactlyThreeValues` | **PASS** — all three valid values mutate; `-1` and `3` fail with exact neutral text, null `ParamName`, and atomic storage. |
| `InvalidActionUsesEveryCanonicalCulture` | **PASS** — exactly one key and the pinned literal for neutral plus 13 satellites; `Int32.MaxValue`; atomicity; `fr-FR` fallback with `Int32.MinValue`. |
| `TypedDispatchPreservesIdentityMutationAndMulticastOrder` | **PASS** — exact identities, visible mutation, multicast order, typed delegate identity, and direct null arguments. |
| `MatchesPinnedShapeAndObliviousNullability` | **PASS** — owner, type, constructor, properties, hook, delegate-generated surface, names, flags, and nullable-oblivious inputs. |

Reflection access to the internal constructor and protected hook does not create a public producer or event. The focused assertions are independently supported by the retained no-load metadata and symbolic-IL profiles summarized next.

## Raw metadata and symbolic IL results

The retained Mono.Cecil profiler read the official WPF 10.0.13 REF and runtime assemblies plus the four owner-build and four package-build `PresentationCore.dll` actors without loading them. Its final build passed with 0 warnings and 0 errors. Normalized owner-build candidate profiles are identical across `net8.0`, `net9.0`, `net10.0`, and `net11.0` for the payload, handler, and internal resource helper. The selected declared metadata for `QueryContinueDragEventArgs` and `QueryContinueDragEventHandler` is byte-equal after normalization to the official runtime profile.

The raw profiles also retain the deliberate REF/runtime distinction: the REF has the internal parameterless placeholder, while the runtime and candidates have the internal `(Boolean, DragDropKeyStates)` constructor and three private mutable fields. The candidate payload/handler profiles establish the strong-named `PresentationCore, Version=10.0.0.0` owner, exact type/member/property/parameter shapes, generated delegate methods, nullable-oblivious inputs, and absence of an added public resource type.

The symbolic IL verification passes for the official runtime and all four owner-build candidates: one zero-parameter `RoutedEventArgs::.ctor()` call, both unchanged constructor input stores, the literal `value`, `ArgumentException(String)`, the exact typed-handler cast, and `Invoke(genericTarget, this)`. Candidate resource-helper profiles are cross-target equal and show `CurrentUICulture` lookup plus `CurrentCulture` formatting. The four package DLLs are distinct build actors: their file hashes and MVIDs differ from the corresponding owner-build DLLs, while 12 zero-byte normalized diffs prove exact selected metadata plus IL equality for the payload, handler, and helper. Exact actor, profile, and tool hashes are in [PINS.md](PINS.md).

## Package result

The final normal Release pack produced `RPF.PresentationCore.0.1.0-preview.0.822.nupkg`, 1,864,756 bytes, SHA-256 `8e2ce7ca7e129ee7aa61d93b5988a5dd9fc36d7289cde54930d502fe355ebd87`. Inspection found 67 entries: exactly one primary `PresentationCore.dll` and XML documentation pair for each of the four target frameworks, plus exactly 13 culture satellites per target. Its README is byte-equal to live `src/RPF.PresentationCore/README.md` at SHA-256 `4efc1cd13173c7ac92b3938825205e3ba62d708c6b9a4548fd37d2c9ba3d88aa`, contains one consumer-guide link and one dossier link, and no test or validation payload is present. The retained final-repack exit is `0`.

This proves final package structure, inclusion, README identity, and selected package/build profile equality; all 12 normalized payload, handler, and helper diffs remain zero bytes. The package inspection does not extract each TFM's exact compiled neutral/satellite resource values, so that separate resource-manifest gate remains open.

## Authority and provenance

The authority roles are distinct:

- dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplies the MIT-licensed source bodies, validator rules, and localized source catalogs;
- `Microsoft.WindowsDesktop.App.Ref` 10.0.13 supplies the canonical public/protected declaration actor and its deliberate internal parameterless placeholder;
- `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 supplies the genuine runtime metadata/body and satellite-resource actors;
- the corrected v3785 review supplies the only accepted-for-root candidate bytes and exact metadata/IL expectations;
- live `RoutedEventArgs`, `DragAction`, `DragDropKeyStates`, and PresentationCore resource precedent supply real dependencies rather than API shells.

Exact packages, assemblies, sources, resources, license, dependencies, proposal files, and review records are identified in [PINS.md](PINS.md). Documentation preparation rechecked the complete `CORRECTED.sha256` successfully. That hash check establishes packet integrity only.

## Root acceptance gates

| Gate | Acceptance condition | Status |
| --- | --- | --- |
| External authority | Rehash the original absolute `authority/INPUTS.sha256` rows and require the pinned REF package/assembly, runtime package/member, source archive/tag/commit, sources, resources, satellites, and licenses | **PENDING** |
| Atomic integration | Verify `CORRECTED.sha256`; apply every product/test overlay row; reject all collisions, duplicate types, generated owners, and `DragDrop` shells; retain final hashes | **PENDING** |
| Strict four-target builds | Build `RPF.PresentationCore`, `RPF.PresentationFramework`, and `RPF.Presentation.Tests` for `net8.0`, `net9.0`, `net10.0`, and `net11.0` under strict analyzers with zero warnings/errors; inspect actual compile/resource items | **PARTIAL** — `RPF.PresentationCore` passed all four targets with 0 warnings/errors. No retained `RPF.PresentationFramework` matrix is claimed. The full test-project gate is blocked by unrelated analyzer failures in `RoutedCommandTests.cs` from upstream commit `f14c3a52`. |
| Corrected focused fixture | Build and run the analyzer-corrected fixture; record actual discovery, pass, failure, and skip counts | **PASS** — build 0 warnings/errors; 6 discovered/executed, 6 passed, 0 failed, 0 skipped. |
| Raw metadata | Extract without loading and enforce every expected REF/runtime/candidate row, exact physical owner/strong identity, API/field/delegate shape, attributes, names, flags, and nullable metadata | **PASS for the selected payload/handler contract** — official REF/runtime and all four candidates profiled; selected runtime/candidate declared metadata matches; all candidate payload, handler, and helper profiles are equal across targets. |
| Symbolic IL | Require the zero-parameter base constructor call, unrestricted key-state storage, validator-before-store, `ArgumentException(String)`, literal `value`, and typed dispatch; compare symbols rather than tokens/order | **PASS** — required runtime and four-candidate symbolic patterns retained. |
| Resource manifests | Inspect main plus all 13 satellites for exact base name, single key, pinned value, fallback, and absence of generated public resource API | **PENDING** |
| Normal package | Pack through the repository route; require four primary DLL/XML pairs, 13 satellites per target, the exact README/link counts, and no test/validation payload | **PASS** — final repack exit 0; 67 entries; all required counts, README/link checks, exclusions, and 12 selected package/build metadata+IL comparisons passed. |
| Whole-file coverage | Use the corrected scope; independently calculate at least 98% executable line and branch coverage; record measured zero denominators as N/A | **PASS** — event args 17/17 lines and 6/6 branches; resource helper 3/3 lines and measured 0/0 branches; aggregate 20/20 lines and 6/6 branches. Both file-removal controls made the gate fail. |
| Negative controls | Make each matching gate fail for a public constructor, removed setter, annotated delegate input, renamed parameter, extra public member, delegate body/RVA, and changed base-constructor target | **PENDING** |
| Evidence closure | Retain commands, exits, logs, reports, raw metadata/IL/resources, tool source/binaries/hashes, final DLL/PDB/source hashes, package hashes, input-stability checks, documentation hashes, and admission decision | **PARTIAL** — the bounded evidence, decision, 275-row final manifest, and staged index-byte verification pass; per-TFM resource extraction, mutation controls, and the broad project matrix remain open. |
| Bounded managed-slice decision | Accept only the passive carrier, delegate, exact localized validation behavior, and typed dispatch supported by the retained actors | **PASS — BOUNDED ACCEPTED**; native drag production, Windows behavior, and broader WPF parity remain outside this decision. |

The root ledger identifies the exact receipts for the passing and partial rows. This bounded acceptance does not fill adjacent resource-manifest, mutation-control, project-matrix, integrity, Windows, or native drag-service rows.

## Coverage and platform boundaries

The final tracked coverage selector selects the complete payload and resource-helper files. The retained Cobertura report and repository `ChangedCodeCoverage` gate measured `QueryContinueDragEventArgs.cs` at 17/17 executable lines and 6/6 branches and `QueryContinueDragEventArgsResources.cs` at 3/3 executable lines and 0/0 branches. The aggregate is 20/20 lines and 6/6 branches, so every nonzero denominator reached 100%; the measured zero branch denominator is N/A. The declaration-only delegate and 14 RESX data files do not enter this executable selector.

Two targeted report mutations demonstrate that the gate detects a selected file losing all coverage: removing the event-args entries produced 0/17 lines and 0/6 branches for that file and a failing 3/20 aggregate; removing the resource-helper entries produced 0/3 lines for that file and a failing 17/20 aggregate.

The retained Linux execution establishes selected storage, validation, localization, exception, and direct typed-dispatch behavior on its `net10.0` actor. Static metadata/IL and package inspection do not establish a native drag loop, routed-event production, input devices, cursor or drop integration, OLE, rendering, Windows execution, or whole-WPF parity. Direct Windows WPF lifecycle claims require separate Windows-host evidence.
