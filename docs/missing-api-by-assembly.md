# Missing WPF API by assembly

| Assembly | Missing types | Missing members |
|---|---:|---:|
| PresentationFramework | 13 | 116 |
| PresentationCore | 21 | 90 |
| WindowsBase | 2 | 0 |
| System.Xaml | 0 | 0 |
| UIAutomationTypes | 1 | 0 |
| UIAutomationProvider | 1 | 0 |
| UIAutomationClient | 0 missing, 52 declared only | 0 missing, 442 declared only |
| ReachFramework | 0 missing, 2 declared only | 0 missing, 15 declared only |
| System.Printing | 0 missing, 7 declared only | 0 missing, 248 declared only |
| System.Windows.Controls.Ribbon | 0 missing, 57 declared only | 0 missing, 1137 declared only |
| PresentationFramework.Aero | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Aero2 | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.AeroLite | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Classic | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Luna | 0 missing, 0 declared only | 0 missing, 0 declared only |
| PresentationFramework.Royale | 0 missing, 0 declared only | 0 missing, 0 declared only |
| UIAutomationClientSideProviders | 1 | 0 |
| PresentationUI | 0 | 0 |
| WindowsFormsIntegration | out of scope | - |
| System.Windows.Presentation | 0 | 0 |

The rows below `System.Xaml` and the sections from `UIAutomationTypes.dll` onward come from a member-level comparison with the WPF 11.0.0 reference assemblies on 11 November 2026. It covers nested and forwarded types, kind, base type, public interfaces and public and protected members. To repeat it, build the RPF assemblies and run `dotnet run --project tools/MissingApiInventory -- --members <rpfDir> <wpfRefDir> <fxRefDir> [assembly.dll ...]`, where the reference directories are the `ref/net11.0` folders of `Microsoft.WindowsDesktop.App.Ref` and `Microsoft.NETCore.App.Ref` 11.0.0. The first four rows still count only missing top-level types; their declared-shape differences are listed in their own section.

The parity target is WPF 11.0.0. The entries and totals below were generated from WPF 10.0.13 reference assemblies and retained for incomplete implementations; they have not yet been fully rebaselined against WPF 11.0.0. Member gaps on other types RPF already defines are not listed here. Entries remain until implementation and platform verification are complete; a partially implemented entry is marked below.

A bounded comparison found no public top-level type-name changes in these four assemblies between WPF 10.0.13 and 11.0.0. It does not cover the full metadata or behavior needed for parity; see [the baseline observations](../validation/Wpf11Baseline/README.md).

WPF 11 reference assemblies use binary version `11.0.0.0`, but RPF's WPF assembly identity is still `10.0.0.0`. Forwarders and the pinned `System.Windows.Extensions` runtime ownership also require a coordinated migration before WPF 11 binary compatibility can be claimed. A [bounded servicing audit](../validation/Wpf11ExtensionsServicingAudit/README.md) compares original signed 10.0.13 and 11.0.0 inputs; it does not establish package closure or approve changing the pinned owner. The two owner projects restore the reviewed 10.0.13 input automatically, while other projects retain the 11.0.0 central version.

## PresentationFramework.dll

Missing types: 13. Missing members (including on missing types): 116.

The `IProvideCustomContentState` interface is available, but navigation journaling does not yet invoke it.

The portable SDK now generates a synchronous STA process entry point while waiting for asynchronous shutdown. An executable entry-point test passes on Windows and Fedora 45; with a freshly built compiler and locally packaged framework, the Windows dashboard opened and cancelled a real Shell folder picker. This does not establish full dialog parity or verify the packaged framework against the current source.

Eleven managed `OpenFolderDialog` cases covering names, options, reset, snapshots and event behavior match WPF 11.0.0 on Windows and pass against a fresh RPF source build on Windows and Fedora 45 (using copied portable binaries and the available .NET 11 release-candidate runtime). They do not exercise a native chooser or establish complete dialog behavior; see [the focused fixture](../validation/OpenFolderManagedContract/README.md).

GTK folder recent-item registration waits responsively for launch identity for up to 250 ms before using its fallback. A later identity attempt gets a fresh wait, while repeated acceptances during one stalled attempt do not. Controlled native X11 tests cover completion during the wait and a stalled reader; deterministic coordinator tests pass on Windows and Fedora 45. The fallback can still omit host arguments, and Wayland, macOS and full Native AOT remain unverified for this change; see [dialog limitations](file-dialogs.md).

Nested GTK recent-item acceptances retain their own deadlines across identity retries, and the coordinator rechecks the reader after registration callbacks. Portable tests cover expiry, reentry and registration failure; the nested timing cases have not yet been exercised with a native chooser.

GTK recent-item capacity flushes reserve the triggering acceptance before invoking older registrations, preventing a reentrant acceptance from overtaking it. A cancelled flush boundary no longer skips older live selections. Portable tests cover ordering, cancellation and input snapshots on Windows and Fedora 45, and the source-linked coordinator fixture passes as Linux Native AOT. A controlled Fedora X11 test seeds a full queue and accepts real outer and nested GTK choosers while exercising native registration. The 64-path pending queue remains bounded, but active reentrant calls can retain additional snapshots on their stacks; native owner-close cancellation, native Wayland and macOS, and full-framework Native AOT remain unverified.

Fedora X11 also verifies controlled cancellation of the seeded capacity boundary during native outer and nested chooser flow. GTK folder selection now composes a dialog and chooser widget so RPF applies acceptance and recent-history policy before registration, including for a synthetic stock accept response. Native X11 tests cover Select, RPF name-entry Return and GTK location-entry Return after a conflicting selection, plus synthetic activation and cancellation; private KWin Wayland tests cover rooted-tree and nested capacity behavior. A subsequent XTest file-list Return/double-click test verifies navigation before explicit Select, event veto and history, matching the observed Windows WPF and RPF-hosted Shell example. This server-injected input is not physical hardware; arbitrary input routes and owner-close boundary cancellation remain unverified. No new framework mismatch was demonstrated; see [composition verification](../validation/FileDialogs/CompositionVerification.md) and [file-list input verification](../validation/FileDialogs/FileListInputVerification.md).

Custom `ShaderEffect` cloning has an additive exact-type constructor registry; managed clone tests pass on Windows and Fedora 45, and a source-linked native registry fixture passes on both platforms. Full-framework Native AOT publication still fails in generated XAML metadata paths. See [the focused verification](../validation/ShaderEffectAot/Verification.md).

Native file-list keyboard range and select-all multi-selection now have focused X11 and nested Weston Wayland-seat verification, including exact selection, acceptance, veto, cancellation and recent-history membership. Windows WPF and RPF-hosted Shell examples return the expected two-folder selection. The nested Wayland test receives server-injected keys through its compositor host; it does not establish physical hardware or ordinary KDE-seat behavior. No new framework mismatch was found, and arbitrary input routes, native macOS and full-framework Native AOT remain unverified; see [multi-selection verification](../validation/FileDialogs/MultiselectVerification.md).

Native X11 and nested Weston Wayland file-list mouse Ctrl-click and Shift-click selection now have focused acceptance, veto, cancellation and recent-history verification. The private compositor delivers server-injected XTest host events to the native Wayland GTK pointer seat; this does not establish physical hardware or ordinary KDE-seat behavior. No production mismatch was demonstrated; other mouse gestures, native macOS and full-framework Native AOT remain unverified; see [mouse multi-selection verification](../validation/FileDialogs/MouseMultiselectVerification.md).

Ctrl-click removal of either endpoint from a proven native two-row selection now passes focused X11 and nested Weston Wayland tests, including retained-path results, veto rollback, cancellation and recent-history absence for removed items. Windows WPF/RPF examples return the expected result after keyboard Ctrl+Space removal; the Fedora example exercises synthetic Ctrl-click. Final-row tests independently prove an empty raw GTK selection while the name entry retains the last child, which explicit Select accepts; veto, cancellation and history pass on X11 and native Wayland. The Windows retained-name comparison does not independently prove the raw Shell selection was empty. No product mismatch was found. Other toggle sequences, physical hardware and full parity remain unverified; see [deselection verification](../validation/FileDialogs/DeselectionVerification.md) and [empty-selection verification](../validation/FileDialogs/EmptySelectionVerification.md).

Focused Ctrl+A/Backspace clearing after final-row deselection now has native X11 and nested Weston Wayland tests: the raw list remains empty, the entry becomes empty, and Select accepts the current directory with correct veto, cancellation and history. Windows WPF/RPF examples show the same result after keyboard Ctrl+Space and clearing, although their raw Shell selection was not independently inspected. No new framework mismatch was found; see [cleared-name verification](../validation/FileDialogs/ClearedNameVerification.md).

The portable `Calendar` and `DatePicker` now have initial default templates and are exercised together in the maintenance planner. Their focused comparisons cover basic month, year and decade presentation, selection, blackout dates, template precedence and picker interaction. This is not complete parity: calendar drag and keyboard selection, right-to-left presentation, platform theme artwork, popup lifecycle and broader accessibility behavior still require verification or implementation. See the [calendar presentation tests](../validation/CalendarPresentation/README.md) and [date-picker presentation tests](../validation/DatePickerDefaultPresentation/README.md).

A Windows-hosted `net10.0-macos` cross-build of the presentation framework, using already-built portable dependencies, remains blocked by trimming-analysis errors in reflection-based markup and generated registrations. The media-player type collision found earlier in that build has been corrected; this does not establish macOS compilation or Native AOT support.

GTK preserves a typed folder-name intent across tested delayed startup notifications, including while acceptance validation is pending, provided the entry, folder, meaningful selection and tree intent remain unchanged. Tests cover edits, selection and navigation invalidation and the delayed startup scenario on X11 and headless Weston Wayland. A gated GTK 3 test also covers an invalid startup file followed by a later visit to the same path as a directory. Its busy-cursor and mount-wide request-count witnesses are GTK implementation-specific and do not identify individual requests. Headless Wayland has no physical input seat. Changed-hint selection precedence and native Shell timing remain unverified.

Cocoa's shared folder acceptance worker rechecks dereferenced directory targets before publishing a selection; a missing target or Unix ENOENT/ENOTDIR during link resolution invalidates the selection. Windows and Fedora managed and source-linked Native AOT tests cover this conservative behavior, but native Cocoa execution and equivalent WPF Shell race timing remain unverified. A target may still change after the recheck, and undereferenced selections retain their existing behavior.

The BAML deferred-content reader explicitly selects the System.Xaml node writer where the WPF markup writer is also in scope. The existing BAML suite passes on Windows and Fedora; this compile correction does not complete BAML behavior.

Storyboard clock snapshots retain tested explicit target references, including cloned mutable Freezable targets, and resolve tested single dependency-property path parameters. Focused tests compare these cases with Windows WPF 10.0.14 and run on Windows and Fedora 45; broader property paths, animation behavior and Native AOT remain incomplete or unverified.

A WPF 10.0.13 local-folder probe showed that opening a child after editing the folder entry replaces the edit with the child's name. GTK tests observe the same result after a native folder request on X11 and headless Wayland; they do not simulate physical input. See `validation/FolderEditNavigationOracle` for the WPF probe.

Windows folder setup samples the live default-directory hint after resolving the initial Shell item, matching WPF's order. Synthetic reentrant resolver tests cover changes in both directions; real Shell reentrancy during parsing remains unverified.

Unix folder-history files open in nonblocking mode so a FIFO without an available writer cannot indefinitely occupy a startup worker. Linux FIFO behavior is covered by isolated tests; native macOS execution remains unverified. Path lookup and regular-file I/O can still block, and nonblocking mode does not guarantee prompt completion for every filesystem or device.

GTK and Cocoa folder-history reads check for cancellation between bounded stream reads, so an abandoned partial read does not start another read. A filesystem open or read already in progress cannot be interrupted; native Cocoa behavior remains unverified.

Windows folder-dialog custom-place installation handles the `ArgumentException` family from the Shell call as WPF does, while propagating other failures. Synthetic COM tests cover an argument-exception subclass; whether the Windows Shell returns that HRESULT in practice is unverified.

Collection-view registration now discovers non-null compile-time constants in direct collection initializers, including built-in numeric and enum conversions. Generator tests and registered-only real-view tests cover representative cases on Windows and Linux, with a Windows WPF oracle and an isolated Linux Native AOT registry fixture. Runtime-supplied items and user-defined conversions still require explicit registration when reflection fallback is disabled; this does not complete the folder-dialog entry or establish full-dialog Native AOT support.

GTK open and save file-dialog custom places resolve Unix parent components on bounded workers before owner-thread installation; missing intermediates are omitted and final links are retained. X11 and headless Wayland tests exercise pending shortcut cancellation and traversal. Running filesystem calls cannot be interrupted and the worker pool is shared with folder shortcuts. X11 and headless Wayland tests cover live-list mutation, property replacement, cancellation and resolver-failure precedence during a wait; mutation can invalidate enumeration, and WPF Shell reentrancy is unverified. Windows Shell comparison remains incomplete.

GTK folder tree acceptance retains an affirmative response during slow filesystem validation and starts its bounded native-navigation wait only after a valid target is known. Controlled Windows and Linux tests cover slow, invalid, cancelled and superseded validation; native X11 and headless Wayland tests cover surrounding navigation behavior. Filesystem calls already running cannot be interrupted, and native Windows Shell timing remains unverified.

A strict Linux Native AOT folder-dialog publish from `bf4a231c2` still fails; a repeat native analysis emitted 421 analysis-error lines and produced no executable. Descriptor special-method discovery remains among the diagnostics, including provider-projected types and nonpublic method lookup that require WPF-compatible handling.

With registered descriptor convention lookup and generated known-empty registrations applied to that source snapshot,
the strict publish emitted 417 analysis-error lines and no longer reported the four special-method lookup diagnostics.
The isolated registry fixture passes under Linux Native AOT, but the full folder-dialog publish still fails and native
macOS execution remains unverified. Provider projections must be registered by exact type identity.

Attached-accessor provider inputs can now be registered for Native AOT, including generated registrations for
directly named dependency-property owners and value types. A strict Fedora publish on a `91564a5d5` source snapshot
emitted 417 analysis-error lines before this change and 415 with it applied; the two accessor-input diagnostics were
absent, but the full publish still failed. The complete attribute path and dynamic type registration remain incomplete.

Attached descriptor value-type attribute lookup now uses the same registered provider input. On a clean `e449740f5`
Fedora snapshot, strict analysis emitted 415 errors before this change and 414 after rebuilding with it; the former
attribute-input diagnostic was absent, but no dialog executable was produced. Runtime `AttributeProvider` type-name
and member resolution and full Native AOT descriptor behavior remain incomplete.

Registered-only attached attribute-provider expansion now accepts explicit exact name-to-type or known-missing
registrations, preserving runtime first-member ordering and one-level imports. A strict Linux Native AOT registry
fixture passes; dynamically supplied mappings still require registration and the full descriptor has not been
verified under Native AOT. A Fedora dialog analysis on a clean `b026a1df6` snapshot reported 414 errors before and
after this change and produced no executable.

XAML assignment-handler types can now be registered explicitly for a registered-only Native AOT path. The Linux
source-linked Native AOT fixture passes, while real-schema tests pass on Windows and Linux. A default Fedora dialog
publish still reports 414 analysis errors and produces no executable. Generated handler registration covers statically discovered schema owners and directly constructed XamlType owners with declared or inherited handler attributes; generator tests also cover runtime-forwarded attributes with competing same-name assemblies; custom-provider and dynamically selected owners still require explicit registration.

GTK forced hidden-file visibility now retains later observed shared-preference changes, including observed round trips, after a chooser toggle;
if the chooser changes last, its choice is retained. Isolated X11 and headless Wayland tests cover both orders.
Same-value writes, coalesced notifications and changes racing the final sample can remain unobservable.

GTK open and save file-dialog directory and filename hints also use filesystem-aware parent traversal, retain hint precedence and allow a new save filename. Native X11 and headless Wayland tests cover initial and default directories and absolute and relative filenames; filesystem work remains synchronous and Windows Shell comparison is incomplete.

GTK file dialogs resolve navigation roots through the filesystem and expose a supplemental tree without restricting initial folders, navigation or selection. A pending root probe presents a cancellable chooser, and its result is discarded after cancellation; an already-running filesystem call may remain blocked. X11 tests cover Escape and Return with a prefilled filename during the wait; Wayland keyboard delivery remains unverified. WPF 10.0.13 open/save probes and X11 and headless Wayland tests cover outside initial folders, navigation and selection; broader Shell namespace behavior remains incomplete.

GTK file dialogs also retain the startup keyboard guard for a Return held across root-probe completion. X11 tests cover repeat and focus transitions; unavailable event timestamps and releases outside the chooser remain limitations when reconciliation is unavailable or has not yet run.

GTK folder acceptance can complete alongside a continuously ready normal-priority GLib source, while queued X11 keyboard cancellation and a queued native Cancel callback remain effective in focused tests. Higher-priority source starvation and unread Wayland input ordering remain unverified or incomplete.

X11 and headless Wayland tests also cover cancellation and a captured chooser failure dispatched from inside the completion source's nested native iteration, including selection preservation and chooser recovery. Windows WPF probes of an unset `ClientGuid` observed the supplied default folder, or Documents without a default, after a previous acceptance in the same process and in separate processes sharing one executable and application identity; broader Shell history scope and timing remain incomplete.

Collection-view item-type inference follows WPF's interface-name matching and stops at an
`ICustomTypeProvider` item contract, while continuing past an `object` contract. Native AOT
collection metadata discovery and representative-item behavior remain incomplete.

For `ListCollectionView.AddNew`, representative items now use their runtime type or their
`ICustomTypeProvider` type without consulting a `TypeDescriptor` reflection provider. Constructor
discovery samples the projected view when filtering, sorting or grouping is active and caches the
first known type's constructor result, including a missing constructor. A Windows WPF 10.0.13 probe
and Windows and Linux tests cover provider redirection, custom types, filtering and constructor cache
behavior. Generic interface inference and Native AOT constructor discovery remain incomplete.
For synchronized views, representative selection now uses the owner-thread shadow while
source changes are queued. `CanAddNew` notifications for additions, replacements and resets are
raised before the shadow update when no item type has been cached. A Windows WPF 10.0.13 probe and
managed tests cover queued additions, removals, replacement callbacks and `AddNew` before replay;
grouped and sorted-group replacement callbacks were also checked. Nested pending drains leave an
enclosing replay batch with its owner and process only newer queued changes. A reset notification
clears newer pending changes without cancelling a detached batch; an explicit queue clear still
cancels it. Windows WPF 10.0.13 probes and managed tests cover owner and worker resets and explicit
clearing during replay. Owner notifications
run inline when no newer changes are pending, and an insertion beyond the replay shadow throws.
Windows WPF 10.0.13 probes and managed tests cover a nested `AddNewItem` followed by the queued
insert and removal, invalid insertion indexes, and edit cancellation with an unreplayed tail.
After an edit-cancellation failure, the covered unshaped removal exposes the changed shadow while
retaining its prior currency, as in the native probe. After a nested clear or refresh in a
constructor capability callback, the covered in-flight add, replace or reset continues against
the new shadow, including WPF's range failures, duplicate occurrences, source-absent items and
original replacement payload. A nested clear still discards an unprocessed queue tail. Native WPF
10.0.13 probes and managed tests cover these unshaped cases. Detachment releases the public source
reference, continues already queued changes, and ignores later source notifications; the covered
unshaped callback and detached-operation exceptions match native probes. Live item observations
also remain active after detach. WPF 10.0.13 probes and managed tests cover individual sorting,
filtering and grouping modes, queued sorting work and a queued insertion, including the different
registered and unregistered filtering results. A managed lifetime test also checks that these
retained observations do not root an abandoned detached view. Combined sorting, filtering and
grouping with a shared observed property now preserves the covered native filter transitions and
group notifications before and after detach. For transaction-free live-sorted resets, observer
retirement now follows the WPF 10.0.13 probes: callbacks see the old list with current position -1;
detachment, nested refresh, nested addition and a throwing removal preserve the tested notification
and failure states for registered and unregistered sources. Empty live resets publish the currency
cycle, and refresh retains the old current reference when an equal replacement is found. A reset
with an active edit now cancels it before the currency transition and observer retirement; native
WPF probes and managed tests cover detachment from observer removal and nested refresh or detach
from cancellation, with and without synchronization. For ungrouped live-sorted resets during an
active add, the covered removed and surviving pending-item cases retain the old list through
callbacks, track reordered source slots, and match tested nested add, remove, replace, cancellation,
detachment and observer-order transitions. Equal but distinct source items and repeated references
have focused notification tests. Native WPF throws during final live-list clearing in one repeated
reference and nested removal case; RPF's later failure state is not yet matched. Grouped pending
resets, filtered replacements, unpositioned notifications, callbacks during
source indexing or observer attachment, and nested reset during equal-item cancellation remain
unverified or incomplete. Separate property paths, notifications after a failed retirement,
silent-source, policy-change and other callback combinations need further checks.
For ungrouped live-filter-only add transactions, the pending occurrence is unobserved while an
existing duplicate reference retains its observer. A passing commit is observed; a rejected commit
remains unobserved across covered unrelated source changes until refresh or live configuration
rebuild. WPF probes and managed tests cover callback-visible commit state, removal and currency
order, changed pending values, source-index validation and the tested duplicate cases. Silent
sources, reentrant cancellation and other transaction callback combinations remain unverified.
For ungrouped live-filter-only pending resets, the tested cleared and retained source cases preserve
WPF's observer and currency ordering, including nested additions, removals, replacements and
detachment. Filtered-out observations survive the reset without rooting either the item or view;
the tested returning item reuses its observation. WPF cleans abandoned weak subscriptions after
dispatcher processing, while RPF currently removes them on the next item notification. Other
pending-reset combinations, including moves and repeated references, remain incomplete or unverified.
A separate WPF base `CollectionView` probe that detached before
replaying a queued addition terminated the probe process through an internal invariant; equivalent
base-view behavior has not been matched.
On the same Fedora folder-dialog smoke snapshot, this change removed the representative
`TypeDescriptor.GetReflectionType` diagnostic, reducing strict analysis-error lines from 361 to 360;
the Native AOT publish still failed.

