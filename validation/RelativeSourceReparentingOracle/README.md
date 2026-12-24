# RelativeSourceReparentingOracle

Records how real WPF updates `RelativeSource` ancestor bindings when an element moves to a new parent.
It does not reference RPF.

## Run it

```sh
dotnet test --project validation/RelativeSourceReparentingOracle/Genuine/Genuine.csproj
```

A failure means an expected binding value does not match real WPF.

You need Windows with the .NET 10 Desktop runtime. The project turns runtime roll-forward off.
