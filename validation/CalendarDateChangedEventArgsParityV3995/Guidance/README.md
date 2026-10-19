# CalendarDateChangedEventArgs source authority

This directory retains the complete genuine WPF implementation source used for
`System.Windows.Controls.CalendarDateChangedEventArgs`, the matching generated reference-source excerpt, the complete upstream MIT license, provenance, hashes, and the source-derived expected contract.

The source authority is dotnet/wpf tag `v10.0.13`, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The public metadata authority is
`Microsoft.WindowsDesktop.App.Ref` 10.0.13. The implementation metadata and IL authority is
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13. `PROVENANCE.md` records exact package, assembly, source-archive, member, and license identities without redistributing the official binaries.

The generated REF source exposes an internal parameterless constructor as a reference-compilation placeholder. It is not public API or implementation authority. Genuine source and runtime metadata instead contain one internal two-parameter constructor taking `removedDate` and `addedDate`, with private auto-setters and compiler-generated backing fields. The runtime constructor assigns `RemovedDate` before `AddedDate`.

`expected-contract.json` is a review target derived from pinned public metadata and genuine implementation source. It is not candidate output and does not replace fresh static extraction from the pinned REF, pinned runtime, and final candidate. Build, test, coverage, package, binding, and candidate metadata results belong in the exact-current root packet.
