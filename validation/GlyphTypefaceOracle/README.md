# GlyphTypefaceOracle

Records how real WPF behaves for `GlyphTypeface`, `GlyphRun` and some path geometry bounds.
It references no RPF assembly. Other test projects compile some of these files against RPF.

## Run it

```sh
dotnet test --project validation/GlyphTypefaceOracle/GlyphTypefaceOracle.csproj -c Release
```

A failure means an expected value does not match real WPF. Fix the test before you use it to judge RPF.

You need Windows with the .NET 10 Desktop runtime. The project turns runtime roll-forward off.
