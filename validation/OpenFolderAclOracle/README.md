# WPF folder ACL oracle

This opt-in TUnit fixture runs against an installed Windows Desktop runtime, not RPF. It creates a temporary
folder with an explicit deny for the current user on directory enumeration and traversal, verifies that enumeration
fails, and opens the genuine WPF `OpenFolderDialog` with that folder prefilled. The test restores the original access
ACL and removes its temporary folders afterward.

Before applying the deny, the fixture saves and flushes the original binary
security descriptor as `original-access.bin` in the temporary root, and writes
the record and child paths to the test output. Normal cleanup restores the
access ACL and removes the known child and root without recursive deletion.
Unexpected content causes cleanup to fail and is preserved.

The fixture still has no bounded dialog timeout or independent ACL recovery
process. If it is terminated before `finally` executes, the temporary child may
retain the deny rule and test output may not have been flushed. Do not run it
unattended until the record and target can be recovered independently; a forced
process termination is not a substitute for closing the dialog and allowing
restoration to finish. The raw record does not identify its original target;
automatically applying it to a path is unsafe if the directory or record has
been replaced. A guardian needs a verified, retained directory handle and must
acknowledge readiness before the deny is applied. Restart recovery also needs
authenticated target identity and must fail closed on a mismatch. The
non-interactive descriptor-record test passed on Windows with .NET 11, including
access-section parsing and refusal to overwrite an existing record. The project
cross-built on Fedora, where Windows ACL behavior was not run.

On an interactive Windows desktop, build the project, set `RPF_WPF_ACL_ORACLE=1`, and run the executable. For each
window, submit the prefilled folder with **Select Folder**. The tests verify the result, callback count and the folder
name during and after `FolderOk` for both `ValidateNames` values. Do not dismiss the chooser as a substitute for
submitting the folder. A host that bypasses the deny or cannot change the test ACL fails the precondition.

The default target is `net10.0-windows`, pinned to runtime 10.0.13. To build the WPF 11 baseline, pass
`-p:FolderAclOracleTargetFramework=net11.0-windows`; this pins the reference packs and both runtime frameworks to
11.0.0, with patch selection and roll-forward disabled. The target is selected before NuGet imports so the TUnit
adapter is registered. On 2026-11-20, both targets cross-built on Fedora 45 with zero warnings and errors using
`EnableWindowsTargeting=true` and `UseAppHost=false`; the 11.0.0 assets and both runtime configurations were checked.
The WPF 11 executable has not been run and still requires an interactive Windows host with the exact runtime installed.

On the local Windows host both cases passed with WPF 10.0.13. This observation covers the specified ACL and prefilled
path; it does not equate Windows ACLs with Unix mode bits or establish behavior for other access errors, selection
methods, multiple folders, or a macOS panel.
