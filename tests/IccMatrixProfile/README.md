# IccMatrixProfile

Checks color conversion for ICC matrix profiles against real WPF.
The files in [Shared/ColorProfiles](../Shared/ColorProfiles) come from [Compact ICC Profiles](https://github.com/saucecontrol/Compact-ICC-Profiles), license CC0-1.0.
`CGATS001Compat-synthetic-bidirectional.icc` adds a made-up reverse transform for tests. Do not print with it.

## Run it

```sh
dotnet test --project tests/IccMatrixProfile/Genuine/Genuine.csproj -c Release
```

A failure means a color differs from the expected value. You need Windows with the .NET 10 Desktop runtime.

## Grid comparison tools

`CmmReference` holds file-based C# tools that compare a grid of colors between converters.
A **CMM** (color management module) is the code that converts colors between profiles.
Copy each `.cs.txt` file to a scratch folder as `.cs`, together with `src/RPF.PresentationCore/IccMatrixProfile.cs`.

1. `WpfGrid.cs` writes the WPF grid: `-- <grid.csv> <profile> <profile>`.
2. `WindowsNativeGrid.cs` and `WindowsModeGrid.cs` take the same arguments.
3. `ManagedGrid.cs` takes `-- <grid.csv> <profile folder>`.
4. `LcmsGrid.cs` needs Linux and `liblcms2`. It takes `-- <grid.csv> <destination profile> <profile> <profile>`.

The tools print mismatches and do not fail by themselves. Read their output.
