# Current/coercion accepted entries

Independent public-API C# controls against Windows WPF .NET 10.0.13 calibrate the private accepted-entry implementation in this increment. This is scoped evidence, not a complete WPF parity claim.

`native-proofs.zip` preserves the exact raw source/project/output bytes for 55 proof members, with per-member SHA-256 values in `native-proofs.json`. Every member was read back and verified. Execution hashes quoted in the loose receipts refer to those archived raw bytes; Git may normalize line endings in the readable loose copies. Generated proof-project bin/obj files are excluded.

The 64-line matrix covers default/local sources, pre-existing current modifiers, equal/different requests, identity/distinct metadata coercion, and explicit recoercion. A coercer executes once for an equal-default request. An unchanged equal local request does not create a new current modifier. A distinct coercion result owns coercion instead of current value; a later CoerceValue reevaluates its preserved raw base rather than retaining the superseded current proposal. Identity-coerced genuine current modifiers survive recoercion.

These controls must be compared with the current RPF implementation before changing generic admission, no-op optimization, or modifier retirement. They supplement the pending captured-metadata dispatch and generic coercion reentry/freeze controls; they do not replace those protocols with source-flag facades.

Current RPF comparison is now executed (rpf-before.txt, exact helper/project and producer DLL hashes retained). Concrete differences include two coercer invocations instead of one on first distinct current assignments, and recoercing a previously distinct-coerced current proposal from the superseded proposal instead of the native preserved raw base. RPF also retains a coercion modifier after native has removed it. The RPF helper uses existing internal modifier inspection because the public DependencyPropertyHelper remains absent; effective values, local projections and coercer counts are direct public observations. Do not interpret its internal flags as complete native public source API coverage.

The readable RpfCurrentMatrix.cs copy has trailing whitespace normalized. Its exact original bytes, including the source hash referenced by the execution identities, remain in ../physical-run291/probe-source-originals.zip with a verified per-member manifest.

## Independent admission/reentry control (2026-10-25)

`NativeReentry.cs` was copied verbatim to `%TEMP%/rpf-native294-independent/Program.cs` and run with `dotnet run --project "$env:TEMP/rpf-native294-independent/Native.csproj"` outside repository imports. The project uses Microsoft.NET.Sdk, OutputType Exe, TargetFramework net10.0-windows, UseWPF true, ImplicitUsings enable and Nullable enable. `native-reentry.txt` retains all 22 observations. `CurrentMatrix.cs` was independently executed in the same project first; `native-matrix-independent.txt` retains its 64 observations. No repository production DLL is referenced.

The four outer SetValue/SetCurrentValue versus nested SetValue/SetCurrentValue combinations complete the outer admitted candidate. Throwing preserves the latest nested accepted value, or the prior accepted entry without a nested write. Returning UnsetValue instead accepts the pre-outer effective value, even overwriting a nested accepted value; it removes current ownership while retaining native coercion ownership. Raw local is the outer proposal for SetValue and the prior raw base for SetCurrentValue. Freezing inside coercion freezes the prior effective child; the admitted candidate completes with its returned mutable child on the frozen owner.

Native IsCoerced is true for genuine current modifiers even when metadata coercion is identity. Existing RPF internal HasCoercedValueModifier is narrower and is not asserted as a public native IsCoerced equivalent. The focused tests assert effective/local values, exact callback counts and genuine current ownership; raw native flags remain in these receipts.

SHA256 NativeReentry.cs: 7CBA8F31A58E7CFE4A6FEB3402BD8B6E9D3B0F7A0B828FECBEB37A9643525564
SHA256 native-reentry.txt: 22A776A51C95C4FC24FF81AA2EF4B5B2FED82DCA325AEF03A80E74C9CE92BFC9
SHA256 native-matrix-independent.txt: 2419C5DEE17DC5B4B17529A3FC1515213ECCA4733C70318651BC9EC7C188041D

## Implemented boundaries

Lexical admission and preparation are separate from accepted raw/current/coercion composition. Successful validator/coercer reentry permits the admitted outer completion; thrown preparation retains actually accepted nested state. UnsetValue coercion instead accepts the pre-coercer effective snapshot. Raw source and metadata old-value capture occur after successful validation and before coercion. A discarded current proposal cannot become a later recoercion base. InvalidateProperty retires current input; CoerceValue preserves genuine current input.