For untyped collection views, representative-item property metadata now uses registered instance
descriptors when reflection fallback is disabled; representative runtime types need registration or
registered-type descriptors. Managed Windows and Linux tests cover late type
and instance providers and their removal in both discovery modes. Registered-only generic item-type
inference uses preserved interface metadata; full collection-view Native AOT support remains incomplete.
Typed collection views now use registered type descriptors in registered-only mode, preserving current
type providers without consulting an instance provider. The additive `RuntimeTypeRegistry.GetPropertiesForType`
also accepts direct .NET type registrations. Windows and Linux managed tests cover empty and populated
typed lists; focused strict Linux Native AOT tests cover type-provider changes and direct registration.
Custom runtime-type property discovery retains the exact `Type` and performs a fresh read each time.
With reflection fallback disabled, an exactly registered CLR type uses its preserved properties;
applications can instead register an uncached reader for the exact custom `Type` object through the
additive `RuntimeTypeRegistry.RegisterCustomTypeProperties` API. That reader must preserve its type's
metadata, order and failures and retain the metadata required by trimming; it is called by the additive
`GetCustomTypeProperties` API. The reader is ignored when reflection fallback is enabled. Unregistered
custom types cannot be discovered in registered-only mode. The collection-view generator registers
directly constructed sources passed to `ListCollectionView` and ordinary direct list inputs to
`CollectionViewSource.GetDefaultView`, `CollectionViewSource.Source`, `ItemsControl.ItemsSource`, `Binding.Source` and framework
`DataContext` properties. It can follow identity-preserving local initializers and aliases in ordinary blocks
when no later writes, captures or by-reference escapes are found; it does not prove collection contents are immutable. It also registers
all potentially matching generic item constructor types and directly constructed initializer items when their types can be determined. It
preserves runtime interface ordering and handles boxed nullable and numeric initializer conversions.
Other local flows, factories, `IListSource` substitutions, existing views, later insertions, unnameable types and custom type
providers may require explicit registration; item-property metadata uses separate registrations. Windows and Linux managed tests and a
source-linked strict Linux Native AOT fixture cover selected cases; the fixture uses a view stub and does
not prove end-to-end Native AOT collection views. Full collection-view Native AOT support remains incomplete.
On the same clean `cbbfcbb3c` Fedora source snapshot, a strict folder-dialog Native AOT publish
reported 365 analysis-error lines before this change and 364 after it; the instance-property
lookup's `IL2026` was absent afterward. Both publishes failed and produced no verified executable.
Adding the registered type-descriptor lookup to that same snapshot reduced the count to 362 and
removed the generic item-type `IL2026` and `IL2072` diagnostics; the publish still failed.
With the custom-type registration path applied, the same strict publish reported 361 analysis-error
lines and no longer reported the custom-type property lookup diagnostic. The full publish still failed.

The Cocoa folder tree passes snapshot cancellation through its platform directory reader,
so an abandoned scan can stop between filesystem operations. An individual blocked operating
system call and native macOS panel behavior remain outside that guarantee. Periodic tree
refreshes use separate worker slots from user-requested folder loads, including across dialogs.
The shared folder snapshot scheduler also requests cancellation when an in-progress snapshot is
invalidated, while reads that have not started use the latest visibility settings and remain current.
Cancellation is cooperative and cannot interrupt an operating-system call already in progress. GTK
tree synchronization and refresh passed on X11 and headless Weston; real Wayland keyboard input was not tested.

GTK root-tree synchronization also preserves its enclosing guard during nested selection signals,
preventing those programmatic changes from requesting navigation. A focused native regression passes
on X11 and headless Weston Wayland.

Cancelled GTK and Cocoa startup history reads skip failed-write recovery reconciliation when cancellation
is observed before the store reconciles the disk sample. An already-running read is not interrupted,
and cancellation after the reconciliation check does not roll back an earlier change. Three shared
history cancellation cases pass in the isolated strict Linux Native AOT folder-link fixture. GTK startup
and accepted-history scenarios pass on X11 and headless Weston; native Cocoa remains unverified.
GTK startup probes with no initial folder, default folder, or client identity complete without
entering the bounded worker queue, so occupied workers cannot delay that no-work result. Filesystem
and client-history probes still use the queue and can wait behind blocked operations.
GTK root-tree acceptance waits for the requested folder's native navigation and validates the
target on a worker. A newer edit, tree request, or observed selection cancels the deferred response;
an invalid target or an unreported navigation does not automatically accept the previous folder.
A wait without a native completion is discarded after ten seconds and the visible tree is
resynchronized. Immediate acceptance, failed-target recovery, and edits made during navigation
were tested with GTK on X11; the new behavior has not been verified on Wayland. X11 tests also
cover immediate tree acceptance with one or multiple preceding-folder children selected, and
controlled delayed-selection notifications before and after the folder callback. GTK cannot
distinguish a repeated unchanged selection notification from deliberate reselection of the same
still-selected row; a clear or a different selection remains a new choice. Full navigation and
native platform parity remain incomplete.

Common-dialog thread-affinity and noninteractive diagnostics use the WPF 10.0.13 neutral and
13 satellite resource translations. A Windows WPF probe confirmed wrong-thread messages in
English, French, German and Japanese; the noninteractive guard uses a synthetic portable test
because the Windows host denied creation of a noninteractive window station.
An isolated strict Linux Native AOT fixture exercises neutral and localized resource lookup;
it does not establish Native AOT support for the full dialog.

The Windows folder picker now accepts an existing COM apartment when STA initialization reports a changed mode, and
balances COM only when its own initialization succeeds. A WPF 10.0.13 probe reached configuration on an MTA; Windows
tests cover apartment initialization and the balance decision. An isolated Windows TUnit child also reaches the real
pre-display configuration path on an MTA and retains the caller's apartment after a controlled exception; actual MTA modal
presentation and callbacks remain unverified. On one Windows host, separate RPF and WPF 10.0.13 MTA probes each reached
custom-place configuration but showed no visible picker or dispatcher timer tick within 30 seconds. This observation does
not establish the Shell's behavior on other hosts or identify where either call waited.

XAML schema lookup searches all mapped CLR namespaces for an exact type name before trying the `Extension` suffix, and
does not apply that suffix fallback to array names. A Windows WPF 10.0.13 oracle and ordered-assembly TUnit tests cover
plain and generic names, generic arrays, missing names and constraint failures. Broader schema and Native AOT parity
remain incomplete. The `Member` and `Property` language aliases resolve only without generic arguments, as observed
in WPF 10.0.13; managed tests cover generic and array lookups.
Schema lookup can opt into registered CLR namespace manifests and constructed generic and array identities through the
separate `RPF.XamlSchemaReflectionFallbackEnabled` and `RPF.XamlSchemaDynamicCodeFallbackEnabled` switches, both true by
default. `RPF.XamlSchemaTypeRegistry.RegisterNamespace` requires a complete immutable manifest for each searched assembly
namespace, including forwarded types and names that shadow later mappings; omitted types are treated as absent.
`RPF.XamlSchemaTypeRegistration<T>.Register()` registers a closed type, its nested generic arguments and intermediate
array shapes. Nongeneric array names use a directly manifested array identity or the registered shapes when dynamic
construction is disabled; the `Register(Type)` overload accepts a supplied rank-one non-vector identity. Creating such a
type dynamically is a separate Native AOT limitation. Missing manifests or constructed identities throw in registered-only
mode, which can differ from WPF's generic constraint errors. When dynamic fallback is disabled at module initialization,
the runtime registration generator discovers closed generic and array identities directly named by `typeof`, including
identity casts to `System.Type`, in calls to
the framework `XamlSchemaContext.GetXamlType(Type)` overload, including overrides and conditional calls, and in the two
Type-based `XamlType` constructors and direct base initializers. Indirect types, runtime XAML and lookups before
initialization still require explicit registration; changing the switch later does not backfill generated entries.
Namespace manifests remain explicit and must be complete. The ArrayExtension allocation
registry is separate. Focused managed Windows
and Linux tests cover ordered mappings and registered type identities, including forwarded types. A source-project fixture
also exercises registered lookup under strict Linux Native AOT; runtime-loaded forwarding and runtime switch changes are
tested only on managed runtimes. On the same Fedora integrated source snapshot, setting both schema switches to false
at publish time removed seven schema analysis-error lines from the strict folder-dialog smoke build (359 to 352); the
publish still failed, and complete namespace manifests and runtime behavior for that application are not established.
On a subsequent comparison on that integrated snapshot with later schema generator changes overlaid, additionally
disabling the XamlValueConverter reflection fallback removed its constructor `IL2072` line (352 to 351), while instead
disabling value serializer reflection removed two discovery `IL2026` lines but raised the count to 447, including 73
`IL2111` lines attributed to a generated serializer initializer. All publishes failed; registration completeness and
runtime behavior remain unverified. The [smoke fixture notes](../validation/FileDialogs/AotSmoke/README.md) describe
the configurations.
Broader schema and application AOT behavior remain incomplete.

`XamlValueConverter<T>` supports opt-in registered constructor metadata through `XamlValueConverterRegistry`. The separate
`RPF.XamlValueConverterReflectionFallbackEnabled` switch defaults to true. When disabled at module initialization, the
generator registers converter types directly named with `typeof` in descriptor constructors and base initializers; indirect
or cast type expressions, dynamically bound calls, unnameable types, runtime XAML and use before the generated initializer
may require explicit registration. Enabling registered-only mode after module initialization does not backfill generated registrations. Enum
conversion retains its target-type special case. Managed tests cover selected construction and failure paths. The
source-project descriptor fixture passes seven selected tests under strict Linux Native AOT, including enum conversion and
reentrant type lookup. The public `XamlType.UnderlyingType` getter no longer promises metadata preservation that its
constructors and virtual lookup cannot guarantee, matching WPF's unannotated getter. Reflection consumers still need
appropriate metadata. A separate strict Linux Native AOT fixture tests generated registration with a source-linked registry
and stand-in descriptor. A folder-dialog smoke publish with both array and converter reflection fallbacks disabled still
fails analysis, including schema reflection requirements; its 362 error lines are not directly comparable to the earlier
349-line snapshot because the configuration and generator had changed. Packaged System.Xaml support and complete Native
AOT behavior remain incomplete.

The default-switch strict Linux folder-dialog smoke publish at `a05a93c78` failed with 364 analysis-error lines and no
executable. Of these, 274 are `IL3050` diagnostics attributed to generated registration initialization and
`Enum.GetValues(Type)`; schema and collection-view reflection paths also remain. Managed build caches were retained, but
the smoke target forced native analysis to rerun. This count is not directly comparable to the opt-in snapshots above.

For Unix dialog owners without an input lease, fallback restoration preserves application local and current `IsEnabled`
writes that replace the fallback current value. WPF 10.0.13 and GTK X11/Wayland folder callback probes cover a direct
local disabled write; managed tests cover current writes, nesting, coercion, reentrancy, exceptions and bindings. The
fallback still changes the visible enabled state while open and cannot guarantee arbitrary host input queues.

In a Windows WPF 10.0.13 probe, selecting two alphabetically displayed folders in reverse returned them in displayed
order, and clearing a single selection retained its name. The GTK X11 and headless Wayland native tests cover those corresponding cases;
other sorting and selection transitions remain unverified.

GTK recent-item activation remains incomplete for paths whose URIs contain escapes: the GTK bookmark placeholder can
produce a corrupted argument when GIO parses the expanded command. A native Linux probe also shows that embedding the
literal URI produces a second argument when a launcher supplies the file, so that alternative is not a general fix.
Deferring the URI placeholder to GIO avoids that corruption when the launcher supplies a file, but produces no argument
when it does not. The native test harness distinguishes an absent argument from an explicitly empty one.

`ArrayExtension` has an opt-in registered element-type factory for Native AOT. It retains the normal WPF conversion
path by default; with the separate dynamic-code fallback switch disabled, each exact element type must be registered.
The generator discovers selected direct C# constructors and type assignments; indirect values and runtime XAML still need
explicit registration. Focused strict Linux Native AOT source-project fixtures cover selected arrays and failures. Arbitrary
runtime XAML, the guarded System.Xaml package and full folder-dialog Native AOT support remain incomplete.
In a temporary folder-dialog smoke configuration with the array fallback disabled, strict Linux Native AOT analysis
reported 349 error lines versus 350 in the same prior snapshot; the `ArrayExtension` diagnostic was absent. The smoke
publish still failed and did not verify array registrations or application behavior.
Repeating that opt-in analysis with generated array registrations reported the same 349 error lines; full application
Native AOT remains blocked.

The Windows folder-dialog acceptance callback now queries the callback dialog for `IOleWindow` before resolving
selection, as WPF does, and ignores `GetWindow`'s preserved HRESULT. It resolves results from the callback dialog's
`IFileOpenDialog` interface, falling back to `IFileDialog.GetResult` when that interface is unavailable, and acquires all
multi-select items before reading their parsing names. Synthetic COM tests cover these paths; uncommon Shell failure
timing and complete native dialog parity remain unverified.

The Windows callback snapshots the prior folder names after the window query and before retrieving Shell results. A
failed result read or a `FolderOk` veto restores that snapshot even if result retrieval reenters and changes `FolderName`;
an accepted selection remains published. Synthetic reentrant COM tests cover the ordering, but real Shell reentry has
not been observed.

Value serializer attribute discovery has an opt-in registration path that preserves explicitly registered value-type
metadata and serializer constructors. A focused source-project fixture passes on Windows and under strict Linux Native
AOT for selected type, string, property and changing-provider cases. Unregistered types require explicit registration;
the existing default discovery path, runtime XAML, full dialog AOT and standalone package guard remain unchanged.

With the analyzer installed, the generator registers directly attributed value types and serializers named by `typeof`
or resolvable assembly-qualified strings on genuine source serializer attributes when the serializer-specific switch is disabled at module initialization.
Direct type-based `GetSerializerFor(typeof(T))` calls also register the exact type and, for named types, statically visible
type-valued and supported string-valued serializer attributes on its base and public-interface hierarchy. Direct calls also register statically declared
converter-bearing value types, using WindowsBase lifecycle registration when available or a standalone System.Xaml typed
callback otherwise. Provider changes, retry and reentry have focused coverage. Other string-named serializers, dynamic providers,
indirect calls and runtime XAML can need separate registration. Enum serializer registrations are generated only when
dynamic code is supported; strict Native AOT enum discovery remains unsupported and reports `RPFAOT003`. The guarded
standalone System.Xaml package does not ship the analyzer. The external enum fixture verifies that a custom converter
actually round-trips a distinctive value on the dynamic-code path; the strict Native AOT path still reports the missing
registration. Broad TypeDescriptor metadata retention also roots inherited enum methods that require dynamic code, so
replacing a direct call to `Enum.GetValues` alone does not resolve the folder-dialog publish errors.

Unix folder-tree stream identity checks retry interrupted Linux and Darwin metadata reads and check cancellation between
attempts. Portable retry tests and Linux directory-identity tests cover the managed policy; injected Linux `statx`
interruptions exercise both stream and path retries in managed and strict Native AOT fixtures.
Native Darwin interruption and timing remain unverified.
Entry classification and directory iteration also retry interrupted native reads, including Darwin Finder metadata,
with cancellation between attempts. Windows and Linux portable tests cover the retry policy; Linux strict Native AOT
fault injection covers directory and link metadata, link-target and identity rechecks, and directory iteration.
Native Darwin calls and timing remain unverified.
GTK and Cocoa root and custom-place filesystem hints use the prefix before an embedded NUL, matching the string passed
to the Windows Shell for nonempty filesystem prefixes; text after the NUL is not validated as a Unix path. Windows Shell
can resolve an empty prefix as a Shell item, which the Unix filesystem-based hints still do not reproduce.

The runtime registration generator discovers direct C# `typeof(T)` assignments to the real
`StaticExtension.MemberType` property and registers exact owner metadata when reflection fallback is disabled at module
initialization. It leaves indirect values and runtime XAML to explicit registration and diagnoses unnameable references.
Generator tests and a standalone source-project Linux Native AOT fixture cover selected cases; standalone packaged
System.Xaml still lacks the analyzer and rejects trimmed and Native AOT publishing under its ownership guard.

Static extension lookup now observes the explicit type's `FullName` callback at WPF's lookup point, retaining the selected type and member if the callback mutates the extension. Windows WPF 10.0.13 probes and Windows and Linux managed tests cover callback ordering, failure and missing-member diagnostics.

Static extension lookup now follows WPF's per-type field pass followed by its per-type property pass, including inherited public properties with private getters and hiding write-only properties. A Windows WPF 10.0.13 probe and Windows and Linux tests cover selected cases. Registered-only lookup uses explicitly preserved public member metadata from the standalone System.Xaml registry; WindowsBase property registrations also populate it. A focused Linux Native AOT fixture passes for selected static and enum cases. A clean strict Linux folder-dialog publish reports 350 analysis errors, down from 354, with the four static-member reflection diagnostics removed; it still fails, and arbitrary XAML and the complete dialog remain unverified under Native AOT.

Value serializer type-converter discovery uses registered type and property descriptor APIs when reflection fallback is disabled. Custom property descriptors must implement the registered converter override to customize that path; ordinary reflection-enabled discovery retains the WPF converter override. RPF converter registrations restore a replacement provider's registration before XAML lookup; types registered directly with TypeDescriptor remain supported without an RPF registration. Registered instance lookup now registers the selected instance provider rather than only the type provider. Concurrent lookups can still call a replacement provider's registration callback simultaneously; same-thread reentry is guarded but cross-thread registration is not serialized. Windows and Linux managed tests cover registered converters, provider changes and failures, and a focused Linux Native AOT fixture covers provider registration and retry. An earlier strict Fedora folder-dialog Native AOT publish reported 354 analysis errors, down from 356 before the type-converter change; serializer attribute discovery and construction remain unverified for Native AOT.

Windows folder-dialog configuration and GTK and Cocoa folder-dialog custom-place capture check the custom-places count before enumeration, as WPF does, including for caller-provided lists. Unix capture and resolution still differ in timing from the Windows Shell.

Binding path parsing retains WPF direct steps and leading-dot property names instead of rejecting consecutive separators. A Windows WPF 10.0.13 probe and managed tests cover missing owners and a populated collection with a dot followed by a slash; other XML-specific path semantics remain incomplete.

The runtime registration generator now includes the underlying enum, converter-bearing or parseable type of a nullable field or property, including types defined in another assembly. A focused registered-only conversion fixture passes on Windows and under Linux Native AOT; the existing full-application Native AOT and enum-registration diagnostics remain unresolved.

An isolated Fedora Native AOT probe confirmed that .NET 10's `TypeDescriptor.RegisterType<TEnum>()` alone emits `IL3050` for `Enum.GetValues(Type)`. An intrinsic enum lookup avoided that diagnostic and preserved several converter and forwarding-provider cases, but did not call a custom provider's generic registration hook and failed when that hook was required. RPF retains the registration callback behavior; the probe does not establish a provider-compatible workaround for the full application.

Dependency-property registration no longer constructs an unused value-type default when metadata already supplies one. WPF 10.0.13 and RPF tests cover normal, attached and read-only registration with side-effecting and throwing struct constructors, as well as construction for unspecified defaults. Full dependency-property and Native AOT parity remain incomplete.

