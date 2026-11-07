# WPF folder ACL oracle

This opt-in TUnit fixture runs against the installed Windows Desktop 10.0.13 runtime, not RPF. It creates a temporary
folder with an explicit deny for the current user on directory enumeration and traversal, verifies that enumeration
fails, and opens the genuine WPF `OpenFolderDialog` with that folder prefilled. The test restores the original access
ACL and removes its temporary folders afterward.

On an interactive Windows desktop, build the project, set `RPF_WPF_ACL_ORACLE=1`, and run the executable. For each
window, submit the prefilled folder with **Select Folder**. The tests verify the result, callback count and the folder
name during and after `FolderOk` for both `ValidateNames` values. Do not dismiss the chooser as a substitute for
submitting the folder. A host that bypasses the deny or cannot change the test ACL fails the precondition.

On the local Windows host both cases passed with WPF 10.0.13. This observation covers the specified ACL and prefilled
path; it does not equate Windows ACLs with Unix mode bits or establish behavior for other access errors, selection
methods, multiple folders, or a macOS panel.
