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
