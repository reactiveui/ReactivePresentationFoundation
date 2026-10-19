# Print-system properties-changed payload validation — 19 October 2026

Status: **BOUNDED ACCEPT** the passive `System.Printing.PrintSystemObjectPropertiesChangedEventArgs` contract on exact technical successor `ee3bcf21ec3a3db774b7151cdf51ac89c68c8c81`. This dossier accompanies the [consumer guide](../../print-system-object-properties-changed-event-args.md) and does not widen the accepted implementation scope.

## Accepted contract

The type is a public, unsealed, nongeneric `EventArgs` subclass physically owned by strong-named `System.Printing, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`. It directly implements `IDisposable`. Its public `(StringCollection events)` constructor stores the exact nullable-oblivious reference in the canonical mutable private field `propertiesNames`; the public getter-only, nonvirtual `PropertiesNames` property returns it. Null, empty collections, and later caller mutation are preserved without validation or copying.

The parameterless public `Dispose()` is the final virtual `IDisposable` slot. It calls the protected virtual `Dispose(bool A_0)` with `true`, then `GC.SuppressFinalize(this)` and `GC.KeepAlive(this)`. The portable base `Dispose(bool)` body is empty, so the base carrier releases no resource, does not clear the collection, and accepts repeated calls. Derived overrides remain observable on every public disposal call.

The class declares no event. RPF supplies no `PrintSystemObject` notification producer, property watcher, printer discovery, queue or job monitoring, spooler or driver integration, interop callback, native printing operation, or Windows execution result through this slice.

## WPF 10.0.13 authority

The reviewed technical record pins dotnet/wpf release `v10.0.13` at commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Its retained source excerpts cover the C++/CLI declaration and implementation and the generated public reference declaration.

| Authority | Exact asset | SHA-256 |
| --- | --- | --- |
| Official reference | Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0/System.Printing.dll` | `900ccf8ed04f6b0e492a1317b7917a9c59506509e23b80aa45e711b5502696fa` |
| Official runtime package | Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Official runtime | `runtimes/win-x64/lib/net10.0/System.Printing.dll` | `baec1c6144c22e1caf67143530ee637aa85a87e6922a6d868e61393f211a679f` |
| Candidate product source | `PrintSystemObjectPropertiesChangedEventArgs.cs` | `255965244ff99e2466e0b4ac56568fcd89662b6a412bc0488018e2f3ce837f83` |

The reference assembly and candidate accessible contracts compare exactly across all 39 scalar leaves: owner, type flags, base, interface, constructor, parameter names and flags, property, methods, virtual slots, and attributes. The metadata validator rejects a mutation to each leaf. The official runtime and candidate both retain one mutable private `StringCollection` field, store and return that field, and call `Dispose`, `SuppressFinalize`, and `KeepAlive` in the public disposal path.

The official C++/CLI runtime additionally has a private inaccessible destructor, a branch-bearing protected disposal body, and a marshal descriptor on the protected Boolean parameter. These implementation-profile details are absent from the official reference contract. The candidate follows the accessible reference metadata and preserves the runtime-observable storage, getter, and public disposal call sequence while using an empty portable protected hook.

## Reviewed technical packet and integrated subset

The supplied `rpf-print-system-object-properties-changed-v4000-16543279.tar.gz` has SHA-256 `82e682a74e41b93010446d9ef7c38bff5a7303ba47c4da60059ae2aa32fb5969`. It contains 33 regular source, documentation, and evidence files, no symbolic links, and no binary files. Its self-excluding 32-entry ledger has SHA-256 `16aef27b7407e484a2286254cf333f5b324482fcc3859011732308caf8ea00c4`; every entry verifies against both the archive and the detached private worktree on exact base `165432794b4c664107bc96f2f4bae8ed197c8478`.

Main integrates a deliberate 31-path subset in commit `ee3bcf21ec3a3db774b7151cdf51ac89c68c8c81`, tree `7cd57fd05ea50dfdf2ad3853547c0814fcf7b16c`, whose exact parent is Calendar documentation commit `a55118625e372ca9880f128359d14b043cad865c`. The omitted `Metadata.csproj` and `Program.cs` comprise a disposable verifier executable whose conclusions remain in `records/metadata-validation.json`; they lack a whole-file coverage receipt.

Four retained text excerpts—one selected C++/CLI declaration and the candidate, reference, and runtime IL listings—are byte-identical to the reviewed inputs after trailing whitespace is removed. The integrated authority record names that normalization, the technical README records the subset, and the checksum ledger is regenerated for the 31 paths. All 30 self-excluding integrated entries verify; the integrated ledger itself has SHA-256 `c4970bf4b7d6865472d4f609f3de4c598cb8007a253284bb78d58d8bf6aedcc4`.

## Retained technical results

| Gate | Result |
| --- | --- |
| Production owner builds | `net8.0`, `net9.0`, `net10.0`, and `net11.0` pass with 0 warnings and 0 errors |
| Focused execution | 5/5 pass with no failures or skips |
| Whole new production file | 9/9 executable lines, 100%; no executable branch denominator |
| Accessible metadata | Official reference and candidate match exactly across all 39 scalar leaves; 39/39 coherent leaf mutations are rejected |
| Runtime storage and public disposal path | Mutable private field, constructor store, getter load, and the three public-disposal calls match the retained runtime guidance |
| Source callers | Four framework builds complete with 0 warnings and 0 errors; all four runs pass |
| Genuine-reference caller | Compiles against the official 10.0.13 reference assembly and runs unchanged against the candidate |
| Isolated package caller | `RPF.System.Printing/10.0.13-passive4000` restores, builds, and passes on all four targets |
| Package binding | All four package assemblies are byte-identical to their tested owner-build outputs |

The isolated validation package has SHA-256 `91fe6d219315c41cfe79922cb4a3df07ffdb44e55824fe83163fe27441c5946e` and size 70,376 bytes. It establishes the four package assets and direct package consumption for this fixture; it does not by itself establish release-feed publication or `RPF.Sdk` selection.

## Exact-current documentation composition

The documentation overlay is based exactly on `ee3bcf21ec3a3db774b7151cdf51ac89c68c8c81`. Its six-path scope modifies the consumer guide already added by the technical commit, the `RPF.System.Printing` owner README, and three navigation files, and adds this dossier. Every edit is additive: no successor line is removed. The other 29 technical paths remain byte-identical to the successor; the guide and owner README use exact successor preimages and retain all technical text before adding consumer detail and links.

The manifest carries exact preimage and postimage SHA-256 values for all six documentation paths plus a 31-row technical preservation ledger. It also records the zero-overlap Calendar-to-technical interval, the two intentional technical-documentation overlaps, exact-base temporary-index application, unchanged paths outside the documentation scope, and Calendar/keyboard navigation preservation. Frozen machine-readable parity worklists remain historical and are not regenerated.

## Acceptance boundary

This evidence accepts one passive event-data class, exact `StringCollection` reference storage, caller-visible mutation, its `IDisposable` surface and virtual call path, four-target source and package consumption, and bounded direct consumer behavior. It does not establish event production, listener registration, printer discovery, queue or job monitoring, spooler or driver integration, interop callbacks, native printing, Windows execution, release publication, `RPF.Sdk` selection, or complete `System.Printing` compatibility.

The retained [technical fixture](../../../validation/PrintSystemObjectPropertiesChangedEventArgsParityV4000/README.md) contains the focused tests, callers, authorities, and static evidence reviewed here.
