# CollectionView status contract

Matches the WPF `CollectionView` status surface: public virtual `IsInUse` and
`NeedsRefresh`, protected `IsDynamic` and `IsCurrentInSync`, and the nonvirtual
parameterless `OnCurrentChanging`. The latter resets the stored position before
raising the notification with shared, noncancelable arguments. The overload
accepting arguments remains virtual.

`IsDynamic` retains the source's notification capability after detachment.
`IsCurrentInSync` rejects deferred refresh and compares item identity through
virtual currency/projection members. `IsInUse` observes all four notification
subscription channels.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`PresentationFramework/System/Windows/Data/CollectionView.cs`, and the .NET
10.0.13 reference assembly. Linux net10.0 validation is recorded in this folder.
This receipt establishes this bounded contract, not full WPF parity.

Validation: strict framework/test builds passed with zero warnings/errors.
Seven new status cases plus fourteen currency-record cases passed (21 focused).
The shared 1,684-case regression cohort passed as 1,665 core cases and 19
implicit-style cases in separate processes. A combined process had five
implicit-style failures from the retained throwing DecoratorRecovery fixture;
the isolated runs establish the reported passing counts. Focused cases are
included in the regression count. No new analyzer suppressions were needed.
`SetCurrent` also now retains the supplied item as WPF does, including sentinel
positions, and normalizes null currency in an empty view to position -1.

The API snapshots retain ordering/compiler-generated differences and identify
separate remaining work: two RPF-only protected helpers and Culture conversion
metadata. They are evidence for the specific members above, not full-class parity.
