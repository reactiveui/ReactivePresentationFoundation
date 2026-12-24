# OpenTypeGeometryOracle

Checks that the internal TrueType glyph outline builder matches the outlines from real WPF.
A **glyph** is the shape of one character. A **composite** glyph is built from other glyphs.

## Run it

```sh
dotnet run --project validation/OpenTypeGeometryOracle/Genuine/Genuine.csproj -c Release
dotnet run --project validation/OpenTypeGeometryOracle/Portable/Portable.csproj -c Release
```

`Genuine` runs on real WPF. `Portable` runs the same shared cases on RPF geometry.
The tests build their own fonts in code. `Fixtures/CompositeGoldens.txt` holds expected composite paths.

A failure means an outline differs, or unsupported input is no longer rejected.

`Genuine` needs Windows with the .NET 10 Desktop runtime.
