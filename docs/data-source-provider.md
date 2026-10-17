# Data source provider

`System.Windows.Data.DataSourceProvider` is an abstract query lifecycle base implementing `INotifyPropertyChanged` and `ISupportInitialize`. Derive from it and override `BeginQuery`; publish results through `OnQueryFinished`. The protected virtual completion, initialization and property-notification hooks remain available. The WindowsBase facade forwards the type to `RPF.WindowsBase`.

`IsInitialLoadEnabled` defaults to true. `InitialLoad` starts a query once when enabled; `Refresh` always starts an explicit query, including inside initialization or refresh deferrals. `DeferRefresh` and `BeginInit` nest. Ending the last scope refreshes the provider, and disposing a successfully ended deferral again has no effect. `IsRefreshDeferred` also reports disabled initial loading before the first query. Setting `IsInitialLoadEnabled` raises its property notification even for the same value.

The provider captures the current dispatcher at construction. Completion on that dispatcher publishes immediately; completion from a worker queues publication at normal priority. Publication commits `Error` and `Data` before invoking completion work, then raises the `Data` property notification, `DataChanged`, and, when the error reference changes, the `Error` property notification. An error clears data and allows another initial load. Completion or notification exceptions propagate on the publication path and stop later notifications; already committed state remains visible.

This is the provider foundation contract, not a binding engine, concrete XML/object provider, or complete Windows WPF runtime implementation. Dispatcher behavior is exercised against the product dispatcher. Official reference assemblies establish declarations; they are not executed Windows runtime oracles.

The complete declared public/protected metadata matches Microsoft.WindowsDesktop.App.Ref 10.0.13 semantically, with an explicit assembly packaging alias from `WindowsBase` to `RPF.WindowsBase` and nullable encoding normalization that retains effective nullability. Raw metadata is **not** exact. The comparison rejected 669 leaf mutations; four explicit event accessors no longer carry compiler-generated attributes.

Seven focused TUnit tests passed in an actual .NET 10.0.13 child, exit 0 without timeout. Changed-file coverage reached 64/64 executable lines and 26/26 branches (100% each), passing both 98% gates. A genuine-reference-compiled caller also ran successfully against the frozen product actor; this is product execution, not acceptance by a genuine Windows WPF runtime.

The [evidence dossier](validation/data-source-provider-2026-10-17/README.md) retains metadata, sources, raw process and coverage receipts, build history and the six-module/1,036-document frozen actor identity proof. The proof identifies that actor, not later repository changes.

Strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings/errors. PresentationFramework logs cover the product dependency closure, with separate WindowsBase facade logs. These later checks do not change the frozen actor identity.