Dependency-property descriptors cache reset and serialization convention-method lookups independently, including missing
methods, and publish successful lookups before invocation. A failed nonpublic-method lookup is retried. Windows WPF
10.0.13 probes and managed tests cover attached-owner provider changes and missing methods. Convention selection uses
the provider-projected Boolean and DependencyObject reflection types; their shared caches survive unrelated refreshes
and reset on a dependency-object type refresh, while an existing descriptor retains its selected methods. Probes and
managed tests cover projected types, reentrant Boolean lookup and refresh. Direct descriptors now defer provider
enumeration until a delegated member is used, allowing a provider to reenter descriptor lookup; unresolved and resolved
shells follow the tested WPF refresh behavior, and a hidden property falls back to the CLR descriptor. Registered-only
property discovery uses registered provider metadata. If the provider hides the property while reflection fallback is
disabled, applications must call `RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(componentType, propertyName,
factory)` with a factory for an appropriate CLR descriptor. Factories may run repeatedly or concurrently, and replacing
one affects later unresolved wrappers. Normal mode uses WPF's reflection-based fallback. Special-method discovery and
the full descriptor pipeline remain incomplete under Native AOT. With .NET's separate
`System.ComponentModel.TypeDescriptor.RequireRegisteredTypes` switch enabled at startup, the provider registers
`DependencyObject` through its existing parent before .NET's provider refresh. Focused managed tests cover the derived
registration and a forwarding parent provider on Windows and Linux. Custom parents must forward registration; registered
extended descriptors and full strict-mode Native AOT behavior remain incomplete or unverified.

Registered-only dependency-property descriptor classification now uses explicit CLR-wrapper property metadata for
the exact target or owner `Type`. Missing metadata throws and can be registered with
`RuntimeTypeRegistry.RegisterPropertyLookup(type)` before retrying, while a registered missing wrapper is treated as
absent. The normal reflection-enabled path retains WPF's property lookup overload. Focused Windows and Linux managed
tests cover direct and foreign classification, retries and custom `Type` identity; a Linux Native AOT fixture tests
the lookup helper alone. Registered-only attached accessor discovery now enumerates the exact owner reflection type
returned by its provider. The generator retains public methods on nameable discovered dependency-property field owners,
and converter registration also retains its original type. `RegisterPublicMethodLookup` remains necessary for projected,
inaccessible, open, indirect or otherwise undiscovered owner types, including owners reached by global scans. An
owner supplied separately from its identity field may also require explicit registration. Module initializer ordering
is unspecified, so callers that discover accessors from an earlier initializer must ensure registration first.
Descriptor attributes, browsability and the complete descriptor pipeline remain incomplete under Native AOT.
Descriptor classification and attached-property caches use WPF's `Type` operator equality, including its direction
for custom projected types. Windows WPF 10.0.13 probes cover runtime types, equivalent type delegators and asymmetric
type equality; managed regression tests cover those cache identities.
Attached lookups by dependency property and by their native component descriptor now share the same public wrapper,
matching Windows WPF 10.0.13 probes in either lookup order. Type and instance refreshes replace the current wrapper;
previously retained component descriptors can be wrapped again independently and old wrappers remain usable. Tests
also cover pass-through provider changes; arbitrary custom providers and concurrent first lookup remain unverified.

Text range string formatting now obtains its current converter through the registered path when reflection fallback is
disabled. Text splitting uses registered public parameterless constructors for exact runtime types. Built-in types and
discoverable concrete source-declared or directly constructed run and span subtypes are registered without construction;
other exact custom types require `TextElementSplitTypeRegistry.Register(typeof(T))`. Open, inaccessible, alias-only,
reflection-, XAML- or plugin-supplied types may require explicit registration, and initializer ordering remains
unspecified. Reflection-enabled behavior retains the original converter and Activator paths. Focused tests cover provider
replacement, generated custom run and span splits, and a source-linked Native AOT constructor fixture; full Native AOT
text editing and enum converter registration remain incomplete.

Dependency-property registration accepts nonempty whitespace names and validates the name, owner type and property type in WPF's order. WPF 10.0.13 and RPF tests cover all four registration families, including null and empty names and simultaneous null type arguments.

An experimental generated registry for value-type defaults could not safely replace the existing constructor annotations: a consumer module initializer can register a property before the generated initializer runs, and indirect `Type` values can be validly supplied without appearing as direct `typeof` arguments. RPF retains the annotated `Activator.CreateInstance(Type)` path for those cases; strict Native AOT diagnostics rooted through the registration API remain unresolved.

The dependency-object component-model provider forwards explicit `TypeDescriptor` registrations and preserves direct dependency-property descriptors in registered property queries. When reflection fallback is enabled, registered instance queries also discover the attached descriptors in the ordinary extended view, including under .NET's strict registration switch. Windows and Linux managed tests cover type and instance queries after a provider is removed, as well as a forwarding type provider and a subsequently added instance provider. Custom providers must explicitly forward registration; the .NET provider base method is a no-op. Registered-only attached-property discovery still requires preserved owner and target metadata and is not implemented; other custom provider combinations and the full Native AOT folder-dialog publish remain incomplete or unverified.

The internal dependency-property descriptor adapter now matches the .NET trim annotations on its converter, child-property and editor overrides. The public WPF descriptor retains WPF 10.0.13's unannotated override metadata, with narrowly scoped `IL2046` suppressions for that contract; these suppressions do not make those operations trim-safe. A clean Fedora strict folder-dialog publish before the change reported 382 analysis errors, including six `IL2046` errors; the subsequent publish reported 376 and no `IL2046`, but still failed and did not establish Native AOT support.

Collection-view sort and grouping property paths now use registered instance property descriptors when reflection fallback is disabled, retaining current type and instance providers. Framework-created group nodes are registered at lookup time, and application item and nested property types must be registered or provide registered-type descriptors. `PropertyGroupDescription` still turns noncritical property lookup failures into its unset result; its non-list indexer path remains reflection-dependent. Managed tests exercise nested item sorting, grouping and sorted insertion, and a focused Native AOT fixture checks descriptor providers; full collection-view Native AOT behavior remains unverified. An exploratory Fedora strict folder smoke publish on an older source snapshot with these files applied still failed on other analysis errors and did not report the changed property lookup methods; a clean current-source publish remains necessary.

Owner-qualified property-path conversion resolves registered dependency-property names before CLR properties, including fieldless, added-owner and inherited identities; unrelated public identifier fields are not used as registrations. Registered-only CLR fallback uses preserved public-property metadata, and each visited owner needs an initializer registration, including ordinary CLR owners. Conversion uses the WPF singleton placeholder for single and overloaded indexed CLR properties, including its observable reflection and standalone binding behavior; Windows WPF 10.0.13 and RPF tests cover representative cases. Binding supports CLR default and named indexers, IList and arrays, invariant argument matching, typed path parameters, two-way writes, Item[] notifications, and collection-view currency, and retains original converter arguments and drill policy when public path normalization changes their text. WPF 10.0.13, Windows and Linux tests cover selected cases. DataRowView indexers convert matching string names and ordinals to column or relation descriptors, preserving the selected property name in shared paths and supporting named notifications and two-way writes. Reflection-enabled lookup retains instance providers; registered-only lookup uses the DataView schema and does not preserve custom TypeDescriptor providers. Dynamic indexer fallback now uses rank-specific DLR call sites after CLR and IList lookup on runtimes supporting dynamic code. Typed keys work with registered-only metadata; untyped keys can fail in that mode if the object converter was cached before registration, because .NET does not register an already-cached object descriptor. Arbitrary dynamic providers remain unavailable under Native AOT. Dynamic getter and setter failures now retain WPF invocation wrappers, including critical exceptions. For the tested visual OneWay and TwoWay bindings, critical initial getter failures retain the active expression and source subscriptions, silently expose the target metadata default, retain binding-group membership, and cache recovery reads until target invalidation; tests cover dynamic indexers, notifying CLR properties, typed fallbacks and selected target-edit reentrancy. Explicit null fallback on a nonnullable target retains the getter failure and defers its null-reference failure until invalidation. In the tested visual paths, fallback conversion is deferred to invalidation and preserves WPF notification and expression-identity behavior for nested target edits, invalidations, binding replacement, and converter failures. For covered visual CLR leaf paths, RPF prepares and caches direction-aware default converters before the getter, retaining the binding if converter setup fails. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected cases. The default list-source converter selects IListSource before general interface conversion, retrieves its list, and returns null for reverse conversion; selected managed cases are covered on Windows and Linux. For covered visual whole-source bindings with empty or dot paths, converter selection uses the root runtime type and is retained across null contexts, source changes and setup failure; explicit target-null values are applied before default conversion. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected replacement and reentrant cases. For covered object-declared source and target paths, the default converter lazily uses the non-object type converter without capability queries, passes compatible values through and retains the converter per dispatcher. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected conversions, failures and reverse exception validation. For covered selected default source, target and object converters, the binding supplies a reusable descriptor context with target base-URI access and isolated nested conversions; Windows WPF 10.0.13 probes and Windows and Linux tests cover selected forward, reverse, failure and reentrant cases. For covered visual bindings, incompatible results from an application converter trigger WPF-style declared-type then runtime-type converter selection, with target URI context and shared forward/reverse caching. Tests cover setup failure, reentrant detachment, formatting and selected nullable CLR and DataRowView updates. Windows WPF 10.0.13 probes and Windows and Linux tests cover selected cases. Covered binding transfers recognize SQL-null values, map reverse updates to the declared SQL null or nullable DataRowView column, and apply target-null replacements before formatting and raw source validation. Built-in SQL nulls use direct Native AOT-compatible C#; custom INullable types require registered public-field and public-property metadata when reflection fallback is disabled. Windows WPF 10.0.13 probes, Windows and Linux tests, and a focused Linux Native AOT helper fixture cover selected cases. Covered ordinary and priority bindings convert and cache target-null replacements per expression before source activation, using the target converter with invariant culture; reverse proposals compare against the converted value. Windows WPF 10.0.13 probes and managed tests cover selected conversions and reentrant updates. Covered MultiBinding parent and child replacements are converted separately against the target property before their source activation, reused on later transfers, and normalized before reverse conversion; SQL and DataRowView child nulls use the source null representation. Windows WPF 10.0.13 probes and managed tests cover selected cases. Compiled bindings, additional MultiBinding lifecycle, validation, reentrancy and failure paths, other SQL and DataRowView cases, dynamic fallback conversions and other converter-context paths remain incomplete or unverified. Other direct-source, explicit-converter, object-typed, nonvisual, priority and additional reentrant converter-setup paths remain incomplete or unverified. OneWayToSource now skips the initial leaf getter, writes the activation fallback or metadata default, supports explicit target refresh, and handles current-item changes and nonvisual targets in the covered cases. Windows WPF 10.0.13 probes and managed tests cover selected path, priority, reentrant target and currency behavior. Clearing a source-only TextBox binding in its initial setter leaves the expression detached and the target at its metadata default. For the covered visual OneWayToSource case, a critical initial source setter failure retains the active binding and silently exposes the metadata default; UpdateTarget caches a source read, and InvalidateProperty publishes the cache without writing it back to the source. Tests cover clearing, recovery, and reentrant target edits. WPF uses direct setter exception propagation for ordinary non-notifying named CLR properties and reflection wrappers for notifying sources and explicit PropertyInfo paths; RPF matches these covered cases. Nonvisual and template failure paths, priority and additional getter and setter reentrancy cases remain incomplete or unverified. Other DataRowView and dynamic indexer edge cases, multidimensional-array failure details, mutable parameter and reentrancy edge cases, and complete binding indexer parity remain incomplete or unverified. Context-free property-path lookup searches loaded presentation namespace mappings in order, including application mappings, and checks exact names before extension-suffixed names. Registered-only lookup uses assembly-scoped, case-sensitive retained runtime names, with separate owner, property and converter registrations still required. Generated registrations cover closed types and delegates in mapped namespaces when their assembly initializer runs; full type-name syntax and converter Native AOT support remain incomplete. A focused Linux Native AOT fixture exercises the name index and namespace resolver, not the complete property-path or binding pipeline.

Binding's current-item decision and named CLR property resolution use `RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))` in registered-only mode, keeping CLR lookup separate from instance and type descriptors. Converter registration also registers this metadata. Registered-only non-collection sources bypass the currency probe. Collection, view, binding source, target and nested-owner runtime types that are not discovered need explicit registration; otherwise lookup reports a registration error. Normal reflection fallback remains available. Managed binding tests and a focused Native AOT metadata fixture cover selected paths; full binding Native AOT behavior remains unverified. A strict Fedora folder-dialog publish on a clean snapshot based on `77307015f` emitted 352 trim or AOT analysis error lines versus 353 before these changes, and no longer reported `ResolveNamedProperty`. A clean strict publish at `8644b5c33` also failed with 352 analysis-error lines; it did not reach named-target binding lookup.

The runtime registration generator discovers types directly constructed for C# `Binding.Source` and framework `DataContext` assignments, their declared generic collection or array element types, directly constructed initializer items where the conversion preserves identity, and directly constructed receivers of RPF named-target binding calls and direct constructions in local-variable initializers used as those receivers. Nullable values register their boxed underlying type. It checks that each generated global type name resolves to the intended runtime type and reports inaccessible, shadowed or unnameable constructions instead of emitting invalid code or registering a different type. Owner and converter registrations similarly check their generated-file type identity, normalize `dynamic`, and diagnose unnameable aliases or collisions at a consumer declaration; extern-only types still need explicit registration. Values supplied indirectly, XAML sources, collection-view normalization, binding targets not directly constructed at a named-binding call or its local initializer, values assigned after local initialization, runtime-derived or intermediate types and collections that transform inserted values still require discovery or explicit registration. Registered-only named-target and nonvisual dependency-property lookup use preserved public properties and static fields, including inherited fields. Generator tests and a focused Linux Native AOT fixture cover selected registration paths; they do not prove full binding or framework Native AOT support. A Fedora strict folder-smoke publish still failed with 351 analysis-error lines, down from 352 in the earlier baseline, and no longer reported the dependency-property field lookup.

The generator treats `dynamic` as its public `object` runtime identity when determining whether a constructed collection can expose non-public dictionary add methods. This avoids registering an unrelated key converter for a publicly visible collection while retaining that discovery for non-public constructed types; Windows and Linux generator tests cover the distinction.

Selection and display member-path CLR lookup uses the registered public-property metadata in registered-only mode, while retaining RPF's existing dictionary and CLR lookup behavior. Each runtime type encountered on a CLR path must be registered; the full WPF binding property-path semantics and automatic registration of arbitrary item types remain incomplete.

A clean Fedora Native AOT folder-smoke publish at `161e182d5` failed with 353 emitted trim and AOT error lines. An incremental retry produced an executable without repeating those diagnostics, and that executable passed the isolated GTK veto-and-accept smoke test; the clean-build failure and unverified paths remain. This baseline predates the dynamic visibility correction.

The strict folder-smoke fixture now invalidates its generated native object before each strict AOT compilation, so a failed analysis cannot be skipped by an incremental retry. Two consecutive Fedora publishes with this safeguard reran analysis and failed with the same 353 error lines; the safeguard does not address those errors or remove old published executables.

With .NET's `System.ComponentModel.TypeDescriptor.RequireRegisteredTypes` switch enabled, RPF's previous type-level provider check caused ordinary registered instance-property lookup to fail. Instance-based provider checks avoid that initial failure in the focused test and the managed collection-view test. On Windows .NET 10.0.13 and Linux Native AOT .NET 10.0.14, adding and removing a type provider can still cause the framework's registered instance-property API to throw from its extended descriptor; grouping can turn that failure into an unset key. In the [.NET 10 delegating provider](https://github.com/dotnet/runtime/blob/v10.0.13/src/libraries/System.ComponentModel.TypeConverter/src/System/ComponentModel/DelegatingTypeDescriptionProvider.cs), registered extended-descriptor lookup is not forwarded to the underlying provider. The full provider replacement scenario therefore remains unverified in strict mode, and no type-only fallback is used to bypass instance or extender behavior.

The XAML writer distinguishes binding markup from other extensions that set their own target. WPF 10.0.13 reassigns an extension's returned raw value and rejects a returned installed binding expression, while direct binding markup remains live; the RPF writer follows those observed cases. Its binding identity check uses a typed contract on registered-only paths, but dependency-property resolution and other XAML reflection still prevent a complete Native AOT claim.

Dictionary-key conversion now uses WPF's registered converter lookup when reflection fallback is disabled, retaining current type providers and invariant culture. Standalone System.Xaml schemas use .NET's registered `TypeDescriptor` lookup in that mode. The registration generator discovers eligible key types in reachable generic dictionary declarations, inherited dictionary interfaces, and enumerable custom Add methods; dynamically supplied or otherwise undiscovered types still require explicit registration. Discovery follows collection precedence for single generic dictionary interfaces and collection-only types, avoiding unrelated Add overload registrations; ambiguous dictionary shapes may still register extra candidates. Standalone provider registration and full writer Native AOT behavior remain incomplete or unverified. Windows and Linux managed writer tests and a focused Linux Native AOT converter fixture pass; the full folder-dialog publish still fails.

A Windows WPF 10.0.13 probe and the RPF Shell test both showed a sharing-violation alert before `FolderOk` for an exclusively opened folder with `ValidateNames` true or false. This observation is limited to the tested directory-handle conflict; Unix access-denial and other validation behavior remain unverified.

When `FolderOk` throws, WPF 10.0.13's COM sink returns success, the native picker completes, and the previously exposed folder names are restored. RPF follows this observed result on its Windows and Unix folder-dialog paths; WPF history side effects and native Cocoa behavior remain unverified.

Cocoa's supplemental root tree filters Darwin `UF_HIDDEN` and Finder `kIsInvisible` metadata when hidden items are disabled, using the entry's own flags for symbolic links and descriptor-relative metadata when available. It reads the panel's reported hidden-file setting when the root is attached and refreshes loaded folders when that setting changes, rejecting snapshots taken under the previous setting. Unsupported Finder attributes are treated as absent; the path-based fallback remains subject to replacement races. Portable tests, including Finder parsing and simulated metadata races in a Linux Native AOT fixture, and macOS cross-compilation pass, but native macOS visibility changes and full hidden-item parity remain unverified.

Cocoa owned item dialogs now use a nesting-aware native user-close guard and managed input-suppression lease without changing the owner's managed enabled state. Ownerless folder panels and validation alerts request an AppKit modal abort on dispatcher shutdown, waiting until the target is current if a nested modal is active. A panel work slice skips accessory updates if its dispatcher shuts down during that slice. The linked modal pump passes focused strict Linux Native AOT tests with simulated modal state; this does not test AppKit or the complete dialog. AppKit's `windowShouldClose` does not guard programmatic `close` or necessarily application termination; native macOS behavior, other native input, and ownerless modality remain unverified.

The RPF-specific `PresentationRuntime.PumpNativeModalDispatcher` also has a cancellation-token overload, used by
Cocoa modal panels and validation alerts to stop starting dispatcher operations after owner closure. Windows and Linux
dispatcher tests cover cancellation before and during a slice and subsequent execution of queued work; the macOS
platform target cross-compiles, but native modal timing remains unverified.

An additional RPF-specific checkpoint overload checks captured native callback failures before each dispatcher
operation in the ownerless Cocoa panel. Windows and Linux managed tests cover interruption, modal abort and later
execution of queued work; macOS platform targets cross-compile, but AppKit behavior and full dialog Native AOT
remain unverified.
The Cocoa places callback guard also preserves the first captured exception if a nested callback fails and its
outer callback subsequently throws. Windows and Linux managed tests cover this reentrant guard behavior; native
AppKit callback reentrancy remains unverified.

Cocoa sheet admission and startup waits now also reject a dispatcher whose shutdown notification is in progress,
using the RPF-specific `PresentationRuntime.IsDispatcherStopping` state. A started sheet is hidden once even when
native startup completes synchronously and then fails; incomplete sheets are cancelled before hiding. Windows and
Linux managed tests cover shutdown-handler reentry, cancellation and synchronous completion, while focused Linux
Native AOT tests cover the cleanup state. Native AppKit startup and cleanup remain unverified.

Cocoa sheet work now checks completion, owner closure and dispatcher shutdown between managed and native pump calls,
and before accessory delivery; captured callback failures are checked at each boundary. Windows managed and Linux strict
Native AOT tests exercise these transitions, and the macOS platform target cross-compiles. A thread-local scope also
checks sheet completion, owner closure, shutdown and callback failures before each native event, including drains
entered indirectly through application window polling. Nested dialog scopes temporarily replace and then restore the
outer condition. The guard applies at the event and dispatcher-frame depth where it was installed, allowing an
independent nested loop to process events before the outer drain resumes. The RPF-specific
`PresentationRuntime.DispatcherFrameDepth` exposes that nesting to native hosts. Portable tests cover stopping within
a simulated event batch, nested loops and scope restoration; native AppKit event ordering and an event already being
dispatched remain unverified.

Cocoa processes at most 64 queued AppKit events per pump call so continuous native input cannot by itself prevent a return to managed dialog checks. Individual event handlers can still take arbitrarily long, and event ordering, input floods, popup modality and modifier-state reconciliation require native macOS verification.

