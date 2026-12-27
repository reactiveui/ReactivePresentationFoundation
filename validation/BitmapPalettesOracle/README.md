# BitmapPalettesOracle

Records the colors of the built-in `BitmapPalettes` from real WPF, and compares them.
An **oracle** is a test that takes the answer from real WPF.

## Run it

Capture the palettes, then run the tests. The capture prints its new private temporary output directory.

```sh
dotnet run --project validation/BitmapPalettesOracle/Capture/Capture.csproj
dotnet test --project validation/BitmapPalettesOracle/Tests/Tests.csproj
```

`wpf-10.0.13-palettes.json` holds the expected colors. A failure means a palette color or order differs.

You need Windows with the .NET 10 Desktop runtime. The projects pin the runtime and do not roll forward.
