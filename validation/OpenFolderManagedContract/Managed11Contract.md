# Managed folder-dialog contract on .NET 11

On 26 November 2026, at repository revision `40cbefb8f`, the shared TUnit fixture was built against the installed
Microsoft Windows Desktop 11.0.0 reference assemblies and run against WPF
11.0.0 on Windows. The same shared source was built and run against RPF on
Windows using .NET 11.0.0. Each implementation passed all 18 selected cases:

- `OpenFolderManagedContractTests`: eight name, safe-name and reset cases.
- `OpenFolderOptionContractTests`: two option and reset cases.
- `OpenFolderEventContractTests`: six event cases.
- `OpenFolderNullSafeNameTests`: two null-element safe-name cases.

The WPF and RPF fixture builds produced no warnings or errors. The RPF fixture
used existing source-built dependencies (`BuildProjectReferences=false`): its
PresentationFramework and WindowsBase DLLs matched the corresponding source
build outputs by SHA-256. The preceding dispatcher work recorded source/PDB
checks for those framework outputs. Results are under `C:/Temp/rpf-wpf11-folder-*-current`, `C:/Temp/rpf-folder-*-windows-current`,
`C:/Temp/rpf-folder-event-{Wpf,Rpf}-current`, and
`C:/Temp/rpf-folder-nulls-{Wpf,Rpf}-current`.

The same 18 RPF cases subsequently passed without skips on Fedora 45 WSL2
with .NET 11.0.0. The fixture and its PresentationFramework project reference
were built from a fresh source snapshot with zero warnings or errors. Logs are
in `/home/rpf/showcase-current-cohort-20261126/logs/contracts-<class>.log`.

These cases test managed properties, arrays, reset and event behavior. They do
not open native dialogs or establish complete API, visual or platform parity.
The `OpenFolderDialog` inventory entry remains open.

On 29 November 2026, three additional shared construction cases passed without
skips against WPF 11.0.0 on Windows and against the same existing RPF framework
assemblies on Windows and Fedora 45. They compare constructor defaults,
`ToString()` and replacement of an application-owned `CustomPlaces` list.
The isolated builds had zero warnings or errors; the Windows build used the
installed 11.0 RC2 SDK with the 11.0.0 reference pack and runtime. The RPF
assemblies were reused rather than freshly rebuilt, so these results do not
prove that they match every current source change. PresentationFramework SHA-256:
`04254ec1d90df3b1e38f2cad715ded0095b9ef3ecd71adb8692454582b8d2d8c`;
WindowsBase SHA-256:
`b5f0e7d6f34d6c5ea25e38069cb1151bb57b3ca4adf38fa2a1ecb6d54a1e9352`.
The shared test source SHA-256 was
`6957721a688aee387867ce38cad455734c09c3bac5f39b45c9998a69c52c3795`.
Transient reports are in `/dev/shm/rpf-folder-construction-20261129/` under
`results-wpf-windows`, `results-rpf-windows`, and `results-rpf-fedora`.
These cases do not show a native dialog or establish visual parity.

The reused PresentationFramework assembly's CodeView identifier matches its
portable PDB. On 29 November, that PDB's SHA-256 document checksums matched the
current `OpenFolderDialog.cs`, `CommonItemDialog.cs`, `CommonDialog.cs`, and
`FileDialogCustomPlace.cs` files. This ties those four source files to the tested
assembly; it does not verify every dependency or replace a fresh full build.

The Windows multi-selection/veto oracle and Fedora GTK counterpart were copied
from the separate verification checkout on 29 November, together with the
bounded Fedora launcher. Earlier isolated WPF 11 and Windows RPF runs observed
Alpha/Beta at the vetoed callback and Beta/Gamma at the accepted callback and
result. Earlier isolated Fedora X11 and nested Wayland runs observed the same
sequence. The Windows oracle source matches its recorded SHA-256
`c24ac8d00bbf6546a5241d67d6130ee5a5253f84186c118778b0142e4dcd1079`.
The Fedora test source SHA-256
`963cf87263aa6318ee7f57d9edb48d5247eae659ef982c9ba3108d82c8141d80`
matches the portable PDB linked to the test DLL named in both Fedora input
receipts. These earlier runs used the separate checkout's binaries and do not
prove that every current main-checkout dependency is identical. They cover one
input sequence, not arbitrary ordering or visual parity.

The PresentationFramework PDB linked to the earlier Fedora binary matches the
current folder-dialog model and several GTK session files, but its checksums for
`GtkFileDialog.cs` and `GtkFileDialog.Startup.cs` differ from the current main
checkout. The former includes chooser creation and response handling changes.
Consequently those historical native passes cannot establish the current main
checkout's GTK behavior; a fresh guarded native run remains necessary.

After copying, the two non-UI cleanup cases passed without skips against WPF
on Windows and reused RPF assemblies on Windows and Fedora. The focused builds
reported zero warnings or errors, and `bash -n` accepted the copied launcher.
The native scenarios were not rerun after copying. Reports are transient under
`/dev/shm/rpf-folder-construction-20261129/results-multi-*`.

On 6 December 2026, the focused fixture and its source-project dependencies
were rebuilt on Fedora 45 with .NET 11 from the working checkout based on
`693ce537c`, with zero warnings and errors. The ordered multiselection/veto
retry scenario passed once under isolated X11 and once under nested Weston
Wayland, each with one test executed and none skipped. The launcher recorded
unchanged input hashes; receipts are `/dev/shm/rpf-folder-multi-order-NhIQAI`
and `/dev/shm/rpf-folder-multi-order-AnYQ88`. These runs exercise programmatic
GTK selection and the bounded sequence described above. They do not establish
physical input, general selection ordering, Windows behavior, or visual parity.
The sequential-acceptance scenario also passed once on each backend with one
test executed and none skipped. Its receipts are
`/dev/shm/rpf-folder-multi-order-o5zMyj` and
`/dev/shm/rpf-folder-multi-order-ghRMBe`.

The focused `net11.0` fixture was also rebuilt from the same working checkout
on Windows with zero warnings and errors. Five managed `OpenFolderDialogTests`
passed without skips. Mtpunittestmcp reported 22/64 lines and 15/40 branches
in `OpenFolderDialog`; native dialog execution and visual appearance were not
covered by that run.