Cocoa's per-window modifier tracking currently toggles the remembered key on each `flagsChanged` event. A transition delivered to a dialog or another window can leave that state stale; managed keyboard modifiers can also remain stale across deactivation. A fix needs ordered focus-boundary reconciliation for individual left and right keys and native macOS tests. Sampling current key state for each queued event can instead misclassify rapid transitions because the current state may already have advanced.

GTK recent-folder registration starts at most one background process-identity read at a time while choosers open, retries an unsuccessful read on a later chooser, bounds the proc snapshot to 64 KiB, and recognizes conservative apphost, Native AOT and `dotnet` launch forms. A relative assembly operand with matching lexical suffix is replaced by the runtime-reported absolute entry path, relying on the expected host and unchanged process arguments; symlink identity cannot be established from that evidence alone. When available, the registered command quotes the executable and host arguments and excludes ordinary application arguments. A Native AOT executable launched with a clean relative entry matching the process path is recorded by its absolute process path; this relies on unchanged native and managed arguments and lexical matching, which cannot prove symlink identity; replay also changes the original argument zero to the absolute process path. Unknown hosts, ambiguous or changed arguments, unavailable proc data, or discovery still pending at the bounded acceptance deadline use a quoted program-name fallback; host switches with relative paths are not reconstructed. GTK bookmark attributes normalize tabs and line breaks, so unrepresentable command or application names are rejected before registration: an unsafe prepared prefix uses the fallback, and if the necessary fallback or application name is also unsafe no recent entry is written. Valid Unicode remains supported. The GTK bookmark and GIO stages treat percent signs separately, so the encoded launch command can expose doubled percent signs to direct bookmark-command consumers. A Linux Native AOT GTK/GIO test confirms that the production `%u` command corrupts a percent-encoded folder URI; the activation contract described below remains unresolved.

Isolated Linux X11 chooser tests verify the recorded absolute assembly path after a working-directory change for both `dotnet` and `dotnet exec`, with the original relative operand checked from proc and test-runner arguments excluded. One earlier parallel Xvfb run terminated with a segmentation fault; isolated retries passed, and the cause of that crash is unconfirmed. Fedora's `xvfb-run -a` scans display locks nonatomically, so these checks are run sequentially; its atomic display mode failed to start in this WSL environment.

An isolated GTK/GIO launch harness exercises these two stages and the command builder using a private bookmark file and a test-owned executable. Native tests cover literal percent and quoted arguments, and demonstrate that deferring the URI placeholder to GIO preserves an encoded local path when the launcher supplies a `GFile`. A launch without a supplied file has different behavior. A separate isolated chooser test reads RPF's persisted command; launching that real process from the recorded item and complete parity for both consumers remain unverified.

Isolated GTK X11 and headless Wayland tests also select a folder already present in the recent database with
`AddToRecent` disabled and with `FolderOk` vetoed. Its persisted bookmark, including application
metadata, remains unchanged in both cases. Other native input routes and concurrent external
history updates remain unverified.

In isolated GTK X11 and headless Wayland tests, emitting row activation on the chooser's file
list navigates into a child without closing the dialog or raising `FolderOk`; Select then accepts
that child once. Physical keyboard and pointer input, navigation history and native WPF behavior
for this path remain unverified.

GTK's supplemental root tree reads literal names from each directory's `.hidden` file when hidden items are disabled, watches policy changes, and periodically rechecks directories with a policy, including a dangling symlink discovered after an unsuccessful open, to catch changes to external targets. The tree can refresh sooner than GTK's native chooser, whose list retained its previous contents after an in-place policy edit in Linux X11 and Wayland tests. The Linux reader classifies an `O_PATH` descriptor before reopening a regular file through procfs; it assumes the process descriptor directory is trusted. When procfs is unavailable, it falls back to a pathname open, rejects a changed device/inode before reading, and declines the read when identity cannot be verified. The pathname open can still race replacement and invoke a special device before the type is rechecked. Reads of regular filesystem objects can still block. It uses `fstat` as a fallback when `statx` is unavailable on x64 and Arm64; other architectures require `statx`. Best-effort enumeration after a failed strict snapshot does not apply the policy. Full GTK hidden-item parity remains incomplete.

The GTK root tree also periodically rescans loaded directories without visible links, covering changes that filesystem watchers can miss, such as remote updates on network filesystems. It queues a bounded number per event-pump tick through the existing watch and identity checks. Linux X11 and headless Weston Wayland tests change an injected snapshot without a watcher event and observe the refreshed tree. An X11 test also observes server-side directory creation and deletion on a loopback SSHFS mount; on the pre-refresh implementation it stalled after creation. Blocked workers can delay refresh, and other network filesystems and remote hosts remain unverified.

GTK snapshot enumeration and watch preparation use separate bounded foreground and periodic lanes. Queued periodic work can be promoted, and an already-running snapshot remains exclusive for its path within that dialog. A running periodic watch check can be superseded when its installed watcher has a previously accepted stable identity bracket; the watcher and unrelated descendant watches stay active. Unconfirmed watch checks still have to finish before dependent foreground scans, and two blocked workers can exhaust either lane. Successful watch preparation no longer cancels a pending foreground snapshot retry. Windows and Linux scheduler tests cover saturation, promotion, watch continuity, stale results and cancellation; native X11 and headless Weston Wayland tests exercise foreground expansion during periodic work and watch-versus-snapshot retry ordering. Periodic rebinds on filesystems without identity support retain background priority, while foreground requests survive watch retirement; native X11 and headless Weston tests exercise the fallback, parent-watch recovery and replacement deduplication for an in-flight foreground read. Real stalled network filesystems and full Native AOT behavior have not been tested.

GTK file and folder dialogs now hide the accepted chooser and persist client history on bounded workers while pumping the dispatcher. Writes for the same client retain acceptance order, including across nested file and folder dialogs; owner closure abandons the wait, and an already-running write can still complete afterward. A successful outer completion restores its post-callback selection after a nested use of the same dialog instance. Managed tests cover result finalization and the shared queue; isolated Linux X11 and headless Weston tests exercise blocked writes, nested choosers and owner closure, and the broader X11 dialog suite passes. Two blocked writers can still delay other commits, GTK recent-item calls remain on the UI thread, and native WPF history timing and full Native AOT behavior remain unverified.

Cocoa uses the same successful-selection completion rule around its accepted-history wait. The additive RPF host bridge `PresentationRuntime.CompleteFolderDialogSelection` captures the post-callback selection and restores it only after a successful commit, allowing a nested use of the same dialog to return its own result. Portable tests cover multi-selection ordering, a committed owner close, failures and custom-service behavior; custom folder-dialog services opt in explicitly. Native macOS reentrancy and full Native AOT behavior remain unverified.

GTK recent-folder registration uses the prepared launch prefix when available and otherwise quotes the GLib program-name fallback; a fallback that is not executable through `PATH` can still produce an unusable command. It waits for pending identity within the bounded modal loop and registers once before returning, avoiding a later rewrite that would change the application's registration count reported by [GTK](https://docs.gtk.org/gtk3/method.RecentInfo.get_application_info.html). Fedora GTK 3.24.52 and GIO 2.90.1 probes using `gtk_recent_info_create_app_info` observed corrupted percent-encoded URI arguments, malformed commands for a URI containing an apostrophe, and, when a URI list was supplied, an additional decoded argument. A per-folder command with its executable and concrete URI quoted and percent signs escaped for both expansion stages launched correctly in one GIO probe, but exposed doubled percent signs through `gtk_recent_info_get_application_info`. These probes do not establish how every desktop recent-items interface activates entries. A complete fix needs an application activation contract and must account for the different placeholder expansion performed by bookmark and GIO consumers.

