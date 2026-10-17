# Exit event arguments

`System.Windows.ExitEventArgs` is a public, unsealed class derived from `EventArgs` in `PresentationFramework`, which also owns `ExitEventHandler`. These types supply a standalone mutable exit-code payload and its typed delegate.

## Event argument construction

`ExitEventArgs` has one internal constructor, `ExitEventArgs(int exitCode)`, and no public constructor. Ordinary consumers cannot construct it directly. Construction stores the supplied code unchanged in the canonical mutable internal `int _exitCode` field.

## Mutable application exit code

`ApplicationExitCode` is a public instance `int` property with explicit, nonvirtual getter and setter accessors. Every signed 32-bit value is accepted by both construction and assignment, including `int.MinValue`, negative values, zero, values above 255, and `int.MaxValue`. There is no validation, normalization, clamping, or conversion to a platform process exit status.

Reads return the latest stored value. Repeated writes and resets are accepted, and separate instances have independent storage. The class retains reference identity equality rather than defining value equality for matching codes.

## Typed handler dispatch

The delegate signature is `void ExitEventHandler(object sender, ExitEventArgs e)`. Both reference parameters retain canonical oblivious nullable metadata. Direct delegate invocation passes the supplied sender and argument references unchanged; null inputs are passed through without delegate-level validation.

Multicast subscribers run in invocation-list order and receive the same argument object. Later subscribers observe earlier changes to `ApplicationExitCode`, and removing a subscriber removes its invocation. A subscriber exception propagates unchanged and stops later subscribers; any mutation already made to the argument remains visible.

## Validation scope

The [ExitEventArgs parity fixture](../validation/ExitEventArgsParityV1571/README.md) retains canonical WPF guidance, metadata comparison infrastructure, focused checks, and a caller intended to compile against genuine WindowsDesktop reference assemblies and execute against a physical candidate closure. Root verification accepted the standalone payload against the frozen v1589 six-assembly candidate closure: both types passed raw metadata comparison with the official 10.0.13 reference assemblies (102 rejected leaf mutations for `ExitEventArgs`, 159 for `ExitEventHandler`), all six focused tests passed with zero skipped, and the genuine-reference caller passed on .NET 10.0.13. Whole-file coverage of the complete new `ExitEventArgs.cs` implementation was 5/5 executable lines (100%); branches were 0/0 (N/A). The strict third framework build recorded zero warnings and zero errors, and portable-PDB identity and all 1,109 source documents were verified across the six modules. These results are retained in the [accepted root dossier](validation/application-event-args-2026-10-17/README.md), with an independently verified evidence archive and checksum manifest.

This scope supplies event data and a delegate only. It does not establish `Application.Exit` notification, `OnExit` integration, shutdown orchestration, propagation to process exit status, a complete application lifecycle, native platform behavior, or Windows WPF runtime parity. The retained canonical `Application.cs` supplies delegate guidance; its broader lifecycle implementation is not part of this contract.
