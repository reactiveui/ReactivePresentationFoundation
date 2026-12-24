# TextChangeBlockContract

Checks `TextBox` change blocks, undo history and `TextChanged` events on real WPF 11 and on RPF.
`Shared` holds one set of TUnit tests. The other folders build it in different ways.

## Run it

```sh
dotnet run --project validation/TextChangeBlockContract/Wpf/Wpf.csproj
dotnet run --project validation/TextChangeBlockContract/Rpf/Rpf.csproj
dotnet run --project validation/TextChangeBlockContract/RegisteredOnly/RegisteredOnly.csproj
dotnet run --project validation/TextChangeBlockContract/Regression/Regression.csproj
```

A failure in `Wpf` means the expected behavior is wrong. A failure elsewhere means RPF differs from WPF.

The `Wpf` project needs Windows with the .NET 11 Desktop runtime. No native windows are created.
