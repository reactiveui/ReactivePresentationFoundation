# Collection-view literal registration

This isolated TUnit fixture source-links the collection-view type registry and uses a stub view to check that a directly initialized boxed integer is registered without relying on other registrations. The registered-only switch is enabled at publish time. It does not exercise the complete view or folder dialog.

Run `dotnet test validation/CollectionViewLiteralAot/CollectionViewLiteralAot.csproj -c Release -p:PublishAot=false` for the managed fixture. For Linux Native AOT, publish for `linux-x64` with `IlcTreatWarningsAsErrors=true` and run the published executable.

The separate `CollectionViewLiteralManaged` fixture exercises the real RPF view, and `CollectionViewLiteralWpfOracle` runs the same assertions against WPF on Windows. Both check integer and enum representatives in a non-generic source.
