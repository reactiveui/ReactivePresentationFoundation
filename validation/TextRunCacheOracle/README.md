# TextRunCacheOracle

Records how real WPF behaves when a `TextRunCache` is reused or changed.
It builds no RPF project. Local build files keep RPF analyzers and generators out.

## Run it

```sh
dotnet run --project validation/TextRunCacheOracle/TextRunCacheOracle.csproj -c Release
```

A failure means an expected value does not match real WPF.

You need Windows with the .NET 10 Desktop runtime.
