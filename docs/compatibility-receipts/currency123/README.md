# Owner-scoped collection-view currency initialization

Cached views now retain an owner-scoped record containing their initialization
state. IListSource and backing-list aliases share a record; independent owners
retain independent records even when a factory returns the same view object.

The first nonnull `CollectionViewSource.View` read initializes the current
source record with `MoveCurrentToFirst`, then returns the view captured at the
start of that read. Initialization failures retry on a later read; a successful
call marks initialization even if it returns false. Returning to a previously
initialized source preserves currency. Static default-view lookup does not
initialize currency, and a null installed View does not trigger discovery.
The source captures its owning thread's registry. Application callbacks run
outside registry locks.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`CollectionViewSource.cs` and `MS/Internal/Data/ViewManager.cs`; .NET 10.0.13
reference assemblies. Linux net10.0 validation is recorded in this folder.
Per-record configuration versions, provider/live-shaping APIs, engine cleanup,
and the full WPF API remain separate work; this is a bounded compatibility receipt.

Validation: strict framework/test builds passed with zero warnings/errors.
Fourteen new currency cases and seven status cases passed (21 focused, included
in the regression total). The 1,684 regression cases passed as two process
cohorts: 1,665 core and 19 implicit-style cases. A combined-process attempt had
five implicit-style failures from the retained throwing DecoratorRecovery
fixture. This receipt reports isolated passing counts and does not claim that
the shared-process suite is free from fixture interference. No new suppressions.
