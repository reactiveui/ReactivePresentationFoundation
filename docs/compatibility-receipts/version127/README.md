# Cached collection-view configuration versions

Each owner record starts with an unapplied version. Forwarded culture, filter,
sort and group changes advance an unchecked owner version. `EnsureView` applies
configuration only when the record differs and stores the current version after
successful application. Unchanged cached sources and IListSource aliases avoid
repeating virtual configuration calls. Dormant records receive newer settings
when selected again.

Immediate forwarding reads the public `View` getter, including its lazy currency
initialization behavior. It intentionally does not advance the cached record's
version: the next ensure may apply the settings again, matching WPF. Reassigning
an equal culture also forwards. Configuration remains deferred during a refresh
deferral; source discovery remains deferred during initialization.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`CollectionViewSource.cs` and `MS/Internal/Data/ViewManager.cs`.
This bounded behavior does not establish full WPF parity.

Linux x64 net10.0: framework and test builds passed with zero warnings/errors.
The 45 focused cases passed, including twelve new configuration cases and two
surface cases. The regression cohort passed 1,679 core cases plus 19 isolated
implicit-style cases (1,698 unique total, zero failures/skips). Focused cases
are included in that total. The style process separation retains the documented
fixture-interference workaround from currency123. No new suppressions.

The earlier currency test's uninitialized-old-view fixture now assigns Culture
before Source: assigning it afterward correctly initializes the published view.
The earlier culture fixture's behavior is superseded by the tests in this
section; public metadata and currency record contracts are retained.
