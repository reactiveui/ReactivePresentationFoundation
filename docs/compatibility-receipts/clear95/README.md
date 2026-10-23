# Whole-target binding retirement validation

Linux x64, `net10.0`: 1,492 Presentation cases passed with no failures or skips. This includes 13 new `BindingOperationsClearAllTests` cases and the 1,479-case PriorityBinding regression cohort. The two totals are not independent additional runs for counting unique coverage.

PresentationFramework and the test project built with zero warnings/errors, using installed SDK 11 RC and the repository's strict analyzers. `tests.json` and the copied final log record the total. The initial test assumption that a missing path never publishes a value was corrected: a separate initial DoNothing case checks unpublished binding ownership.

The method's declared public signature and oblivious reference metadata are tested. Retirement follows WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, BindingOperations.cs lines 237–262: snapshot property identities, then clear each captured property. The focused tests use real subscriptions and callbacks, including nonvisual targets and replacement during clearing. No complete WPF, Native AOT, or other-platform execution claim is made.
