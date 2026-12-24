# WindowSizeWpf11Oracle

Records how real WPF 11 sizes a `Window`, including explicit, unset, minimum and maximum sizes.
It references no RPF project.

## Run it

```sh
dotnet test --project validation/WindowSizeWpf11Oracle/WindowSizeWpf11Oracle.csproj -c Release
```

A failure means an expected window size does not match real WPF.

You need Windows with the .NET 11 Desktop runtime. The tests show real windows.
