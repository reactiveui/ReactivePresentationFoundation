# Declared-type assignment equality and pending animation removal

This is a partial compatibility receipt. Ordinary dependency-property assignments now use native WPF's declared-type comparison: reference identity for reference properties, and value equality for declared strings and value types. The internal Core comparer also governs typed observer delivery; standalone Core properties retain their existing equality behavior. No public API was added or removed.

Native WindowsDesktop 10.0.13 and 11.0.0-rc.3.26522.148 probes independently establish six assignment cases. Distinct equal reference values, including strings and boxed integers assigned to an `object` property, publish one change without invoking application reference equality. Declared string/integer properties suppress equal-value changes. Every case stores the newly assigned instance. The same six observations match the standalone RPF oracle on .NET 10 and 11.

Native value-type equality also confirms that a nested assignment wins over the interrupted outer assignment. Existing callback fixtures retain their mutable application state inside declared value-type carriers, boxed once to preserve every identity assertion. Their original callback cases, exceptions, raw-value assertions and refresh checks remain. An independent ContentControl probe confirms zero reference `Equals` calls while replacing logical membership and delivering the exact old/new hook payloads.

Four new parameterized animation cases cover removal before the replacement's first frame and removal of an obsolete replacement. Native `Remove()` retains the immediate snapshot, then restores the base after dispatcher processing; an obsolete clock cannot detach its successor. The tests use the existing isolated dispatcher and manual timing source. The previously uncovered `Animatable.cs:280` snapshot-owner cleanup executes in the passing cohort.

## SDK alignment

Upstream advanced to SDK 11.0.100-rc.3.26522.148 during this work. The four upstream commits were fast-forwarded without replacing their documentation or queue records. Both test environments now select RC3; the Windows macOS cross-build workload was registered for the new feature band. The WSL profile, archive SHA-512 and provisioning guard match the repository pin.

A new profile consistency test first failed against the stale RC2 profile, then passed after alignment. Setup tests passed 18/18 on Windows; Fedora passed the two platform-independent cases and skipped 16 Windows-only installer boundary cases. Bash syntax and the actual provisioning profile guard passed. The historical RC2 reference/clone receipt remains unchanged; these checks do not claim a newly exported RC3 reference image.

## Verification

- Strict Release solution builds on Windows and Fedora: zero warnings/errors, both target frameworks.
- Full RC3 canonical Windows run: 17,171 passed, zero failed, 30 expected skips; 17,201 total. Fedora: 17,163 passed, zero failed, 22 expected skips; 17,185 total. All four Windows portable/native application routes and both Fedora portable application routes passed their five checks each, including the first route within the full suite.
- Windows Core/WindowsBase/Presentation cohort: 13,694 passed, zero failed, two Linux-only dialog skips; 13,696 total.
- Fedora equivalent: 13,696 passed, zero failed/skipped.
- All 20 changed C# files and nine build/setup inputs are byte-identical between the tested workspaces. The source manifest records raw SHA-256, LF-normalized SHA-256 and Git blob identities, accounting for Git text normalization.
- All 14 added executable production lines are covered by the fresh Windows cohort. MTP reports Core `ReactiveProperty<T>` at 15/15 lines and `ReactivePropertyStore.Notify` at 9/9 lines with all reported branches covered. Fedora Animatable coverage is 173/190 lines and 96/96 reported branches.
- Core's 85 and WindowsBase's 1,457 public/protected metadata records remain identical to the retained baseline on each target. This is a regression comparison, not a complete native API audit.

The compact archives retain 46 native-proof entries and 132 final-evidence entries, each verified by SHA-256 readback. Initial failing equality cases and the fixture corrections remain in the evidence; assertions were not removed to obtain passing results. Independent read-only implementation and SDK/profile reviews found no actionable issues.

## Explicit remaining work

Coercion equality is a separate, confirmed gap. Native declared string/integer coercion retains the input instance when the proposed result compares equal; RPF currently retains the proposed instance. Native reference coercion avoids application `Equals`; RPF still invokes it. `DependencyPropertyHelper.GetValueSource` is also absent, so its API, source classification and modifier flags require implementation and native-backed tests. The native coercion probe and current RPF mismatch are retained for that next increment.

Descriptor contracts, remaining expression/child ownership boundaries, captured-metadata behavior, complete native API audits, pointer/serialization/rendering behavior and Native AOT trimming diagnostics remain open. This receipt does not certify complete WPF parity or full Native AOT support.