Already admitted completion after Freeze prepares copy-on-write raw, modifier, accepted-entry and frozen effective maps before publication. Frozen local projection captures one storage snapshot. The Run physical-publication path checks actual deferred/physical base ownership rather than mistaking an ordinary coercion cache for physical text storage.

New incoming raw bindings expose their uncoerced default during the initial source getter. Initial DoNothing then coerces that default once without falsely accepting a null source transfer. A current write in the getter does not constitute a binding source transfer. Existing expressions receiving later DoNothing retain their accepted source. Native controls and exact further cases are in `regression-native/NativePendingFurther.md`; the four-line `PendingPublicOracle.cs.txt` uses public APIs and explicit preservation of its reflected source property for Native AOT.

To repeat the public pending probe, copy its source to Program.cs in an independent temporary directory. For native WPF, use `regression-native/PendingBindingDefault.csproj.txt` as Native.csproj and run Release. For portable execution, use `../physical-run291/RpfOracle.csproj`, change its Compile Include to Program.cs, and pass OracleTargetFramework plus FrameworkDllDirectory pointing to the freshly built PresentationFramework output. Publish that portable project with PublishAot=true and linux-x64 for the AOT comparison. The same source produces four observations on every route.

ContentControl logical hooks now execute their supplied old/new transition, including omitted, stale, delayed and manual base calls. The effective Content determines public child enumeration. Native foreign adoption and partial failure observations are retained in `content-native/README.md`.

## Verification

Fresh Windows presentation tests pass on both targets: 5,794 total, 5,793 passed, zero failed and one expected native-dialog skip per target. The four new default-binding observations fail against the preserved pre-increment products on each target and pass in the current suite. Original accepted-entry baseline controls retain their separate red results.

Both Windows managed targets match native physical Run observations (22) and pending binding observations (4). Both Fedora managed and Native AOT targets match those same observations. Trimming warnings are retained in the build logs; these finite probes do not prove full framework trimming support.

The Windows solution gate passes 17,013 tests with zero failures and 30 expected skips across 43 modules. Fedora passes 17,005 with zero failures and 22 expected skips across 41 modules, under private KDE/Wayland, X11 and D-Bus services. Windows portable/native application smoke routes pass five tests each on both targets; Fedora portable routes pass five each. Core, WindowsBase and PresentationFramework packages were refreshed from current products; all six packaged DLLs per platform match their product outputs. A separate Windows smoke repeat with those fresh packages passes all four routes. All 15 DLL copies in the final five portable applications match current products on each platform.

The first Fedora run omitted the private display and failed the native dialog test; that setup failure and the initially missing isolated package feed are retained alongside the corrected successful run. Earlier failed engine/test iterations remain evidence, not accepted results. `final-validation.json` records the 37 frozen source/test identities and exact accepted totals. Scoped style verification passes; strict product and solution builds have zero warnings/errors.

A later analyzer check identified a pre-existing readonly mutable Size field in the test helper. Its value-property cleanup passes 43 affected tests on each Windows target and the final scoped analyzer check, but remains outside this framework commit until its Linux recheck. After the successful full Fedora gate, the host refused WSL cold starts with HCS resource errors; elevation was canceled. A temporary memory-cap trial also failed and its active settings were cleared. This does not change the framework products or the accepted full-gate results.

`final-evidence.zip` retains the exact full-gate source bytes, raw logs, focused coverage, API comparisons and product identities. Its read-back hashes are inventoried in `final-evidence.json`; raw source bytes are retained because Git may normalize their line endings.

The compiled metadata audit preserves 3,076 visible WindowsBase records and 11,620 visible PresentationFramework records on each target, with zero before/after deltas. `regression-native/ContractMetadataAudit.cs.txt` is the exact audit source. It compares attributes and signature records, does not resolve assembly identities or type forwarders, and is not complete ABI certification. These are metadata record counts, not counts of APIs missing from native WPF.

## Explicit remaining work

Active-animation/current precedence still differs from the six retained native observations. FrameworkElement binding ownership remains a separate pending-lifecycle implementation. Plain DependencyObject child-subproperty notification behavior, foreign visual materialization exception type, captured-metadata virtual dispatch and event-argument equality, and the public DependencyPropertyHelper surface still need native-calibrated correction. Broader compiled metadata differences, pointer/serialization failures, rendering and full Native AOT support remain part of the active overall goal.
