# Explicit client history after a throwing folder callback

The [Windows WPF 11 observation](Wpf/FolderHistoryThrow.observations.md)
shows the second chooser initially displaying `SECOND` for both a successful
selection and a `FolderOk` callback that throws. Each pair used a fresh
explicit client GUID, `AddToRecent=false`, and `FIRST` as the second chooser's
default.

On 26 November 2026, a fresh Fedora 45 WSL2 .NET 11.0.0 build passed with no
warnings or errors. The native TUnit regression passed on both isolated X11
and headless Weston Wayland, with no skips. Each run exercised success and
throwing handlers under distinct client GUIDs in the same process and root.
Both handlers observed `SECOND` once and the first dialog returned true. The
successful case retained `SECOND` as its public selection; the throwing case
restored the initially empty selection. Both second choosers reopened `SECOND`
and were cancelled. The test uses one Select activation after navigation and
chooser readiness.

The Fedora receipt is `C:/Temp/rpf-fedora-callback-client-history-receipt.json`;
logs and traces are `/home/rpf/gtk-callback-history-{x11,wayland}-build18.*`.
This checks RPF's public selection rollback and native history on those GTK
backends; the Windows WPF history observation did not capture its first
dialog's public result. Null client IDs, vetoes, physical input, macOS and
other Shell policies are outside this comparison. The `OpenFolderDialog`
inventory entry remains open.

The Windows .NET 11 RPF test project also built with no warnings or errors;
this GTK-specific test correctly skipped there. Its Windows test report is in
`C:/Temp/rpf-client-history-windows`.
