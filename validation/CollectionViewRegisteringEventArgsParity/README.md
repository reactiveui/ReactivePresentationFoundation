# CollectionViewRegisteringEventArgs parity checks

This focused project links the repository test for the passive `System.Windows.Data.CollectionViewRegisteringEventArgs` carrier and runs it on .NET 8, 9, 10, and 11. The cases verify exact reference retention for non-null and null inputs and the complete declared runtime shape.

The validation scope is the argument type itself. RPF does not expose `BindingOperations.CollectionViewRegistering` or another producer, and these checks do not add or claim a registration pipeline, collection-view lifecycle notification, platform integration, or native behavior.

The dated [validation record](../../docs/validation/collection-view-registering-event-args-2026-10-19/README.md) gives the original technical base, exact-current successor base, authority hashes, build/test/coverage results, caller and package checks, and evidence limits.
