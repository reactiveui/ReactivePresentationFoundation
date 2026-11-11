# GTK folder acceptance timing fixture

This TUnit fixture source-links the GTK acceptance session and a simulated name entry. It checks slow and invalid filesystem validation, cancellation, superseding input, committed navigation and the timeout for an unreported native navigation. The controlled clock and worker tests do not run GTK or reproduce a slow network filesystem.

Run the managed tests with `dotnet test validation/GtkFolderAcceptanceTimeout/GtkFolderAcceptanceTimeout.csproj -c Release -p:PublishAot=false`. For a Linux Native AOT check, publish the project for `linux-x64` with `PublishAot=true`, then run the published executable. The native GTK tree-navigation scenarios require the separate isolated-display fixture in `validation/FileDialogs/FocusedTests`.

For managed coverage, pass the absolute path to `instrumentation.runsettings` using the test executable's `--coverage-settings` option; it includes the source-linked test assembly in the report.

An earlier focused suite passed 63 tests on Windows and Linux managed runtimes and in a strict Linux x64 Native AOT publish. Native macOS behavior was not verified.

## Shared acceptance race validation

This TUnit fixture links the production GTK acceptance session and the shared
folder acceptance probe. It exercises detached validation without opening native
GTK or Cocoa panels. Both .NET 10 and .NET 11 can be selected with the
`TargetFramework` and `TargetFrameworks` MSBuild properties.

The shared-probe race tests delete a resolved directory before publication and
require the entire selection to become invalid. This is conservative Unix picker
race hardening, consistent with the GTK acceptance probe's existing recheck.
Cocoa calls this shared probe and retries invalid selections. The tests also
require existing directories to remain valid and unrelated link-resolution
exceptions to propagate unchanged.

These tests do not establish WPF Shell timing parity or native Cocoa behavior.
Deleting a directory in WPF's `FolderOk` callback occurs after the Shell's
validation and does not reproduce deletion during link resolution. No such
deterministic native comparison was performed. Filesystem changes after the
final recheck remain possible; undereferenced selections retain their existing
validation behavior. Permission changes can make `Directory.Exists` return
false and therefore invalidate a resolved selection.

The fixture enables strict trim and Native AOT analysis. Keep assertions free of
reflection-based structural comparison so the same tests can compile as native
executables. Native fixture success proves only this source-linked scope, not
Native AOT support for the complete dialog or platform assembly.

On 11 November 2026 the expanded fixture passed 76 tests on Windows and Fedora
45 for both .NET 10 and .NET 11, and in .NET 11 Native AOT executables on Windows
x64 and Linux x64. These runs did not execute a native Cocoa panel.

The shared acceptance probe also invalidates the complete selection when Unix
link dereferencing reports `ENOENT` or `ENOTDIR`. Controlled Linux tests remove
the target's parent, or replace it with a regular file, after the production
resolver reads link metadata and before it calls `realpath`; the tests verify
native error codes 2 and 20 respectively. Synthetic tests cover partially
resolved selections and require unrelated errors, errors during initial
selection capture, and errors with dereferencing disabled to propagate.
These are Unix filesystem race checks, not a WPF 11.0.0 Shell timing oracle;
native Cocoa execution remains unverified.

The expanded 85-test fixture passes on Windows (.NET 11: 83 passed, two
Unix-only cases skipped) and Fedora 45 (.NET 10 and .NET 11: all 85 passed).
The strict source-linked Linux x64 Native AOT executable also passes all 85
tests under .NET 11.0.0-rc.3.26522.148; this does not verify the full dialog.
