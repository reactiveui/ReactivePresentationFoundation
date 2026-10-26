# Native mentor and document inheritance validation (330)

This receipt records the validated native inheritance increment. It does not establish complete WPF API or Native AOT parity.

The C# implementation separates ordinary inherited aliases from sticky self-inheritance storage. An alias getter reads the accepted ancestor's current value without child publication. A real coercion difference or inheritable local assignment promotes storage; imported deferred entries retain their accepted producer identity. Actual old/new inherited history comes from the accepting publication, never equality-based source inference.

Document propagation retains independent accepted-history certificates after the original publication frame is disposed. Native callback failures stop descendant notifications; an accepted write interrupted by an RPF typed observer retains its existing extension behavior. Same-property reentry preserves the original historical descendant delta through normal source resolution and coercion while ordinary alias getters retain the nested winning value. Local/style winners suppress hidden inherited recoercion; hidden inherited layers remain available for a later clear. Current-value and coercion-promotion controls remain distinct.

Formatting ownership changes capture the previous inheritance route before synchronization. RichTextBox forwards the actual editor publication snapshot to its document. Source-only transitions do not constitute document edits.

## Native controls

The six behavioral probe folders contain the exact C# probes, a native WPF project, an RPF direct-reference project, and matching native outputs for installed WindowsDesktop 10.0.13 and 11 RC3:

- `certificate`: failed intermediate coercion, unrelated-property acceptance, and lazy promoted formatting through update/local clear/detach.
- `reentry`: owner and intermediate-local nested winners with historical descendant notifications.
- `reentry-coerce`: historical base coercion and current alias getter behavior.
- `reentry-upper`: local/style/current priority and distinct historical coercion promotion.
- `mentor-public`: public context, font, resource, detach and sharing behavior.
- `mentor-failure`: native owner failure stops callbacks while alias getters remain current.

Copy one folder's Program.cs and selected project to an isolated scratch directory before compiling, so repository-wide source analyzers and other receipt projects do not enter the probe. Build Native.csproj on Windows for each declared Windows target. Build Rpf.csproj for each declared target, supplying FrameworkDllDirectory pointing to the corresponding fresh PresentationFramework output directory and SupportingDllDirectory pointing to the matching RPF.Presentation.Tests output directory. Compare normalized stdout exactly; preserve nonempty stderr as a failure.

The additional attribute-metadata folder compares declared public type/member/parameter attributes and flags: 14 rows match exactly on both targets on Windows and Fedora (attribute-metadata-comparison.json). The aot-native-constraints folder is a native-only follow-up probe, not a passing RPF AOT comparison.

## Scoped evidence

Against integrated main 9eee4c51a8a2bf779841bddb72954de23bf13daf plus the pending changes, iteration14's fresh Release net10 PresentationFramework build completed with zero warnings/errors. The compact TUnit run passed 297 tests, with no failures or skips (3.755 seconds), including the formerly failing document/physical-font classes, mentor/alias/deferred controls, and incoming attribute, collection API and context-walk tests. This compact run uses direct references to freshly built production assemblies; it does not replace full-solution validation. Artifacts: mentor327-build14.txt, mentor327-harness14.txt and its Cobertura report.

The immediately preceding run passed 261/263; the remaining two native local/style cases exposed extra hidden inherited coercion, corrected in iteration14. Earlier full canonical runs each failed 38 document tests; those failed results remain preserved. Independent read-only review of the frozen repair found no concrete actionable defect.

Fresh direct-reference Windows and Fedora comparisons each match all six probes on both targets (64 output rows per operating system), with empty error streams. windows-native-comparison.json, windows-mentor-comparison.json and linux-native-comparison.json record the per-probe results. The matching outputs are alongside each probe. MTP reports no missed lines or branches for AttachedPropertyBrowsableForChildrenAttribute in the 297-case coverage report; this file-level result does not imply complete framework parity.

## Final validation and boundaries

The tested source basis is main 9eee4c51a8a2bf779841bddb72954de23bf13daf plus the pending inheritance changes. Fresh strict whole-solution builds passed both targets with zero warnings/errors: Windows 2m39.03 and Fedora 4m44.95. All 39 packages were built per operating system.

| Gate | Windows | Fedora 45 |
|---|---|---|
| Full TUnit suite, both targets | 17,831 passed; 0 failed; 30 expected platform skips | 17,823 passed; 0 failed; 22 expected platform skips |
| Presentation module, each target | 6,015 passed; 1 expected Linux-dialog skip | 6,016 passed; no skips |
| Corrected application smoke routes | 20 passed across native/portable and both targets | 10 passed across both targets |
| Final package verification | 39 valid identities; 8 current assemblies byte matched | 39 valid identities; 8 current assemblies byte matched |

The Fedora original canonical command completed successfully. The Windows command passed its full unit suite but then failed the native dashboard fixture described in smoke-setup.md. After the helper-only correction, all affected smoke routes and package checks were rerun successfully on both systems. The full unit suites were not repeated after that test-helper change; production inputs remained unchanged. Do not describe the earlier failed Windows canonical invocation as a passing run.

The 4,513 code/build input audit found no file differences between the Windows source and Fedora mirror (source-audit.json). The later changed smoke helper was explicitly copied to the mirror before its corrected smoke runs. Parent artifacts mentor327-{windows,linux}-{build,canonical}.txt, mentor330-{windows,linux}-smoke.txt and mentor330-{windows,linux}-package-verification.txt retain the detailed gates. Unit-suite durations were Windows14m53.487 and Fedora11m51.333.

Strict Native AOT is still red: the current .NET10 Linux publish failed on 20 expanded trim diagnostics behind three IL2104 summaries. aot-diagnostics.md records the actual failure and native API/default-constructor constraints for the next C# repair. The planned second native publish was not executed after the first failed. The earlier cohort's non-strict native mentor executable matched 12 rows with three assembly warnings; that does not establish current or warning-free AOT support.

Separate known work includes composed metadata callback order and ordinary registration/default-metadata isolation, additional native API/context-walker contracts, and full platform/AOT coverage. Preserve the queue's concurrent Panel/generator next actions. The exact native public API remains the priority when designing generated AOT metadata; do not replace native constructors or converters with incompatible shortcuts.