GTK folder acceptance captures chooser state on its owner thread and performs selected-path checks and link resolution on a dedicated bounded worker queue while the modal loop remains responsive. Queued work is cancelled on disposal, a dequeued read checks disposal before path capture, and results are discarded when the chooser state changes; two permanently blocked workers can still delay later acceptance. The acceptance worker has focused Linux Native AOT test coverage. Native X11 and KWin Wayland tests cover cancellation, edits, navigation and repeated submission while workers are occupied, plus a queued higher-priority Cancel and a repeating idle source when a result becomes ready. Completion uses a GLib idle source, so continuously ready higher-priority sources can delay it, and a real stalled filesystem has not been tested. Cocoa captures its panel selection and detached entry state after the native panel ends, validates paths and resolves links on two bounded workers while pumping dispatcher and AppKit events, and retries when the captured native or managed state changes. Queued work is removed on closure, and running work checks cancellation between filesystem calls; two stalled workers can delay later validation, in-flight calls cannot be interrupted, and native Cocoa timing and modality remain unverified. Cocoa also invokes `FolderOk` after ordering out its panel, so a veto reopens it instead of leaving the native modal session active. [AppKit's URL validation delegate](https://developer.apple.com/documentation/appkit/nsopensavepaneldelegate/panel%28_%3Avalidate%3A%29) is called once per selected item, so preserving one complete-selection callback and the custom name entry requires further design and native macOS verification.

GTK acceptance treats missing-path and non-directory errors from selected-link resolution as an invalid selection
when the path changes after the existence check; other I/O failures still propagate. Focused Windows managed and
Linux Native AOT tests cover the worker, including a removed Unix link target. Native chooser recovery after that
specific race and the equivalent Windows Shell race remain unverified.
When dereferencing is enabled, the GTK acceptance worker also rechecks resolved directories: a link removed after
the first existence check can otherwise be returned unchanged by the resolver. A Linux Native AOT test removes
the link at that boundary. The later check narrows the race but cannot make filesystem validation atomic.
Isolated Linux X11 and headless Weston Wayland chooser tests also dismiss a missing-path error and successfully
submit a valid folder, observing no `FolderOk` before the alert and exactly one on retry. They exercise the shared
invalid-selection recovery path, not the link-disappearance race itself.

WPF 10.0.13 resolves the default directory, initial directory and custom places in `PrepareDialog` before calling
the native dialog's `Show`; see the [pinned WPF source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/CommonItemDialog.cs).
GTK validates the current folder name after initial hints and root preparation and before custom places, retaining reentrant entry edits; Windows Shell behavior for malformed UTF-16 is not established; GTK starts custom-place preparation only after successful initial hints and stops between custom-place collection callbacks when the dialog closes or dispatcher shutdown begins, and skips folder startup when opened during shutdown even if an initial hint is blocked; GTK nested waits also stop before completion callbacks during shutdown admission, verified on X11 and headless Wayland; the root probe now completes between initial hints and custom places while a cancellable chooser pumps the dispatcher, GTK resolves and installs each place before advancing its owner-thread enumerator; Cocoa likewise resolves each descriptor before advancing its owner-thread enumerator, and portable tests verify that owner closure abandons a blocked lookup without advancing; its native places accessory is created afterward; GTK and Cocoa now resolve default and initial hints in that order, while retaining initial, remembered and default
selection precedence. Portable Windows and Linux tests and a focused Linux Native AOT fixture cover preparation,
failure ordering and cancellation; native GTK X11 and headless Wayland tests confirm that a valid initial folder wins
over a valid default. Shell-specific path error mapping remains different. GTK presents a
cancellation-only chooser while its worker waits. Allowing selection before a blocked probe completes would change
the WPF preparation ordering and needs a compatibility design covering stale navigation and late failures.

GTK's typed-name resolver now checks for disposal between names and between its two Unix parent-path lookups; link resolution also checks between inspection and target lookup. A lookup already blocked in the filesystem cannot be interrupted, and disposal can race the next check.

GTK acceptance completion rechecks the entry revision after reading native state and leaves a replacement probe installed by a nested response untouched. Initial acceptance capture tracks response generations so a nested response or disposal supersedes an older capture, and cancel or disposal cancels pending validation. The first native selection read is retried up to three times when callbacks change the entry revision; continued changes leave the chooser open for another attempt. Final chooser reads do not queue validation after a revision change, and exceptions from a stale revision do not dismiss the chooser. The resolver records its folder, entry text and original selection, and the session checks them against subsequent reads, allowing the cleared-selection forms caused by navigation reconciliation; it also checks state again after reading names during capture and completion. Before reconciliation clears an older selection, it checks that the response is current and that the folder and selection have not changed during the entry update; a synchronously reported fresh selection is left intact for a later attempt. During a clear, a later nonempty selection notification is reflected after GTK has reported an empty selection, and nested clear guards restore their previous state. A different selection still visible after the clear supersedes the older capture, while a stable entry edit remains usable when GTK reports no different selection. Linux X11 tests use a synthetic stale navigation snapshot to exercise real clear-time callbacks in both edit/selection orders and also exercise a clear initiated by an entry edit. During programmatic entry updates, RPF uses a separate GTK buffer with the same character limit to identify the expected truncated text; different text from later changed handlers or a coalesced earlier notification is retained as an edit. Portable acceptance tests and isolated Linux X11 native tests cover these cases. Edits ending at the same expected text cannot be distinguished by value. During a native clear, a scoped GLib emission hook observes the empty or current-folder fallback before ordinary selection handlers and filters notifications to the active chooser; its state is released by GLib after hook removal. Fedora X11 and headless Wayland tests cover earlier-connected handlers selecting a replacement, both edit/selection orders, and an unrelated second chooser emitting a signal during the clear. Earlier emission hooks or class handlers that change state before RPF observes it, unavailable hooks, selections lost before the native clear returns, delayed or partial multiselection notifications, asynchronously applied selections, changes between individual native reads and delayed navigation reconciliation remain incomplete or unverified.

GTK now preserves a newer folder-name edit when a notification repeats the last local selection from a previous folder, in any order and with matching occurrence counts, and the chooser is recognizably browsing, including after an intermediate folder without a selection. A current direct-child selection, different selection, search mode, recent mode, or an unrecognized GTK layout keeps the prior notification behavior. Isolated GTK tests inject the delayed selection and exercise fresh child and search controls. The naturally occurring event ordering and corresponding WPF behavior remain unverified; partial, previously unobserved or older selections can still overwrite an edit. Mode recognition uses GTK template children and falls back to the previous behavior when they are unavailable. [GTK 3's chooser implementation](https://github.com/GNOME/gtk/blob/gtk-3-24/gtk/gtkfilechooserwidget.c) reports no current folder in recent mode, while search mode can select results elsewhere, so a blanket direct-child filter remains inappropriate.

GTK root and initial-directory discovery, GTK custom places, and Cocoa preflight also check cancellation between directory-resolution stages. GTK selected-link resolution checks again before both optional spelling-preservation lookups. Cocoa checks again after a known-folder lookup before starting its filesystem lookup. The current filesystem call remains non-interruptible, and cancellation can race a check; native Cocoa behavior remains unverified.

A clean strict Fedora Native AOT folder-dialog smoke publish from `a2e28b960` failed with 356 emitted analysis diagnostics (353 distinct), including 277 `IL3050` and 30 `IL2111` lines, and produced no executable. The [smoke fixture](../validation/FileDialogs/AotSmoke/README.md) records the toolchain and limitations. Generated registrations and dynamic XAML and dependency-property descriptor paths still need fixes; the earlier incremental executable does not establish full Native AOT compatibility.

Applying the registered default property-path name lookup to the same archive removed its three emitted `ResolveType` `IL2026` diagnostics; the strict publish still failed with 353 emitted diagnostics (352 distinct) and no executable. These results cover the comparison snapshot only.

A strict Fedora Native AOT reanalysis of an `e5bb25d22` source archive failed with 365 emitted analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines, and produced no executable. A synchronized `cc7c54e1c` snapshot retaining managed caches failed forced native reanalysis with 361 emitted analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines; no new executable was verified. Framework element factories offer [constructor registration](../validation/FrameworkElementFactoryTypeRegistryAot/README.md) for registered-only applications; the generator discovers direct C# `typeof` factory types, while runtime-resolved types still require registration. Factory-created Grid row and column definitions are added to their corresponding collections, while ordinary visual children continue through the panel child path. Factory parents with children require `IAddChild` during sealing and are rechecked at construction; `ItemsControl` implements that contract and declares `Items` as its XAML content property. Compiled XAML supports ordered, normalized text and string items for its known items-control types, including inherited xml:space and neighboring TrimSurroundingWhitespace metadata; application-defined item-control content still follows the existing markup-interface path, and broader compiled XAML whitespace parity remains incomplete. A focused Linux Native AOT fixture verifies the inherited attribute metadata check, but does not establish end-to-end application AOT support. XAML dictionary-entry CLR fallback supports [registered public property metadata](../validation/XamlDictionaryEntryAot/README.md) when its reflection switch is disabled at publish time; ordinary reflection remains the default. A strict Fedora folder-dialog publish on a snapshot based on 98e62a882 with task files overlaid and managed caches retained, with that switch disabled, still failed with 358 emitted analysis-error lines and no verified executable; the earlier two ReadDictionaryEntry IL2075 diagnostics were absent, but other reader reflection diagnostics remain. Full template and folder-dialog AOT support remains incomplete. The [smoke fixture](../validation/FileDialogs/AotSmoke/README.md) records the scope and toolchain.

An isolated GTK X11 test controls launch-identity discovery across folder acceptance. Completion during the bounded
modal wait is reflected in the persisted command; a reader still blocked at the deadline uses a fallback that is not
rewritten later and can omit the managed entry assembly and host options. Registration happens before modal return.

GTK restores the current hidden-file preference before hiding or destroying a chooser forced visible by
`ShowHiddenItems`, for folder, open-file and save dialogs. An isolated X11 test covers file-dialog cancellation,
acceptance and an external preference change; a concurrent change between the settings read and restoration remains
possible, and restoration requires the GTK settings schema. The X11 test also checks returned hidden file names after
acceptance and per-client history, including a veto followed by retry for an open dialog.
When a mapped chooser changes hidden visibility, RPF leaves its final choice for GTK to persist rather than restoring
the original preference. X11 and headless Wayland tests cover a chooser action in folder, open and save choosers,
changing the folder choice twice, and an unchanged visibility notification. Concurrent external settings and chooser
changes remain subject to ordering limitations; physical keyboard and pointer input were not exercised.

Linked GTK acceptance-session tests on Windows and Linux cover a new response, cancellation and disposal during
committed tree-navigation replay. Only the replacement response publishes a result in the tested callback sequence.
These tests use simulated chooser callbacks and do not verify native GTK event ordering.

A WPF 10.0.13 desktop probe found that a local root created after the dialog appears does not become its
navigation root, while a preexisting root does. GTK consumes a missing initial probe result only once;
its asynchronous sampling can still occur after the WPF configuration point. See the
[root appearance oracle](../validation/OpenFolderRootAppearanceOracle/README.md) for the observed scope.

XAML serialization-method lookup has an opt-in registered-only path for public and nonpublic methods; see
[the focused fixture](../validation/XamlShouldSerializeAot/README.md). Direct and stable-local default-schema reader
roots and their property and collection initializer chains, including existing collection members, receive limited generated registrations; other cases need manual registration. This does not establish complete XAML or
folder-dialog Native AOT support.
Dictionary-entry metadata generation also recognizes stable local default-schema reader roots and dictionaries in
their property and collection initializer chains; other runtime-selected and nested dictionaries still need explicit registration.
Read-only XAML collection Add-method lookup has an opt-in registered path; see the
[focused fixture](../validation/XamlCollectionMethodAot/README.md). Limited reader-root collection types receive
generated registration; other cases remain manual. This does not establish complete XAML or folder-dialog Native AOT support.
XAML collection schema classification and method discovery also have an opt-in registered-only path;
limited reader roots, declared properties and closed collection interfaces receive generated registrations;
runtime-selected and other unsupported types still require manual registration. See the
[schema fixture](../validation/XamlCollectionSchemaAot/README.md) for its scope and limitations.
XAML writer dependency-property field lookup has an opt-in registered-only path for exact runtime and
attachable owners; see the [field fixture](../validation/XamlDependencyPropertyFieldAot/README.md).
Direct `GetXamlType(typeof(T))` calls and constructed or stable-local reference-type writer roots generate registrations
for nameable types; runtime-selected owners and other uses require manual registration. Full XAML and
folder-dialog Native AOT support remain incomplete.
XAML schema constructor, property, event and attachable-method enumeration has an opt-in registered-only
path. Limited reader roots, nested initializers, direct schema lookups and constructed writer roots receive
generated exact-type registration; see the [member fixture](../validation/XamlSchemaMemberAot/README.md).
The same registration supports reader constructor-argument and protected-root property enumeration, schema
invoker construction, authorized writer constructor lookup and XML writer positional-argument lookup.
The folder-dialog [AOT smoke fixture](../validation/FileDialogs/AotSmoke/README.md) provides an opt-in combined
registered-only configuration; a clean Fedora publish with those switches still failed analysis.

Cocoa's shared folder-history cache retains an uncontended storage observation for a later read outage. Overlapping
reads and reads crossing a local write do not replace the fallback; cancelled reads do not update it. A read that
overlaps a local accepted write returns the local directory, while other overlapping reads can still return their
own samples. A later uncontended read can observe an external update. Managed and focused Native AOT tests cover
these cases, while native macOS dialog persistence remains unverified.
Cocoa folder-name state and the shared selection formatter now handle repeated trailing separators when comparing
folders, recognizing children and displaying names. Windows and Linux tests cover selected path spellings; native
macOS notification and selection behavior remains unverified.
GTK folder-name and acceptance state also recognize equivalent folder spellings with repeated trailing separators,
without changing exact selection snapshot comparisons. A Linux X11 chooser test injects the equivalent spelling into
managed state to exercise the real callback; native Wayland and macOS dialog behavior for this case remain unverified.
The shared folder-name state currently accepts a Unix directory that exists but cannot be enumerated by the process.
A non-root Linux X11 chooser test also accepts a typed mode-000 folder for both `ValidateNames` settings. A WPF 10.0.13
native oracle accepted a prefilled folder whose ACL denied enumeration and traversal, for both settings, and observed
the selected folder in `FolderOk`. These are specific observations; Unix permissions and Windows ACLs are not identical,
and other access failures and native Wayland and macOS panel behavior for this case remain unverified.

### Microsoft.Win32
- `Microsoft.Win32.OpenFolderDialog` (class) - 10 members (partial: derived CommonDialog implementations permit dispatcher shutdown during or before presentation as in WPF, while built-in Unix item dialogs still require a live dispatcher; CommonDialog centers legacy hook windows on the owner monitor on Windows and permits same-instance nested presentation as observed in WPF 10.0.13, preserves nested managed-owner scopes, leaves the managed owner enabled state unchanged in the CommonDialog base as observed in WPF while Unix hosts with an input-modal lease suppress owner input without changing that state even without a native close lease; hosts without an input lease still temporarily change it, and native close protection remains a separate capability; built-in Wayland and Cocoa hosts discard native input packets while disabled and cancel active managed pointer gestures, and the built-in Wayland host ignores compositor close requests dispatched during a native item-dialog lease while allowing programmatic close; ownerless Cocoa panels use an application-modal loop with bounded dispatcher pumping, while native modality, Cocoa titlebar, popup, and final event-pump behavior remain unverified or incomplete, and checks the WPF noninteractive-process guard after the permission hook and before owner resolution, with real noninteractive Windows verification pending; Windows Shell path parsing ignores only missing-file and missing-path HRESULTs and propagates other failures using WPF mappings, requests IShellItem2, resolves known-folder custom places via the same fixed-length filesystem-path lookup as WPF, reuses the resolved initial Shell item for default and initial folder setters when no default was specified, and applies name and title before options as in WPF, native show results follow HRESULT success semantics, failed event unsubscription propagates its HRESULT while releasing the local COM sink, folder-changing callbacks return the WPF E_NOTIMPL result, ownerless dialogs use the active HWND, the application parking HWND during Application.Run, or a temporary hidden owner, with Windows tests covering parking reuse across threads and its exit lifetime; the parking window does not yet implement WPF application-message hooks, and explicit owners require a nonzero HWND from an open host whether visible or hidden; WindowInteropHelper can prepare a hidden Windows HWND and apply or update its native owner, while full source and ownership parity remain incomplete; GTK supports Wayland transient parenting when xdg-foreign-v2 is available, with a compositor trace confirming the unique active owner on Sway; GTK owner closure cancels chooser frames with tested folder-callback outcomes on Wayland and a foreign X11 host; GTK close requests defer chooser destruction until managed cleanup, verified through GTK on X11 and headless Weston Wayland but not with compositor-originated requests; GTK modal loops and Wayland parent-export waits ignore dispatcher exit-frame requests while remaining shutdown-aware, with isolated X11 and headless Weston Wayland chooser tests, a Wayland nested confirmation test, and simulated export tests; Cocoa sheet frames also ignore exit-frame requests while stopping on dispatcher shutdown, with portable completion, cancellation and shutdown tests; native Wayland parent-export and native Cocoa sheet behavior for these requests remain unverified; GTK modal loops propagate captured callback failures after frame cleanup even when dispatcher errors are handled, with isolated X11 and Wayland recovery tests; GTK modal loops retain the first response and stop starting new native iterations after the frame ends; GTK can parent to a custom X11 host exposing a live XID and matching display, while the built-in Linux window backend remains Wayland-only and native Wayland parenting without xdg-foreign remains incomplete; GTK and Cocoa leave a root-only folder dialog's initial location to the native chooser, consistent with a fresh-client WPF probe; GTK adds a separate expandable tree for an existing representable RootDirectory, synchronizes its selection with representable chooser navigation, refreshes expanded folders using filesystem watches, and does not restrict navigation; checks watched directory identities for parent and link-target replacement with a periodic fallback, skips cyclic links without blocking sibling rows, monitors symbolic-link entry changes, and periodically rescans loaded directories containing visible links for external target changes, inserts new rows with a forward sibling scan, and uses separate process-wide foreground and periodic lanes of two workers each for directory snapshots across dialog lifetimes, cancels queued work on disposal or subtree removal and cooperatively stops running Linux directory and .hidden policy scans between setup operations, reads and link classification calls, discarding incomplete snapshots; a filesystem call already blocked must still return before cancellation can take effect; tracks in-flight invalidation without retaining forgotten path history, accepts snapshots invalidated only before their read starts, checks Linux directory stream identity before and after enumeration with descriptor-relative classification where supported, falls back to path-based classification when identity is unsupported, and schedules queued work even when delivery fails; two indefinitely blocked workers in a lane can still delay that lane, and a foreground request for an already-running path waits for that read, while watcher setup publishes only current reservations without holding the monitor lock across filesystem setup, watcher retirement detaches immediately and runs cleanup on a separate bounded worker lane with X11 and Wayland blocked-cleanup tests, and watcher errors queue recovery before cleanup, watch setup and identity brackets now use a separate bounded worker lane with per-path retirement tokens and snapshot ordering, but indefinitely blocked watch workers or parent identity checks can delay preparation and snapshots, folder-tree roots resolve symbolic-link parent traversal before checking existence on separate bounded workers, with delayed attachment and blocked cancellation tested on X11 and Wayland, while folder initial, remembered and default hints resolve on a separate bounded worker lane with dispatcher pumping; when initial-folder or custom-place resolution is pending, GTK presents the chooser with navigation and acceptance disabled and Cancel available, restoring the prior sensitivity after preparation; an isolated X11 XTest Escape key press and release also cancels while the initial-folder worker remains blocked, while Wayland keyboard input is unverified; GTK setters and custom-place shortcut installation remain synchronous, custom-place resolution and existence checks use a separate bounded worker lane with focused Linux Native AOT verification; GTK and Cocoa custom places resolve Unix parent components through the filesystem, preserve final links and reject missing intermediates, with Linux managed, GTK and focused Native AOT tests but native Cocoa behavior and replacement races unverified, and blocked workers can delay presentation or discovery, indefinitely blocked cleanup can retain resources, GTK model-update latency, replacement races, initial missing-root Shell behavior, root hint replacement races, WPF refresh timing, selection behavior, Shell placement and ordering remain unverified or incomplete; the portable GTK directory reader detects visible symbolic links including dangling links for periodic target refresh, with non-Linux GTK runtime behavior unverified; GTK respects its existing hidden-file preference when ShowHiddenItems is false and refreshes loaded root-tree folders when chooser visibility changes; before a forced-hidden folder chooser is hidden or destroyed, it restores the latest readable GTK preference so the forced setting does not normally persist, while GTK still writes on unmap and a concurrent external preference change can race that write; GTK and Cocoa resolve typed Unix parent components and initial, remembered and default folder hints through the filesystem before lexical normalization, preserving final links for DereferenceLinks, with Linux managed, focused Native AOT and native GTK tests but native Cocoa and replacement races unverified; GTK and Cocoa capture DereferenceLinks for each presentation and resolve selected directory links with trailing separators and relative targets beneath linked ancestors without changing non-link spelling; focused Linux Native AOT and GTK X11/Wayland tests pass, while native Cocoa and filesystem replacement races remain unverified, with GTK veto and retry coverage but native Cocoa and interactive Windows shortcut timing unverified; GTK displays the prefix before NUL in an initial folder name, and Cocoa uses that prefix for its name state and entry; a Windows WPF 10.0.13 Shell probe also selected an existing prefix folder, and both Unix backends ignore invalid UTF-16 after the terminator in the initial name and explicit initial/default directory hints while still validating the used prefix; WPF probes opened existing prefix directories for both directory options; Cocoa native behavior remains unverified; GTK accepts existing relative directory hints as a documented Unix convenience, normalizes them before combining filenames, and supports selected directory links and rejects selected or used input paths that cannot round-trip as .NET UTF-8 paths; non-Windows ownerless dialogs can select a managed host reporting active state; Wayland seat changes retire stale input and clipboard devices and bind an available replacement; detaching a focused surface clears keyboard state, keyboard focus can disambiguate active owners for one advertised seat, with isolated Weston verification of managed modal ownership; concurrent multi-seat input and independent native transient-parent verification for ambiguous owners remain incomplete; Cocoa captures dialog options, then prepares folder hints and history, resolves the root with cancellation between filesystem operations, validates the folder name and finally enumerates and resolves custom places one at a time before panel presentation, pumps managed and AppKit events while waiting, and abandons delivery on owner closure or shutdown; empty requests without a history client bypass saturated workers, while blocked workers, synchronous process-directory capture and AppKit operations can still delay progress; accepted client-history writes run on a separate two-worker queue while the dispatcher and AppKit events are pumped, preserving enqueue order per client and permitting another client to progress during one stalled write; queued writes are removable on closure, but two blocked clients delay later commits, pending work is not capacity-bounded, and an already-running write can persist after closure; native Cocoa behavior remains unverified; history disk I/O no longer holds the store reconciliation lock, writes are serialized per client, and per-client in-flight versions prevent stale reads changing newer recovery state, and native macOS timing and interaction remain unverified; Cocoa composes a separate rooted outline tree with its folder-name and places accessory, uses bounded background snapshots and periodic refresh, and follows lexical chooser navigation without restricting it; the Unix snapshot reader decodes raw directory names strictly, skips malformed UTF-8, and rejects a stream whose device/inode no longer matches its path; supported identity lookups also classify entries relative to the open descriptor and check parent and link-entry identity around link resolution; unsupported identity lookups retain path-based fallback, while per-entry and post-check races and Darwin runtime remain unverified; relative roots use the process directory captured before startup event pumping, root parent components are resolved through the filesystem on bounded workers, and existing roots are attached on the panel dispatcher, while probe timing and native AppKit interaction, resizing, lifetime, filesystem and AOT behavior remain unverified; Cocoa composes a folder-name entry with its custom-places accessory, retains selected children when a transient current-folder report is observed, reconciles an unreported folder change and direct-child selection at acceptance, remembers newer valid selections for retry, preserves edits made after navigation, recognizes existing external initial native selections as possible resolved alias targets before their notification, preserving initial current-folder and child multi-selections in either alias mode, and recognizes a known preceding-folder selection as stale when AppKit alias resolution is disabled; a deliberate reselection of the same old path is indistinguishable, mixed stale and fresh selections are discarded together, resolved aliases retain the prior behavior, and native macOS ordering remains unverified; Cocoa orders out completed panels before validation or FolderOk callbacks, rejects malformed UTF-16 in used folder paths, and has managed link normalization; Cocoa captures custom-places callback failures and its panel pump stops the managed frame and rethrows accessory failures after cleanup, with native failure timing unverified; Cocoa observes committed managed owner closure to stop panel frames, retries and history updates, and uses a native modal timer to pump bounded dispatcher work and abort validation alerts after owner closure, with portable tests but native sheet dismissal, alert cancellation, nested picker modality and notification timing unverified; GTK and Cocoa persist accepted folder locations for the client captured when the dialog opens, with conservative recovery after storage failures; full Shell state and persistence timing remain incomplete; GTK X11 verifies that a throwing FolderOk callback restores previous names and permits another chooser; GTK folder-name entry preserves edits and direct-child selections across simulated delayed folder callbacks, and reconciles known navigation at acceptance with veto-and-retry tests on X11 and Wayland, and follows selected-child, quoted multi-name, and sibling-navigation behavior observed in WPF, and accepted-only recent registration is implemented, with isolated X11 and headless Wayland persistence tests after a delayed dispatcher and remaining name-entry and persistence limitations; Linux X11 has a focused Native AOT chooser smoke test that passed on an earlier revision, but a clean strict publish at 48e06104f fails with registration and additional reflection diagnostics and produces no executable; KeyTime and RepeatBehavior number and duration converter paths and Duration instance formatting now use registered types, FigureLength uses the WPF Type-based converter attribute, property-path indexer conversion uses registered converters, key, modifier and mouse-action value serializers and ParserContext XML whitespace conversion use current registered converters, but registered converter lookup restores type registration when provider removal exposes an unregistered provider, handles same-thread provider reentry and permits retry after registration failure, with Windows managed and Linux Native AOT fixture coverage; enum-registration and other AOT diagnostics remain; GTK open and save file initial hints use a cancellable bounded worker with Windows and Linux portable tests, Linux Native AOT fixture tests, and X11 and headless Wayland chooser tests; GTK setters remain synchronous, running shortcut lookups cannot be interrupted, shared worker exhaustion and mutation during enumeration remain risks, an intermittent GTK image assertion and Windows Shell comparison remain unresolved; file-dialog per-dialog recent-history control, Windows-style navigation tree, and other GTK option and ownership parity remain; Cocoa does not implement AddToRecent, GTK and Cocoa do not apply ValidateNames to folder acceptance; a Windows WPF probe rejected nonexistent folders and invalid Windows names for both settings, while other Shell validation behavior remains unverified, and Cocoa option parity and native macOS verification remain)

### System.Windows

Tested `FrameworkElement` size changes publish the retained clip before deferred, coalesced actual-size notifications. RPF uses weak dispatcher queue entries so abandoned detached elements can be collected; WPF retains a strong pending chain. Windows RPF execution and other layout notification cases remain unverified.

An internal BGRA bitmap profile-pair primitive batches Windows MSCMS conversion and preserves alpha. On the tested Windows x64 WPF 10.0.13 host it matches nine profile pairs over 4,913 RGB samples each; the result may depend on the Windows color-management configuration, so the stored grid references are opt-in with RPF_WPF_ICC_GRID_REFERENCE=1. The managed RGB matrix/TRC path works cross-platform but is approximate: one tested wide-gamut channel differs from WPF by 22 byte values. ColorConvertedBitmap uses this primitive for Bgra32 and Pbgra32 output and accepts raw snapshots or host-decoded 8-bit RGB and RGBA PNGs; other encoded source formats, destination formats, embedded-profile handling, bitmap profile metadata and full color-conversion parity remain incomplete.

The managed RGB matrix profile path accepts ICC v2 and v4 parametric curves, including a genuine v4 sRGB profile checked against Windows color management. The fallback standard profile now contains the required copyright tag and v2 sampled tone curves; Windows color management accepts it. An internal profile-pair transform preserves wide-gamut values through the ICC connection space and has been checked against selected LittleCMS samples. This approximation is not yet connected to bitmap conversion or established as WPF-equivalent; bitmap conversion and LUT profiles remain incomplete.

Bitmap snapshots retain native raw pixels through cloning while providing straight-alpha BGRA for rendering and PNG export. The WPF `BitmapSource.Create`, `Format`, `Palette` and `CopyPixels` APIs support raw Bgra32, Pbgra32, Bgr32, Bgr24, Rgb24, BlackWhite, Gray2/4/8 and Indexed1/2/4/8 snapshots; other creation formats and most native-format access for encoded images remain unsupported. Default decoding of uncompressed 24-bit BITMAPINFOHEADER BMPs without a color table, with complete padded rows and supported dimensions, exposes WPF-style Bgr32 pixels while retaining the encoded bytes; BitmapImage PreservePixelFormat exposes Bgr24 for that BMP variant; other headers and formats remain incomplete. CreateOptions retains its tested dependency-property coercion and clone behavior, but DelayCreation, IgnoreColorProfile and IgnoreImageCache semantics are incomplete. Conversion eagerly allocates BGRA pixels in addition to native storage, which increases memory use for packed images. Shared WPF 10.0.13 and portable tests cover representative strides, array offsets, validation, unusual DPI, cross-thread frozen cloning and byte-preserving crops. Packed grayscale tests compare all sample levels, padded rows and cropping against WPF; indexed tests cover palette ownership, scRGB quantization, aligned and unaligned crops, and unmanaged buffers; unused low bits in an unaligned crop are not compared because WPF's values vary. Pbgra32 rendering uses native premultiplied pixels; straight-alpha export matches the observed Windows x64 WIC fixed-point and binary-alpha block behavior, which may vary with processor features or architecture. WPF conversion and Skia rendering tests cover representative colors and missing palette entries. Both Skia image and image-brush paths consume raw snapshots. PNG export quantizes representable DPI; HTML, XAML package and RTF cases round-trip, and a simulated clipboard transport receives PNG bytes. PNG color-profile metadata and color conversion integration remain incomplete.

The Skia bitmap decoder preserves tested BMP and PNG pixels-per-meter resolution, GIF pixel-aspect resolution, and JPEG JFIF/EXIF density as observed in WPF 10.0.13, including zero density and tested metadata ordering and malformed EXIF cases. For complete GIF images in the supported bounded LZW subset, the first image rectangle and Indexed8 local or global palette are retained, including tested transparency, interlacing and dictionary growth; direct BGRA decoding, rendering and PNG export use that rectangle. The additive RPF host interface `IImageFrameDecoder` returns frozen raw GIF image snapshots in order, with tested WPF palette-transparency carryover; this path accepts end-of-input after a complete image or extension block without a trailer, and tested partial image data retains complete sub-blocks while leaving missing pixels at index zero. Truncated extensions, invalid LZW data and other malformed inputs remain incomplete. It limits the frame count to 4096 and aggregate pixels to 67,108,864, which can still retain roughly 320 MiB of indexed and BGRA snapshots plus temporary allocations. First-image decoding falls back to Skia for unsupported or malformed data. BitmapDecoder and BitmapFrame expose partial stream, absolute-file and pack URI factories with frozen decoded frames. Registered package parts and generated application resource paths, including case variation, are compared with WPF. Encoded input is limited to 32 MiB, cache options use snapshots, and HTTP decoder downloads, including a redirect, publish tested frame, clone and decoder notifications on the owning dispatcher; HTTPS, HTTP response caching (CacheOnly currently always misses), additional delayed-decoding cases, source lifetime, metadata, in-place writing and other WPF frame and decoder behavior remain incomplete or unverified. HTTP DelayCreation now retains downloaded bytes until a decoder is requested, including tested placeholder, clone, frozen-frame and invalid-data cases; bitmap conversion remains incomplete. BitmapSource exposes download state and event subscriptions with WPF-style unique handlers and Freezable checks. HTTP BitmapImage downloads use a placeholder and dispatcher notifications, including progress, failure, completion and pending clones; tested converted bitmap chains refresh after completion. Explicit DelayCreation defers tested file, stream and HTTP reads until pixel access, including frozen sources and captured XPS origins; other delayed creation, stream lifetime and cloning cases remain incomplete or unverified. HTTPS, download caching and broader streaming and failure behavior remain incomplete or unverified.
JPEG frames expose tested EXIF IFD1 embedded JPEG thumbnails as frozen Bgr24 snapshots at 96 DPI; the JPEG decoder-level thumbnail remains null. Tests cover both TIFF byte orders, absent and malformed thumbnail pointers, an ignored JFIF RGB thumbnail, first usable thumbnail selection across EXIF segments, tested TIFF compression values and duplicate thumbnail tag selection including zero and out-of-range offsets and lengths. OnLoad validates tested thumbnail directory bounds, TIFF field types and counts, ordered missing-field cases, duplicate offsets and unsigned offset-plus-length overflow across EXIF segments; tested OnDemand cases retain their observed thumbnail behavior. The additive host interface IImageContainerOnLoadValidator supplies this validation. Nested TIFF type-13 directories receive bounded OnLoad validation for tested pointers, counts, duplicate compression and child/grandchild truncation; cyclic metadata is bounded but WPF cycle behavior is unverified. Other EXIF field types, metadata combinations, deferred cases and JPEG pixel-decoding differences remain incomplete or unverified.

The Skia host decodes tested single-entry ICO PNG and 1/4/8/16/24/32-bit DIB frames as straight Bgra32 at 96 DPI, including tested alpha and AND-mask behavior. Uncompressed 16-bit RGB555 frames use a managed decoder and expose Bgr565 thumbnails; raw Bgr565 bitmap creation and conversion are also supported. It enumerates tested multi-entry RGBA8 PNG icons when entries are all square or all single-row and directory dimensions match the payload, and equal-sized, equal-depth uncompressed 1/4/8/16/24/32-bit DIB icons in those shapes. Uniform ties with matching directory metadata use the WPF-observed gap ordering; other PNG ties with four or more entries and unimplemented multi-entry orders are rejected. Frame thumbnails are decoded lazily in their tested native pixel formats through the additive `IImageFrameThumbnailDecoder` host interface. Indexed thumbnails use tested quantized nearest-palette mapping with opaque lookup alpha; other DIB headers and compression, additional mask cases, malformed-file parity and format-specific decoder types remain incomplete. ICO decoding limits input to 32 MiB, entry count to 4096, aggregate pixels to 67,108,864 and aggregate encoded frame work to 64 MiB.

- `System.Windows.ColorConvertedBitmapExtension` (class) - 3 members (partial: space-delimited markup, URI-context validation, local-file loading, the FormatConvertedBitmap intermediate and Bgra32 profile conversion work through direct use and runtime XAML. Registered package image and profile parts support absolute and relative pack URIs through direct use and runtime XAML, with XPS origin containment for bitmap URIs including external files. Entry-assembly content and generated resources and referenced-assembly generated resources resolve through tested `;component` paths, including version qualifiers and weak-name tokens; strong-name, resource-manager cache collisions and additional URI forms remain incomplete or unverified. File and registered package profiles now match tested WPF empty, malformed, truncated and trailing-byte behavior; application content and resources use the same reader. ColorContext checks that the ICC tag table fits within the declared profile length, while preserving WPF acceptance of the tested invalid tag payload ranges; broader profile validation remains incomplete or unverified. HTTP color-profile loading supports synchronous snapshots, redirects and tested error and ICC-length behavior; HTTP images load asynchronously and update the tested conversion chain. HTTPS and broader streaming and failure behavior remain unverified. The WPF FileFormatException fallback handles structurally identified four-channel CMYK lut16 profiles; other profile mismatches, the WPF bitmap-frame source shape, compiled XAML and strict Native AOT remain incomplete or unverified. Color conversion retains the limitations described above.)

### System.Windows.Annotations

### System.Windows.Annotations.Storage

### System.Windows.Automation.Peers

### System.Windows.Baml2006

### System.Windows.Controls
- `System.Windows.Controls.InkCanvas` (class) - 1 members
- `System.Windows.Controls.PrintDialog` (class) - 0 members (partial: the default print queue and print ticket, the printable area, `PrintVisual` and `PrintDocument` work as in WPF against the print system; `ShowDialog` shows a dialog that RPF builds from its own controls, the same on every platform, where WPF shows the print dialog of Windows: the user picks a printer, the pages and the copies, and Print, Apply and Cancel end it as in WPF, but the settings of a printer driver cannot be opened from it; printing needs the complete System.Printing assembly, and the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)

### System.Windows.Controls.Primitives

### System.Windows.Data


### System.Windows.Documents
- `System.Windows.Documents.DocumentReference` (class) - 5 members (partial: inline attachment, registered package-backed FixedDocument, filesystem XAML and basic HTTP XAML Source loading, unsupported loose-stream diagnostics, URI context, logical ownership and the application inheritance boundary are implemented; restrictive and normal dictionaries support registered package, loose filesystem and HTTP(S) XAML sources, including nested sources subject to package boundaries, with application converter initialization timing and external package BAML rejection; restrictive parsing blocks implicitly allowed MediaElement types by default, with trusted types able to override the filter and the WPF navigation-type switch allowing opt-out, while other navigation-type implementations and restrictive URI filtering remain incomplete; registered package streams open before converter selection and are disposed even on conversion failure, with disposal exceptions propagated (unlike WPF); application-resource BAML decoding and HTML/XBAP conversion remain incomplete; HTTPS runtime is unverified and WPF HTTP authentication, cookies, user agent and zone-based default credentials remain incomplete; other transports, BAML and glyph resources remain)
- `System.Windows.Documents.FixedDocument` (class) - 7 members (partial: inline page ownership, synchronous and asynchronous pagination, and opaque page-boundary positions are implemented; fixed-text positions and services, automation, navigation and XPS loading remain)
- `System.Windows.Documents.FixedDocumentSequence` (class) - 7 members (partial: inline document ownership, pagination, opaque object and page-boundary positions, notifications and cancellation are implemented; an internal registered-package validating sequence materializer is available; public package opening, full fixed-text positions and services, automation and navigation remain)
- `System.Windows.Documents.FixedPage` (class) - 34 members (partial: child ownership, layout, page properties and URI context are implemented; navigation, fixed-document integration, selection and automation remain)
- `System.Windows.Documents.FrameworkRichTextComposition` (class) - 4 members (partial: position accessors preserve identity for matching public text pointers; editor and IME integration remain)
- `System.Windows.Documents.FrameworkTextComposition` (class) - 5 members (partial: cached offsets, position transitions and completion requests are implemented; editor and IME integration remain)
- `System.Windows.Documents.Glyphs` (class) - 29 members (internal managed font-source, SFNT character-map, metrics, metadata, name-table, raw TrueType glyph-graph, bounded unhinted contour and limited simple/integer-composite geometry foundations are available but are not yet connected to glyph APIs or rendering)
- `System.Windows.Documents.PageContent` (class) - 11 members (partial: inline page hosting, registered package-backed fixed-page, filesystem XAML and basic HTTP XAML Source loading, unsupported loose-stream diagnostics, weak-cache invalidation, logical ownership, URI context, dispatcher-based requests and the application inheritance boundary are implemented, with HTTP async cache, reload, cancellation and error behavior covered; restrictive and normal dictionary sources support registered packages, loose filesystem and HTTP(S) XAML including nested sources subject to package boundaries, with application converter initialization timing and external package BAML rejection; restrictive parsing blocks implicitly allowed MediaElement types by default, with trusted types able to override the filter and the WPF navigation-type switch allowing opt-out, while other navigation-type implementations and restrictive URI filtering remain incomplete; the WPF 10.0.13 PageContent loader returns null for an outer NullReferenceException by default, with opt-out through `Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock` set before its first use; stream acquisition, disposal and wrapped exceptions remain outside the guard, so RPF propagates disposal errors even where WPF returns null; bounded ICC RGB matrix/TRC colors use a managed approximation off Windows; registered package streams open before converter selection and are disposed even on conversion failure, with disposal exceptions propagated (unlike WPF); application-resource BAML decoding and HTML/XBAP conversion remain incomplete; HTTPS runtime is unverified and WPF HTTP authentication, cookies, user agent and zone-based default credentials remain incomplete; other transports, BAML, filesystem-link cycle detection and glyph resources remain)

### System.Windows.Documents.Serialization

The ReachFramework `PrintTicket` prerequisite supports XML and its strongly typed settings; printer integration remains incomplete.

### System.Windows.Input
- `System.Windows.Input.CommandConverter` (class) - 0 members (partial: standard command conversion, custom static members, routed-command metadata and KeyBinding XAML conversion are available. Direct TypeDescriptor discovery for the BCL ICommand interface and unregistered custom members with reflection fallback disabled remain incomplete; strict Native AOT XAML schema publication is unverified and currently reports linker errors)

### System.Windows.Interop

### System.Windows.Markup

### System.Windows.Markup.Localizer

### System.Windows.Markup.Primitives

### System.Windows.Navigation

### System.Windows.Shell

## PresentationCore.dll

Missing types: 21. Missing members (including on missing types): 90.

### System.IO.Packaging

### System.Windows

### System.Windows.Automation.Peers

### System.Windows.Media

`VisualTreeHelper.GetOffset` and protected `VisualOffset` support tested explicit positioning and layout publication, including skipped arrangements and nonfinite coordinates. Layout rounding, layout transforms, constrained alignment and custom arrange overrides remain incomplete or unverified; Windows RPF execution remains unverified.

Tested path flattening limits work for invalid and extreme cubics, handles nonfinite path bounds and applies relative tolerance after path transforms. Native subdivision samples, unfilled figures, and extreme area and hit-testing behavior remain incomplete.

The declared `FontEmbeddingManager` metadata was compared with the WPF 10.0.13 reference; its focused behavior tests were run on Linux.

The focused Linux Native AOT font fixture also exercises a `.tte` source with runtime registration generation disabled.

Bounded font enumeration accepts matching Macintosh Roman family-name records alongside supported Unicode names.

The source-backed raw name reader charges Macintosh Roman decoding to its character budget; direct raw-parser calls retain the opt-in behavior.

Bounded localized font enumeration supports Windows name encoding identifiers 0 through 5 and 10 when the raw records satisfy the localized agreement checks.

For supported Windows and Macintosh English Roman name records, localized legacy and preferred names may differ between locales when they agree within each locale; weight-width-slope names must either be absent or cover the same locales with matching values. The first supported DirectWrite-ordered locale supplies the family source.

Linux tests cover one-face version-one and version-two TrueType and CFF font collections.

Bounded font enumeration supports individual TrueType and CFF application package font parts through a registered package, filters non-font package filenames, and supports simple entry-assembly content or main-assembly neutral generated-resource directories containing at most one font. Simple entry-assembly content files and generated font streams can also be loaded without a registered package; satellite resource directories and other package directory cases remain incomplete.

Generated application font paths in this subset may contain escaped spaces, number signs, percent signs, question marks and valid percent-encoded UTF-8 characters; other URI escapes remain incomplete.

Content files can use the supported escapes in their literal relative paths; broader content URI behavior remains incomplete.

Main-assembly neutral generated-resource directory enumeration is checked by the [FontsGeneratedResourcesAot fixture](../validation/FontsGeneratedResourcesAot/README.md).

- `System.Windows.Media.FontFamily` (class) - 0 members (partial: the anonymous constructor exposes WPF's null source and identity semantics, mutable family maps, language names and family typefaces with live typeface enumeration; family names and read-only typeface definitions support explicit single-face physical font locations, nonzero anonymous metrics validate and clamp, and physical metrics and first-map metric fallback support normal-style, normal-weight, normal-stretch typographic fonts with signed line gaps; default fallback and broader physical-family metrics, shared physical-name state, other resolution cases and composite-family behavior remain incomplete; matching signatures and behavior of existing members still require verification)
- `System.Windows.Media.FontFamilyMapCollection` (class) - 0 members (partial: anonymous and named-family collection behavior is implemented, but composite font map invalidation and some edge cases remain incomplete or unverified)
- `System.Windows.Media.Fonts` (class) - 6 members (partial: `SystemFontFamilies` and `SystemTypefaces` enumerate .ttf, .otf and .ttc (first face) files in platform font directories as a managed approximation; family and typeface enumeration support standalone `.ttf`, `.otf`, `.tte` and `.ttc` TrueType or CFF files and one-face collections with bounded matching family-name records, directories containing at most one such font and non-font file locations; unsupported or excessive naming data is rejected; a [focused Native AOT fixture](../validation/FontsAot/README.md) exercises part of that subset with runtime registration generation disabled; system-font, multi-font directory, multi-face collection, composite and broader naming cases remain incomplete; its `FontFamily` prerequisite supports canonical name, file-location and tested application-package identity, while other package URI cases and family resolution remain unverified or incomplete)
- `System.Windows.Media.GlyphRun` (class) - 0 members (partial: initialization exposes the typeface, glyph indices, rendering size, display scale, advance widths, offsets, baseline origin, bidi level, sideways state, language, device font name, characters, cluster map and caret stops, with tested list validation and IsHitTestable behavior. Full constructors retain caller-owned lists and cache ink bounds. Tested caret navigation, distances, alignment and ink boxes and WPF-style fixed-size compact storage are supported. BuildGeometry supports upright and sideways managed outlines with approximate curve normalization; normalization-to-empty results are unsupported, finite precision can change contours, and CFF/VORG and simulated italic sideways outlines remain unverified. An empty non-null offset list throws instead of terminating the process, and ink inflation uses the default compatibility preference without application configuration. The default and legacy full constructors use display scale 1 rather than system DPI; rendering and Windows RPF execution remain incomplete or unverified)
- `System.Windows.Media.GlyphRunDrawing` (class) - 0 members (partial: the public contract, resource cloning, ink bounds and Skia rendering through managed glyph outlines are available. Rendering inherits GlyphRun's font and outline limitations, approximates curves and does not match WPF's hinted text rasterization. VisualBrush and BitmapCacheBrush targets are not prevalidated before sibling painting; Windows RPF execution remains unverified)
- `System.Windows.Media.GlyphTypeface` (class) - 46 members (partial: `ComputeSubset` supports TrueType-outline faces and is functional rather than byte-identical to WPF; initialization, font streams, face traits, symbol classification, embedding rights, localized family, face, version and informational names, version numbers, line, letter-height and decoration metrics, character maps including bounded mixed symbol/Unicode TrueType formats 4, 12 and 13, glyph counts, horizontal and vertical metrics, and bounded glyph outlines including tested italic simulation support a subset of standalone fonts and collection faces, including tested package-backed TrueType collections, cached streams and lazy embedding rights, and bounded name-keyed and CID-keyed CFF1 faces with 16 through 13107 units per em and a bounded Type 2 operator subset including fixed-point arithmetic, logical, conditional, stack, random and transient-storage operations, tested dotsection, hint-mask, fractional subroutine index, move, drawing operand, terminator and bounded endchar composite handling, and table-metric and empty-outline fallback for tested malformed glyph programs, plus the same fallback at 13108 through 16384 for omitted or identity matrices and for name-keyed faces with exact 1.5, 2 and 4 uniform reciprocal multiples, including tested positive subnormal and infinite outline sizes; name-keyed faces in that range also support exact 0.25, 0.5 and 0.75 uniform reciprocal multiples, while tested nonfallback CFF1 outlines accept positive float-rounded sizes including infinity and preserve sampled underflowing and nonfinite path coordinates; extreme geometry hit testing and area remain incomplete; CFF support requires an omitted or exact reciprocal diagonal matrix, or a tested uniform reciprocal multiple of 0.25, 0.5, 0.75, 1.5, 2 or 4, with tested fixed-point wrap, saturation and Private DICT width conversion; tested CID faces also support those exact per-Font DICT multiples through 6553 units per em when the Top DICT omits FontMatrix; other matrices and unverified numeric edge cases remain incomplete; TrueType outlines include native-ordered scale rounding, positive-zero glyph coordinates, absent component origin points, per-product fractional transform rounding, zero-contour clearing and singleton contours with limited nested identity metric inheritance, last-flagged selection and ordinary point attachments within verified profile declaration and actual-point limits; outline size extremes and other composite transforms, malformed collections and character maps, mixed unverified character maps, package stream mutations affecting existing face glyph metrics and outlines, names for user-dependent locales, variable-font named instances, other CFF1 profiles and operators, other CID Font DICT matrices and additional malformed CID behavior, CFF2 glyph-derived metrics, other CFF collection profiles and VORG behavior, bold simulations, additional italic simulation profiles, other font sources and remaining members are incomplete or unverified)
- `System.Windows.Media.Typeface` (class) - 0 members (partial: physical glyph resolution, face names and metrics support exactly matching traits in bounded single-face locations and simple composite maps; anonymous composite metrics use WPF's style-vector selection and defaults, while simulations, fallback, system fonts, named composite cases and broader behavior remain incomplete or unverified)

### System.Windows.Media.Imaging
- `System.Windows.Media.Imaging.BitmapDecoder` (class) - 0 members (partial: stream, absolute-file and pack URI snapshots are supported; format-specific decoders, stream lifetime, URI schemes, metadata, codec information and HTTP cache and additional delayed-download behavior remain incomplete)
- `System.Windows.Media.Imaging.BitmapFrame` (class) - 0 members (partial: source and decoded frame factories are available; metadata, writable-source behavior and other WPF decoding cases remain incomplete)
- `System.Windows.Media.Imaging.BitmapMetadata` (class) - 0 members (partial: the public shape, known format construction, mutable GIF graphics-control and image-descriptor query fields, tested nested shared views, cloning, freezing, validation and empty JPEG/PNG/TIFF policy values are implemented. Decoder-provided read-only metadata, GIF container/extension metadata, cross-thread alias mutation, most query schemas, policy setters, nested paths and format-specific persistence remain incomplete or unverified.)
- `System.Windows.Media.Imaging.CachedBitmap` (class) - 0 members (partial: initialized immutable encoded sources support tested snapshot, clone, freezing and dispatcher behavior; pixel format and color conversion, mutable source cache modes, download lifecycle and Windows RPF execution remain incomplete or unverified)
- `System.Windows.Media.Imaging.ColorConvertedBitmap` (class) - 19 members (partial: initialization, dependency properties, cloned snapshots and Bgra32/Pbgra32 profile conversion are available for supported sources. Gray8 and Gray16 sources with supported RGB matrix profiles, packed grayscale with supported RGB matrix profiles, and identified four-channel CMYK lut16 profiles with supported non-CMYK pixels are rejected as in WPF. Default destination format validation precedes these checks; other profile and pixel-format mismatch checks, grayscale ICC transforms, output formats, portable LUT conversion, embedded-profile fidelity and exact managed color conversion remain incomplete.)
- `System.Windows.Media.Imaging.FormatConvertedBitmap` (class) - 19 members (partial: initialization, dependency properties, cloning and Gray8, BlackWhite, Gray2, Gray4, Bgra32, Pbgra32, Bgr32, Bgr24, Rgb24 and indexed snapshots are implemented for supported sources, including raw Gray16, Rgb48 and Rgba64. Same-format Gray16, Rgb48 and Rgba64 conversion retains native samples; Rgb48 and Rgba64 destinations support native wide RGB, Gray16 and projected eight-bit sources. Gray16 wide output matches an exhaustive WPF 10.0.13 reference on Windows x64. The Skia decoder supplies native Pbgra32 snapshots for default sixteen-bit alpha PNG decoding and preserved Gray16, Rgb48 or Rgba64 snapshots for supported sixteen-bit PNG. Gray16 projection also matches an exhaustive WPF 10.0.13 reference for conversion to Gray8 and Bgra32; profile and other conversion behavior remains incomplete or unverified. Packed grayscale and indexed formats use WPF-reference diffusion and rectangle copying; automatic indexed palettes support exact colors that fit from raw, eight-bit and sixteen-bit RGB/RGBA and grayscale-alpha PNG, opaque eight-bit grayscale PNG, sixteen-bit grayscale PNG with transparency keys and decoder-provided indexed grayscale PNG sources, while adaptive quantization and other encoded sources, other formats, full WPF behavior, macOS and Native AOT remain incomplete or unverified.)
- `System.Windows.Media.Imaging.InPlaceBitmapMetadataWriter` (class) - 0 members (partial: writer contract exists but no public decoder exposes a working writer)
- `System.Windows.Media.Imaging.LateBoundBitmapDecoder` (class) - 0 members (partial: HTTP downloads expose tested mutable placeholder frames and decoded GIF frames; HTTPS, response caching, CacheOnly, additional deferred-decoding cases, codec information, non-seekable streams and broader failure cases remain incomplete or unverified)

### System.Windows.Media.Media3D

`Visual3D` ancestry queries cover self, tested 3D-to-2D parent chains, argument validation and dispatcher access. Tested 3D-to-3D ancestor and descendant transforms are frozen snapshots, with a null descendant transform for a singular inverse. Windows RPF execution remains unverified.

Tested `Matrix3D` projective point transforms use homogeneous division, including zero and negative W, and the array overloads accept null. Tested identity caching, rematerialization, formatting, inversion and multiplication preserve WPF distinguished-identity behavior. `Transform3D.TryTransform` supports the tested projective cases; Windows RPF execution remains unverified.

The tested `Viewport3DVisual.Viewport` property defaults to `Rect.Empty` and accepts nonfinite values; RPF avoids rendering or hit testing undrawable rectangles. The visual and control have separate frozen default cameras, and tested control camera bindings retain their inheritance context. `Viewport3DVisual.Offset` supports tested parent-space placement and nonfinite descendant-bounds normalization. Tested opacity values retain their raw value while composition clamps to the visible range and hit testing remains independent. `Viewport3DVisual.Clip` supports tested local bounds, point-hit exclusion and Skia composition, including mutable and empty clips; tested geometry queries prune against projected 3D bounds before the viewport filter and throw when traversal reaches the viewport itself. Tested 2D point and geometry hit-test filters continue traversal for unrecognized values, and tested empty or finite rectangle-only trees of exact built-in drawing and container visuals are pruned at the root before filters when their bounds miss. For tested initially empty built-in trees, bounds precomputation observes resource checks, invalidation, reentrancy and drawing-publication order. Tested finite rectangle trees preserve WPF nonfinite child-bound arithmetic for finite point and geometry queries, while empty children ignore their offsets. Tested frozen rectangular child clips and frozen child matrix transforms contribute to root bounds in WPF clip, transform and offset order, including matrix classification-dependent rounding; root clips, mutable resources and unsupported visual transforms retain the general fallback. Tested point queries use per-visual cached bounds in recognized rectangle trees, including nested refreshes; mixed or derived trees and callback-sensitive unknown snapshots retain fallback behavior. Tested identity-transformed, unrounded rectangle query geometries retain constructor-time bounds, including nonfinite values. Descendant filtering is tested for identity-transformed, unrounded rectangle queries whose captured path bounds have positive finite area and float-representable edges, in recognized rectangle trees with an unclipped, untransformed root; clips are live and per-visual cached bounds are refreshed by nested tests. For tested descendant queries, the original path is transformed once by the cumulative placement for live clip and drawing checks, including nested cancellation. The new native WPF cases are source-derived only, and Windows RPF execution remains unverified. Tested live descendant placements preserve raw nonfinite bounds comparisons, including callback-induced infinite offsets and finite transform overflow. Callback observation of the caller query, other extreme-transform geometry classification, mixed or derived trees, general geometry, and root clip or transform fallback remain incomplete. Tested Freezable freezing publishes children before owner notifications and follows WPF change-handler ordering, failure and reentry behavior. RPF bounds recursive checking to 64 levels and retains quiet publication for its getter-backed fallback extension. Foreign feasibility checks use an immutable snapshot and conservatively require owner access for reference-typed properties, including boxed scalars and frozen children. Current or coerced value modifiers, specialized collection paths and other freeze callbacks remain incomplete or unverified. Other nonfinite query geometry and input bounds, geometry boundary-hit classification and some affine nonfinite bounds remain incomplete or unverified. Protected `VisualClip` and `VisualTreeHelper.GetClip` expose the tested retained visual clip; `UIElement` publishes tested explicit, axis-aligned layout and combined clips on successful arrange. Layout transforms, DPI rounding, RTL mirroring, other size-notification cases and AdornerLayer clipping remain incomplete or unverified.

Tested viewport opacity masks compose with viewport opacity and local clips, and relative gradients use projected mesh bounds before clipping. The retained mask is exposed through protected `VisualOpacityMask` and `VisualTreeHelper.GetOpacityMask`, including tested brush mutation and dispatcher access. Detached visual-brush and bitmap-cache target graphs do not automatically observe visual invalidation. Mask sizing for invalid cameras and drawing-context masks around the RPF `DrawVisual` extension remains incomplete; Windows RPF execution remains unverified.

- `System.Windows.Media.Media3D.GeneralTransform3DTo2D` (class) - 0 members (partial: point projection, depth-clipped bounds, frozen snapshots and ordinary 3D-to-2D ancestor transforms are covered for tested cameras, including the default camera and `Viewport3DVisual.Transform`; mixed 2D/3D ancestry and Windows RPF execution remain incomplete or unverified)

### System.Windows.Media.TextFormatting
- `System.Windows.Media.TextFormatting.IndexedGlyphRun` (class) - 0 members (partial: the internal constructor and three read-only properties match tested WPF value and reference behavior; Windows RPF execution remains unverified, and public production of instances depends on the missing text formatter)
- `System.Windows.Media.TextFormatting.TextFormatter` (class) - 0 members (partial: the public abstract contract and factory are present; minimum and maximum width measurement, with or without a client-owned cache, supports line or paragraph terminators with representable end indices, left-to-right flow, left/right/center alignment and the three wrapping modes under restricted indentation and line-height settings. Ideal-mode terminal line formatting supports these alignments and wrapping modes with resolvable font-family metrics; Display mode supports them for anonymous composite families with explicitly assigned nonzero metrics. Terminal drawing retains inversion transforms and empty dynamic baseline guidelines; general guideline rendering and marker states without a local property value remain unsupported. General line formatting, other Display-mode font metrics, general cache behavior and Windows RPF execution remain incomplete or unverified)
- `System.Windows.Media.TextFormatting.TextLine` (class) - 0 members (partial: the public abstract contract, protected constructors and tested default scale and truncation behavior support consumer-defined lines; formatter-produced lines and Windows RPF execution remain incomplete or unverified)
- `System.Windows.Media.TextFormatting.TextLineBreak` (class) - 0 members (partial: record-free, scope-free instances support tested cloning and disposal; formatter-owned break records, modifier scopes and Windows RPF execution remain incomplete or unverified)
- `System.Windows.Media.TextFormatting.TextRunCache` (class) - 0 members (partial: the public constructor and line- and paragraph-terminator span caching for supported empty-line measurements are available; general populated-cache behavior remains incomplete)

## WindowsBase.dll

Missing types: 2. Missing members (including on missing types): 0.

Generic weak-event registration preserves public event metadata for name-based lookup under trimming. A focused Native AOT fixture covers direct and inherited event subscription and removal on Windows and Fedora with the existing 10.0.13 runtime ownership input; broader event delegate, WPF 11 and full WindowsBase AOT behavior remain unverified.

### System.IO.Packaging
- `System.IO.Packaging.EncryptedPackageEnvelope` (class) - 0 members (partial: the four `Create` and `CreateFromPackage` overloads validate arguments and then throw `PlatformNotSupportedException` because they need the Windows Rights Management service; detection and file/stream opening inspect the compound-file marker and data-space metadata; opened envelopes expose storage, access, package properties, rights metadata, package access, flush, close and disposal. Tested package properties preserve opaque OLE metadata and support string writes to the explicitly admitted code-page identifiers on the ACP1252 path, including tested Windows-origin sets and selected alternate origin headers; timestamp changes and deletions also work in existing sets with other valid code pages. Code-page 1200 reads requiring Windows best-fit conversion and malformed Unicode values remain unsupported. Tested same-size string and timestamp updates preserve opaque bytes without growing the property stream. Unverified code-page string writes, other Windows ANSI code pages and append-history growth beyond 16 MiB remain incomplete or unsupported. Mapped stream transform options and lazy access to unrelated directories have focused Windows WPF oracle and Linux RPF tests; Windows RPF execution remains unverified. Tested package access reports missing-marker and unavailable-transform errors; successful decryption, creation, access and rights management remain incomplete. Deferred access and exception parity for malformed unrelated payloads, dirty stream handling and file-share replacement behavior also remain incomplete)
- `System.IO.Packaging.RightsManagementInformation` (class) - 0 members (partial: tested empty-license reads, metadata validation, user matching and deletion are available; license saving, nonempty license parsing, usable crypto providers and Windows RPF execution remain incomplete or unverified)

## System.Xaml.dll

Missing types: 0. Missing members (including on missing types): 0.



## UIAutomationTypes.dll

Missing types: 1. Missing members (including on missing types): 0.

Identifier numeric values and programmatic names follow the UI Automation identifier tables and WPF's `Class.Field` naming. They were written without access to a Windows host; compare them with WPF on Windows before removing the entry below.

- `System.Windows.Automation.ControlType` (class) - 0 members (partial: the thirty-nine control types, lookup, localized English descriptions and required and never-supported pattern sets are available. The pattern sets are unverified against WPF, `GetRequiredProperties` returns an empty array for every type, and descriptions are not localized)

## UIAutomationProvider.dll

Missing types: 1. Missing members (including on missing types): 0.

- `System.Windows.Automation.Provider.AutomationInteropProvider` (class) - 0 members (partial: constants, argument validation and event forwarding to an internal platform sink are available. No platform accessibility bridge installs a sink yet, so `ClientsAreListening` is always false, events are dropped, `HostProviderFromHandle` returns null and `ReturnRawElementProvider` returns zero)

## UIAutomationClient.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 52 types, 442 members.

Every type and member below is now declared with the WPF 11.0.0 shape: dependency properties, routed events, attached accessors, constructors and automation peers are wired, generated by `tools/MissingApiInventory --skeleton`. Dependency properties still carry default metadata, and members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

Ported from WPF 11.0.0 and tested so far: the descriptions of group and control sizes (`RibbonControlSizeDefinition`, `RibbonGroupSizeDefinition`, `RibbonGroupTemplateSizeDefinition`, their base and their collections) with the defaults, the width validation and the typed copies of WPF; `StarLayoutInfo` with its validation and its coercion to the smallest width; the event data `RibbonDismissPopupEventArgs`, `RibbonQuickAccessToolBarCloneEventArgs` and `ActivatingKeyTipEventArgs`, which carry their routed events and reach handlers of their own delegate types; and `RibbonCommands` with the names and the neutral texts of WPF. `RibbonControlService` is ported with its attached properties and its dismiss popup event: a control without a size gets a shared frozen default size that shows the images and the label it has, a control with a command is identified by that command in the quick access toolbar, the ribbon is inherited down the tree, and the read-only properties are set through keys. Where it asks the ribbon group of a control to compute its sizes again, the group so far only coerces its size definitions and asks for a new layout; applying a size to the controls arrives with `RibbonGroup`. `RibbonScrollButtonVisibilityConverter` shows a scroll button while the content can be scrolled its way. `RibbonTwoLineText` is ported with the text properties it shares with `TextBlock`, its path and its two-line mode: with two lines the text is broken at the line break of the available width, or spread evenly over two lines when it fits; with one line all of it goes on the second line next to the path. Its default style and template are the ones of WPF's theme, built in code instead of being read from a theme dictionary, which RPF does not have; the same holds for every ribbon control that follows. `RibbonSeparator` is ported with its label, its ribbon, the shared size scope it takes from its visual parent, its automation peer and its default style: with a label it shows the label in a border, without one it is a line over a white highlight, and it takes its background and the brush of its border from its ribbon. The default styles carry the high contrast variants of the theme and switch to them while `SystemParameters.HighContrast` is on. `RibbonControl` hands its size and its placement down to its content, takes the widths its size gives in pixels, and answers UI Automation for the position of its item in the set of items. `RibbonContentPresenter` hands the ribbon, the size and the placement of the container down to the element that shows the content, and takes them back when the content leaves; it follows that element as its visual child, because RPF presents content that is an element without a data template. `RibbonControlGroup` lays its items out side by side in `RibbonControl` containers, gives them its size, computes its default size from the controls it shows, and has the default style of WPF's theme; its automation peer is a group whose items are list items. `RibbonToolTip` is ported with its header and footer, the ribbon it takes from its placement target, its default style and template, and its placement: below the target, or below the ribbon for a control in a ribbon group, with the place above as the fallback. Opening it in a shown window is tested with a window host that needs no operating system window. The assembly references `PresentationFramework.Classic` for the shadow of the tooltip, as WPF's does. `KeyTipService` is ported with its scopes, its key tip mode (entered with Alt or F10, typed key tips with exact and partial matches, Escape to go back a scope), the automatically generated key tips and the adorners that show a `KeyTipControl` at the place the activating event chooses; `KeyTipControl` has the default style of the theme. Three things of the host limit it for now: a window has no adorner layer of its own, so key tips are drawn only for content inside an `AdornerDecorator` (they can still be typed without one); the host delivers keys only while an element of the window has the keyboard focus; and there is no system beep outside Windows. Leaving the mode when the window is deactivated, and the clipping of key tips inside a scroll viewer, are ported but not exercised by tests. `RibbonMenuItemsPanel` stacks the items of a ribbon menu, measures the elements registered for star layout a second time with an equal share of the height the other items leave, arranges them over that share, drops a provider whose element is no longer a child, and tells the ribbon menu item or menu button whose items it hosts that it is the host. `RibbonButton` is ported with its properties, its default style and template with the size, state and high contrast triggers of the theme, the ribbon tooltip built from its tooltip properties, the click that dismisses popups, its key tip and its placement, the focus cues, its automation peer and the default context menu of a ribbon control. `RibbonContextMenu` is ported with the menus a ribbon control, a control in the quick access toolbar, a gallery and the ribbon itself get by default (one of each for a thread), whose items follow the placement target of the menu; its containers (ribbon menu items, separators with the separator style of the menu, galleries, or what a container template gives); the ribbon menu items panel as its items host; the dismissal of the popups around its placement target when it closes, which Escape and a click through leave open; and the default style of the theme with its high contrast variant. Two things around it are not there yet: the commands of the default menus are handled by `Ribbon` and `RibbonQuickAccessToolBar`, so the items stay disabled until those are ported; and `RibbonMenuItem` still behaves as a plain menu item. A menu taller than its screen scrolls with the scroll buttons of the `MenuScrollViewer` theme style, as in WPF. `RibbonToggleButton`, `RibbonCheckBox` and `RibbonRadioButton` are ported the same way as `RibbonButton`, each with its default style and template, the checked state and its brushes, the ribbon tooltip, the click that dismisses popups, its key tip and its placement, the focus cues, its automation peer and the default context menu of a ribbon control; the check box also has its box with the check mark, which fades in and out through the enter and exit actions of its checked trigger. `RibbonTextBox` and its automation peer are ported on the text box of RPF, which shows its text inside the template part `PART_ContentHost` of its default template (see `docs/textbox-content-host.md`): the image, the label and the box with the width `TextBoxWidth`, the layouts of the sizes including the star width, the mouse over, focus (which uses the mouse over brushes, as in WPF), disabled, control group and high contrast states, the command that the Enter key runs and that disables the text box while it cannot run, the ribbon tooltip, the key tip and its placement, the default context menu and the invoke pattern of the peer; the Enter key handler calls `OnKeyDown` of the base class where WPF calls `OnKeyUp`, because the text box of RPF edits in its key down handler, and the opaque rectangles that the style of the scroll viewer of WPF draws behind the text are not drawn because the border of the box paints the same background. `RibbonWindowSmallIconConverter` picks the frame of an icon that matches the small icon size best, by the rules Windows uses, and draws other images at that size; reading the color depth of the desktop uses the functions of Windows and runs on Windows only, so on other systems the depth of 32 bits is used and the Windows branch is not tested, `ConvertBack` throws `NotSupportedException` where WPF throws `NotImplementedException`, and the frames of a multi-frame image are searched only as far as the image decoder of the host decodes them. The interfaces and delegates of the assembly have no behavior of their own and match WPF. The texts are the neutral ones; WPF's localized resources are not carried.

- `System.Windows.Automation.AndCondition` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Automation` (class) - 16 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.AutomationElement` (class) - 95 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.AutomationElement+AutomationElementInformation` (struct) - 24 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.AutomationElementCollection` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.AutomationFocusChangedEventArgs` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.AutomationFocusChangedEventHandler` (delegate) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.BasePattern` (class) - 1 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.CacheRequest` (class) - 14 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ClientSettings` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Condition` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.DockPattern` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.DockPattern+DockPatternInformation` (struct) - 1 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ExpandCollapsePattern` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ExpandCollapsePattern+ExpandCollapsePatternInformation` (struct) - 1 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.GridItemPattern` (class) - 8 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.GridItemPattern+GridItemPatternInformation` (struct) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.GridPattern` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.GridPattern+GridPatternInformation` (struct) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.InvokePattern` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ItemContainerPattern` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.MultipleViewPattern` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.MultipleViewPattern+MultipleViewPatternInformation` (struct) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.NotCondition` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.OrCondition` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.PropertyCondition` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.RangeValuePattern` (class) - 10 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.RangeValuePattern+RangeValuePatternInformation` (struct) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ScrollItemPattern` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ScrollPattern` (class) - 14 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ScrollPattern+ScrollPatternInformation` (struct) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.SelectionItemPattern` (class) - 11 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.SelectionItemPattern+SelectionItemPatternInformation` (struct) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.SelectionPattern` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.SelectionPattern+SelectionPatternInformation` (struct) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.SynchronizedInputPattern` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TableItemPattern` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TableItemPattern+TableItemPatternInformation` (struct) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TablePattern` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TablePattern+TablePatternInformation` (struct) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Text.TextPatternRange` (class) - 19 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TextPattern` (class) - 41 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TogglePattern` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TogglePattern+TogglePatternInformation` (struct) - 1 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TransformPattern` (class) - 9 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TransformPattern+TransformPatternInformation` (struct) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.TreeWalker` (class) - 17 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ValuePattern` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.ValuePattern+ValuePatternInformation` (struct) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.VirtualizedItemPattern` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.WindowPattern` (class) - 14 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.WindowPattern+WindowPatternInformation` (struct) - 6 members (partial: declared; behavior not implemented)

## ReachFramework.dll

Declared but not yet implemented: 2 types, 15 members.

Every type and member below is now declared with the WPF 11.0.0 shape, generated by `tools/MissingApiInventory --skeleton`. Members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

WPF builds PresentationFramework, ReachFramework and System.Printing as a reference cycle. RPF builds it in two stages. `src/RPF.ReachFramework` builds the first-stage assembly PresentationFramework compiles against; it leaves out `src/RPF.ReachFramework/Framework/` (`XpsSerializerFactory`, the code that writes document objects for the XPS serialization managers, the XPS type converters, `XpsDocument.GetFixedDocumentSequence` and `XpsDocument.CreateXpsDocumentWriter`), which needs PresentationFramework or System.Printing types. The serialization managers themselves are declared in the first stage, so System.Printing can compile against them; there they have no writer and refuse to serialize. `src/RPF.ReachFramework/FirstStage/` holds the parts of partial types that only the first stage builds. `src/RPF.ReachFramework.Full` compiles the same sources with that folder against PresentationFramework and produces the complete assembly with the same identity. The `RPF.ReachFramework` package and the SDK source mode ship the complete assembly, and `tests/RPF.Printing.Tests` runs against it. A project that references PresentationFramework alone runs with the first-stage assembly.

The print system exceptions (`PrintSystemException` and its six derived types) and the three XPS exceptions are implemented. Their messages come from the WPF resource keys. A Win32 error code is described by the operating system on Windows and from a built-in English table of the common print codes elsewhere; other Win32 codes read "Unknown Win32 error". Text that is not a resource key is kept as the message, where WPF fails.

`XpsPackagingPolicy` writes the parts a serializer acquires into an `XpsDocument` and commits each part when its last user releases it. With a `PackageInterleavingOrder` other than `None` it holds committed parts back until the serialization manager signals that the font subsets are complete; that signal arrives with `XpsSerializationManager`.

`XpsSerializationManager` replays every visual of a page into a drawing recorder and writes the recorded commands as fixed page markup. Brush coordinates are converted to page units, a bitmap is written once for a document as a PNG part, and a white or transparent page background is left out, as in WPF. Where WPF fails with a null reference for a null packaging policy, RPF throws `ArgumentNullException` from the constructor. A paginator that never reports a valid page count ends at the first missing page. A glyph run is written as a `Glyphs` element whose entries name only what differs from its text and font. Its font is written as an obfuscated part: the used glyphs when the embedding rights allow a subset, the whole font when they forbid subsetting, and marked restricted for the document when they allow only preview and print. The font subsetting policies decide when a font part is written (after pages, after documents, or once for the sequence) and when an interleaving packaging policy writes its parts. A font whose rights allow no embedding or only bitmaps is drawn as outlines, where WPF draws an image. To keep the run, `DrawingContext.DrawGlyphRun` records it with the outline geometry it draws.

`ColorTypeConverter`, `FontTypeConverter` and `ImageSourceTypeConverter` convert a color to its markup text and a glyph run or a bitmap to the name of its font or image part, through the serialization manager their context provides. They differ from WPF where WPF throws `NotImplementedException`: `ColorTypeConverter.ConvertFrom` parses color text, the other two `ConvertFrom` methods throw `NotSupportedException`, and `GetProperties` is inherited and lists the properties. A value of the wrong type gives `ArgumentException` and a context without a manager gives `XpsSerializationException`, where WPF fails with a cast or null reference. A bitmap is always stored as PNG and shared within a document by reference; WPF keeps the original JPEG, TIFF or HD Photo data and shares by content.

`XpsSerializationManagerAsync` writes one page for each piece of background work of the dispatcher of the thread that created it, and reports the end, a cancellation or a failure through `XpsSerializationCompleted`. It writes what `XpsSerializationManager` writes, so the content that manager leaves out is left out here too. WPF splits the work below the level of a page; RPF's smallest piece is a page.

`XpsSerializerFactory` creates a writer that writes one document, or a batch of visuals, as an XPS package into a stream and closes the package when the write has ended. It names this project as the maker of the serializer, where WPF names Microsoft. The collator of the writer closes the package when its batch ends; in WPF that package is never closed.

- `System.Printing.Interop.PrintTicketConverter` (class) - 7 members (partial: the settings in the public part of a DEVMODE are converted to and from a print ticket in managed code, the same on every platform; the converter asks no printer driver, so a DEVMODE starts with no field set instead of from the user or printer defaults, a printer that does not exist is not reported, and the driver-private part of a DEVMODE is neither read nor embedded in the print ticket)
- `System.Windows.Xps.Serialization.XpsSerializationManager` (class) - 8 members (partial: sequences, documents, pages, paginators and visuals are written with their print tickets and progress events, in batch mode too; page content is written as paths, glyphs and canvases with solid, gradient, image and visual brushes; glyph runs are written as text with obfuscated font parts; text that is not drawn as a glyph run, such as `TextBlock` text in a platform font, is not written, and hyperlinks inside flow content, effects, video and three-dimensional content are left out)

## System.Printing.dll

Declared but not yet implemented: 7 types, 248 members.

Every type and member below is now declared with the WPF 11.0.0 shape, generated by `tools/MissingApiInventory --skeleton`. Members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

`XpsDocumentWriter`, `VisualsToXpsDocument` and the six `PrintQueue.CreateXpsDocumentWriter` overloads need PresentationFramework types, so their source sits in `src/RPF.System.Printing/Framework/`. `src/RPF.System.Printing` builds the first-stage assembly without that folder, and `src/RPF.System.Printing.Full` builds the complete assembly with the same identity, in the same way as ReachFramework; `src/RPF.System.Printing/FirstStage/` holds the parts of partial types that only the first stage builds. `PrintDialog` is in PresentationFramework and so compiles against the first stage: it prints through two internal entry points of `PrintQueue`, which the complete assembly implements with an `XpsDocumentWriter` and the first stage refuses with `NotSupportedException`. The window of `ShowDialog` is built in code from RPF controls. It lists the local print queues and the connections of the user, shows the state, the location and the comment of the selected printer, and takes the pages and the copies. Print and Apply return a print ticket for the chosen printer that `MergeAndValidatePrintTicket` made valid, with the copies and the collation of the user; a choice that is not valid keeps the dialog open and says why. The controls carry names for automation. RPF windows do not size themselves to their content yet, so the dialog sets its own size. The five `PrintQueue.CreateXpsDocumentWriter` overloads that take no print queue show this dialog, as in WPF: when the user prints they return a writer for the chosen print queue that supplies the print ticket of the user once, for the sequence or the first document, and hand back the page size, the area the printer can print on and the page choices; when the user cancels they return null and change nothing.

`XpsDocumentWriter` writes one document, page, visual, paginator or XPS file into an `XpsDocument`, at once or in the background, and `VisualsToXpsDocument` writes a batch of visuals as the pages of one document. Both report progress, completion and print ticket requests with the position of each part, as in WPF. `PrintQueue.CreateXpsDocumentWriter(PrintQueue)` creates a writer that prints: every write, batch or background write is one print job whose document is an XPS package, named after `CurrentJobSettings.Description` (or `Xps Document`), started with the print ticket of the write, given up when the write fails, is canceled or `PrintingIsCancelled` is set, and reported through `WritingCancelled`. The notification levels that pass a file on unchanged add it to the queue as a fast-copy job; a writer of a document throws `NotSupportedException` for them, as in WPF. A queue that takes no XPS gets its pages drawn into a PDF document when the rendering host registered a writer for one, as described with the CUPS print system below; without such a writer it gets XPS. Two failures have RPF wording because WPF's resources hold no text for them: a file without a fixed document sequence, and a batch that is ended before anything was written.

The `System.Printing.IndexedProperties` types are implemented for properties that code creates and fills itself: names, typed values with the WPF type filtering, conversions, disposal and `PrintPropertyDictionary`. A property also reports each new value to the print system object that owns it, and tells a value the caller stored (the property is changed and waits for `Commit`) from a value the print system supplied (`IsInitialized`). Where WPF fails with a null reference (a null name, a null value for the enumeration, date and print system object properties, or `SetProperty` for a name the dictionary does not hold), RPF throws `ArgumentNullException` or `ArgumentException`.

`PrintSystemObject` holds the name and the property collection of every print system object: its name property is linked to `Name`, an object created with `LoadUninitialized` has no collection, and disposal releases the collection. `PrintDriver`, `PrintPort`, `PrintProcessor`, `PrintJobSettings` and `PrintDocumentImageableArea` are the values a print queue hands out; like in WPF they belong to the thread that created them and reject calls from another thread with `InvalidOperationException`. RPF compares managed thread identifiers for that instead of creating a dispatcher. `PrintSystemObject.Initialize` creates the property collection of an uninitialized object, where WPF fails with a null reference. The print servers and queues below are written against an internal print system interface (`src/RPF.System.Printing/Spooling/`): a spooler with its servers and queues, which reports refusals with the Win32 error codes WPF puts in its exceptions. One implementation exists so far, a spooler inside the process that starts without queues, keeps installed queues and their settings in memory, and enforces the access a server or queue was opened with (administering needs `AdministrateServer` or `AdministratePrinter`). The implementations for CUPS and for the Windows spooler are written, but neither has been verified against a real print system, which is why these entries stay in the list. The CUPS one is written and connected, but untested against a real server: `src/RPF.System.Printing/Spooling/Ipp/` speaks the Internet Printing Protocol in managed code, so that Linux and macOS need no native library. It lists the printers and the default printer of a CUPS server, reads the attributes, the state and the capabilities of a printer, changes, pauses, resumes, adds and removes printers (which the server allows administrators only), and creates, sends, lists, holds, releases, restarts and cancels jobs with the settings of their print tickets. Its requests travel as HTTP through the socket CUPS creates on the machine (`/run/cups/cups.sock`, or `/private/var/run/cupsd` on macOS) or to the server the `CUPS_SERVER` variable names, and a challenge for peer credentials on the socket is answered with the name of the user. On Linux and macOS this is the print system of a process when such a server is found; else, and on Windows, the print system is the spooler inside the process, which has no print queues. It is tested against a CUPS server inside the test process only, through a TCP port and a Unix domain socket, never against a real one. A CUPS printer takes no XPS. For a queue that takes no XPS, `XpsDocumentWriter` lays its documents out as for XPS and hands the pages to the document writer the rendering host registered in `ImageServices.VisualDocumentWriterFactory`, a service RPF adds to PresentationCore. The Skia host registers a writer that draws the pages into a PDF document with vector shapes and embedded fonts, so text that the XPS writer leaves out is printed. Such a write asks for the same print tickets and reports the same progress as an XPS write, in batches and in the background too. Only the print ticket given to the write reaches the job; a print ticket for a document or a page decides no more than the size of a page that has none. `Write(path)` without notifications draws the pages of the file for such a queue, where WPF fails because the printer cannot take the file as it is. While no writer is registered the queue gets XPS, which CUPS refuses unless it has a filter for it. A CUPS server has none of the Windows print server settings, no per-user connections, no driver and print processor names to set, and no renaming; the print ticket of the user is kept for the process only.

The print system of Windows is written and is the default on Windows, but it has not been run there: it compiles on Linux, and its logic is tested against a spooler inside the test process (`src/RPF.System.Printing/Spooling/WinSpool/`). The calls to `winspool.drv`, GDI and the XPS print API are source-generated P/Invokes behind one interface, and the structures of the spooler are read at offsets the tests check on a 64-bit machine. It lists the printers of this machine, the connections of the user and the printers of another server, keeps the default printer, adds and removes connections, reads and writes the values of a printer and the named settings of a print server, pauses, resumes and purges printers, installs and removes printers, and lists, pauses, resumes, restarts and removes jobs. The capabilities of a printer come from what its driver answers to `DeviceCapabilities` and from the device context of the printer for the margins; the default print ticket comes from the default DEVMODE of the printer, and a new default is written back as a DEVMODE. A print job is an XPS document handed to the XPS print API, which converts it for a printer whose driver takes no XPS; the job is known to the spooler from its start and its document is handed over when the job ends. The pages of a write are drawn into that document by the rendering host when it registered a writer that can make XPS, which the Skia host can on Windows only; otherwise the queue gets the XPS package RPF writes itself. `PrintQueue.IsXpsDevice` tells whether the driver is an XPS driver. The print ticket of the user is kept for the process only, the settings dialog of a printer driver is not shown, and print tickets carry the settings a DEVMODE has a public field for.

Where RPF differs from WPF on purpose in these types: a property the caller changed is not overwritten by a later read, only by `Refresh` (WPF reads a property that was never read before and so loses the change); a setter reads the current value before it compares, so assigning the default value of a type to a setting that was never read is written (WPF ignores it); a committed property counts as supplied by the print system; `PrintServer.DeletePrintQueue` returns false where WPF lets an internal exception escape; disposing a `PrintQueueCollection` from another thread does not throw; null servers, filters and queues fail with `ArgumentNullException` where WPF fails with a null reference; and `PrintTicket` properties notice a ticket changed in place by comparing its markup on `Commit`. `PrintServer.SubSystemVersion` is zero, as in WPF, because no print server setting backs it.

`PrintQueue.GetPrintCapabilities` and `MergeAndValidatePrintTicket` ask the print system, as WPF asks the printer driver. For the spooler inside the process, and for any spooler that describes its printers as features and options, RPF does this in managed code (`src/RPF.System.Printing/Spooling/Schema/`): it writes the print capabilities in the layout WPF writes, copies the settings of the delta ticket over the base ticket, leaves out settings of a wider level than asked for, replaces an option or a copy count the printer does not have and reports that as a resolved conflict, and gives every feature of the printer its default option, so the result is a complete print ticket. A feature the printer does not describe is kept as it is. Display names of features and options are not written. The printers of the spooler inside the process are generic: the common media sizes printed edge to edge (A4 or Letter first, by the region of the user), both orientations, color, duplex, collation, 600 dpi and up to 9999 copies.

Print jobs follow WPF: `PrintQueue.AddJob` starts a job whose document the caller writes to `PrintSystemJobInfo.JobStream`, or copies an XPS file to a queue that takes XPS documents; `PrintQueueStream` hands data to the queue page by page or on close, gives a job up when nothing is left to hand over or printing was canceled, and reports a canceled job with `PrintingCanceledException`. The spooler inside the process prints nothing: an ended job waits in its queue with its document until it is canceled or the queue is purged. Differences from WPF: once a job was given up because it was canceled, closing its stream does not fail a second time; `PrintJobInfoCollection` reads all properties of each job whatever the filter says; a null queue or progress argument fails with `ArgumentNullException`; and reading the stream of an ended job fails with `ObjectDisposedException` where WPF fails with a null reference.

- `System.Printing.LocalPrintServer` (class) - 15 members (partial: the default print queue and the connections work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintJobInfoCollection` (class) - 5 members (partial: lists the jobs of a queue against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintQueue` (class) - 111 members (partial: the properties, the status, the print tickets as properties, `Commit`, `Refresh`, `Pause`, `Resume` and `Purge` work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows; adding, getting and listing jobs, the capabilities and the print ticket merge work the same way; `CreateXpsDocumentWriter(PrintQueue)` prints to the queue, and the 5 `CreateXpsDocumentWriter` overloads that first show a print dialog print to the queue the user chose)
- `System.Printing.PrintQueueCollection` (class) - 8 members (partial: lists the queues of a print server by kind against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintQueueStream` (class) - 21 members (partial: starts, spools, commits and ends a job against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintServer` (class) - 49 members (partial: the settings, `Commit`, `Refresh`, and installing, opening, listing and removing queues work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)
- `System.Printing.PrintSystemJobInfo` (class) - 39 members (partial: the values, the status flags, `Refresh`, `Pause`, `Resume`, `Restart` and `Cancel` work against the print system interface; the printers of a CUPS server on Linux and macOS are reached, untested against a real server; the printers of Windows are reached through the Windows spooler, which compiles but has not been run on Windows)

## System.Windows.Controls.Ribbon.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 57 types, 1137 members.

Every type and member below is now declared with the WPF 11.0.0 shape: dependency properties, routed events, attached accessors, constructors and automation peers are wired, generated by `tools/MissingApiInventory --skeleton`. Dependency properties still carry default metadata, and members whose behavior cannot be derived from metadata throw `NotSupportedException`. An entry stays here until its behavior is ported and tested.

- `System.Windows.Automation.Peers.RibbonApplicationMenuAutomationPeer` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonAutomationPeer` (class) - 11 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonComboBoxAutomationPeer` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonContextMenuAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonContextualTabGroupAutomationPeer` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonContextualTabGroupDataAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonContextualTabGroupItemsControlAutomationPeer` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGalleryAutomationPeer` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGalleryCategoryAutomationPeer` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGalleryCategoryDataAutomationPeer` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGalleryItemAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGalleryItemDataAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGroupAutomationPeer` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGroupDataAutomationPeer` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonGroupHeaderAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonMenuButtonAutomationPeer` (class) - 9 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonMenuItemAutomationPeer` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonMenuItemDataAutomationPeer` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonQuickAccessToolBarAutomationPeer` (class) - 9 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonSplitButtonAutomationPeer` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTabAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTabDataAutomationPeer` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTabHeaderAutomationPeer` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTabHeaderDataAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTabHeaderItemsControlAutomationPeer` (class) - 2 members (partial: declared; behavior not implemented)
- `System.Windows.Automation.Peers.RibbonTitleAutomationPeer` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonContextualTabGroupsPanel` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonGalleryCategoriesPanel` (class) - 32 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonGalleryItemsPanel` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonGroupItemsPanel` (class) - 7 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonGroupsPanel` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonQuickAccessToolBarOverflowPanel` (class) - 3 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonQuickAccessToolBarPanel` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonTabHeadersPanel` (class) - 34 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonTabsPanel` (class) - 30 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Primitives.RibbonTitlePanel` (class) - 5 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.Ribbon` (class) - 91 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonApplicationMenu` (class) - 26 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonApplicationMenuItem` (class) - 10 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonApplicationSplitMenuItem` (class) - 10 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonComboBox` (class) - 41 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonContextualTabGroup` (class) - 19 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonContextualTabGroupItemsControl` (class) - 9 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonFilterMenuButton` (class) - 4 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonGallery` (class) - 131 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonGalleryCategory` (class) - 25 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonGalleryItem` (class) - 66 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonGroup` (class) - 66 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonMenuButton` (class) - 103 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonMenuItem` (class) - 85 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonQuickAccessToolBar` (class) - 26 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonSplitButton` (class) - 54 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonSplitMenuItem` (class) - 30 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonTab` (class) - 35 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonTabHeader` (class) - 35 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonTabHeaderItemsControl` (class) - 6 members (partial: declared; behavior not implemented)
- `System.Windows.Controls.Ribbon.RibbonWindow` (class) - 2 members (partial: declared; behavior not implemented)

## PresentationFramework.Aero.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`. State changes are drawn immediately; the fade animations WPF plays between states when client area animation is available are not reproduced.


## PresentationFramework.Aero2.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented. It compiles the same sources as `PresentationFramework.Aero.dll`, which `tests/RPF.Themes.Tests` exercises through the Aero assembly. State changes are drawn immediately; the fade animations WPF plays between states when client area animation is available are not reproduced.


## PresentationFramework.AeroLite.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`: `DataGridHeaderBorder` draws the flat fills, the one pixel separators and the black sort arrow of the theme, and `ScrollChrome` draws a scroll bar thumb as a bordered flat fill with three gripper lines.

## PresentationFramework.Classic.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`. `ClassicBorderDecorator` draws every border style of the theme: the raised, sunken, etched, thin and alternative bevels, the separator lines, the four tab shapes and the ring of a radio button. It uses the shades of the system, or shades it derives from a solid background with the single precision arithmetic of WPF, draws a plain border for a border brush of its own, and leaves pixel snapping guidelines at the edges of its lines. `DataGridHeaderBorder` draws a raised face in the system colors, sunken while pressed, whose edge towards the next header is drawn only with a separator brush, and a sort arrow at its far end; its face follows `SystemColors.ControlBrushKey` through a resource reference, as in WPF.

## PresentationFramework.Luna.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`.

`DataGridHeaderBorder` draws a soft gradient with a gripper towards the next header, a tab along the far edge under the pointer, a sunken look while pressed and a sort arrow at the far end. A selected header always gets the lighter fill; WPF keeps whichever fill it drew first for every header that is neither pressed nor under the pointer, so there the fill of a selected header depends on what was drawn before it. Its `ThemeColor` selects the blue, the olive or the silver color scheme.

`BulletChrome` draws a check box with a fill inside a border, a green check mark or indeterminate mark that darkens while pressed, and an orange glow under the pointer; when round, a radio button with a round face and a green dot. A disabled bullet is white with a gray border and a gray glyph. A border that is not one unit thick is filled as a frame and moves the check mark with it, and the check mark is mirrored in a right to left layout.

`ButtonChrome` draws a soft outer highlight, a rounded fill with shades along its lower and right edge, a ring for the button under the pointer and for the default button, a sunken look while pressed, a plain fill with a gray border while disabled, and a rounded border in the border brush. Its `ThemeColor` selects the colors of the blue, the olive or the silver color scheme; only the silver one replaces the fill of the button under the pointer.

`ScrollChrome` draws a rounded two line frame around a soft fill, above a shadow, with four gripper lines and their shadows on a thumb and an arrow in the middle of an arrow button that shrinks with the button. Its `ThemeColor` selects the colors of the blue, the olive or the silver color scheme for every state. Without `HasOuterBorder` the blue and the olive scheme draw neither the white outer line nor the shadow; the silver scheme always draws its outer line and has a shadow only while disabled, as in WPF. Padding that nothing set is not applied.

## PresentationFramework.Royale.dll

Missing types: 0. Missing members: 0. Declared but not yet implemented: 0 types, 0 members.

Every public type of this assembly is implemented and tested in `tests/RPF.Themes.Tests`.

`DataGridHeaderBorder` draws a soft gradient with a gripper towards the next header, a tab along the far edge under the pointer, a sunken look while pressed and a sort arrow at the far end. A selected header always gets the lighter fill; WPF keeps whichever fill it drew first for every header that is neither pressed nor under the pointer, so there the fill of a selected header depends on what was drawn before it.

`ButtonChrome` draws a rounded fill with shades along its edges, a ring for the button under the pointer and for the default button, a sunken look while pressed, a white fill with a gray border while disabled, and a rounded border in the border brush.

`ScrollChrome` draws a rounded two line frame around a soft fill, four gripper lines with shadows on a thumb, and an arrow in the middle of an arrow button that shrinks with the button. Padding that nothing set is not applied, and `HasOuterBorder` changes nothing, as in WPF.

`BulletChrome` draws a check box with a fill inside a border, a green check mark or indeterminate mark that darkens while pressed, and an orange glow under the pointer; when round, a radio button with a round face and a green dot. A disabled bullet is white with a gray border and a gray glyph. A border that is not one unit thick is filled as a frame and moves the check mark with it, and the check mark is mirrored in a right to left layout.

## Assemblies added but not yet shipped

`System.Windows.Presentation` (`DispatcherExtensions`, `TaskExtensions`), `PresentationUI` and `UIAutomationClientSideProviders` now exist as projects and match the WPF 11.0.0 declarations. They are not packable yet: they still have to be added to the release package set (`tools/Release.cs`, `tools/InspectPackages.cs`, the release tests) and to the `RPF.Sdk` package references. `RPF.Ribbon` is packaged but `RPF.Sdk` does not reference it either, so a migrated project that uses the Ribbon must add that package reference itself until the SDK does.

- `UIAutomationClientsideProviders.UIAutomationClientSideProviders` (class) - 0 members (partial: `ClientSideProviderDescriptionTable` is empty because the Win32 control proxies it lists in WPF do not exist on a portable platform)

`WindowsFormsIntegration` is out of scope: RPF targets pure WPF applications and does not host Windows Forms content.

## Declared-shape differences in the core assemblies

These types exist in RPF but differ from the WPF 11.0.0 reference declaration. Each remains until the declaration matches and tests pass.

- PresentationCore: `System.Windows.DataObject` - interface: `System.Runtime.InteropServices.ComTypes.IDataObject`
- PresentationCore: `System.Windows.Media.Imaging.BitmapSource` - kind: `expected abstract class, found class`
- PresentationCore: `System.Windows.Media.Visual` - member: `P System.Windows.DependencyObject VisualParent[] get ~protected`
- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - kind: `expected abstract class, found class`
- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - modifier: `C .ctor(System.Windows.Controls.ItemsControl) ~protected`
- PresentationFramework: `System.Windows.Automation.Peers.ItemsControlAutomationPeer` - modifier: `M System.Windows.Automation.Peers.ItemAutomationPeer CreateItemAutomationPeer(System.Object) ~protected abstract`
- PresentationFramework: `System.Windows.Controls.FlowDocumentPageViewer` - partial: `Selection` returns a selection that code can read and change; it is not drawn and pointer input does not change it
- PresentationFramework: `System.Windows.Controls.Primitives.DocumentPageView` - modifier: `M System.Void Dispose() ~protected`
- PresentationFramework: `System.Windows.Controls.Primitives.DocumentPageView` - modifier: `P System.Boolean IsDisposed[] get ~protected`
- PresentationFramework: `System.Windows.Data.CollectionContainer` - modifier: `E System.Collections.Specialized.NotifyCollectionChangedEventHandler CollectionChanged ~protected`
- PresentationFramework: `System.Windows.Data.CollectionContainer` - modifier: `M System.Boolean ReceiveWeakEvent(System.Type,System.Object,System.EventArgs) ~protected virtual`
- PresentationFramework: `System.Windows.Data.CompositeCollection` - modifier: `E System.Collections.Specialized.NotifyCollectionChangedEventHandler CollectionChanged ~protected`

## Type forwards

WPF forwards these types from the listed assembly. RPF defines each type elsewhere but the listed RPF assembly does not forward it, so source builds are unaffected while assemblies compiled against WPF cannot bind to them.

- WindowsBase: 46 types
- System.Xaml: 2 types
- PresentationCore: 3 types
- PresentationFramework: 6 types
