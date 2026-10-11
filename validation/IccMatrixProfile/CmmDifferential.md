# WPF ICC color-management differential

This is an investigation of the two RGB fixtures in `Genuine`, not a parity
claim for arbitrary profiles, Windows installations, or non-Windows platforms.
No production color conversion was changed.

Pinned WPF source calls `CreateMultiProfileTransform` with source and system
sRGB destination profiles, two perceptual intents, `BEST_MODE |
USE_RELATIVE_COLORIMETRIC` (`0x20003`), and preferred CMM index zero. It
passes three-channel values as truncated unsigned 16-bit components and
normalizes each 16-bit output by 65536 before rounding to an sRGB byte.
[WPF helper](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ColorTransformHelper.cs#L55-L92),
[WPF packing](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ColorTransform.cs#L87-L157).
Microsoft describes the flags as hints whose interpretation is determined by
the CMM, and documents system selection of the CMM when the index is zero.
[Flag documentation](https://learn.microsoft.com/en-us/windows/win32/wcs/cmm-transform-creation-flags),
[transform documentation](https://learn.microsoft.com/en-us/previous-versions/dd316840(v=vs.85)).

## Reference and host

The WPF 10.0.13 process called `Color.FromAValues` with each RGB component
in `{0, 1/8, ..., 1}`, yielding 729 RGB byte triples per profile. The input
profiles are the CC0-1.0 `sRGB-v2-nano.icc` and `AdobeCompat-v2.icc` whose
provenance and SHA-256 hashes are in `README.md`. The 1,458-row CSV has SHA-256
`60a82a066e6dfd4bb609bab4850dec16563acc7ad8ecde96d518a0439540d9ba`.

Windows reported `10.0.26300.0`; `mscms.dll` file version was
`10.0.26100.8875`. The WPF destination was the configured system sRGB profile,
SHA-256 `2b3aa1645779a9e634744faf9b01e9102b0c9b88fd6deced7934df86b949af7e`.
The managed candidate source was `IccMatrixProfile.cs`, SHA-256
`6c03992d7bd9d4698339bc358a78d71583734443c2b4517e6d49b0bb7359bf4a`.

## Results

| Comparison with WPF | sRGB nano mismatches / 729 | Adobe-compatible mismatches / 729 | Maximum byte error |
| --- | ---: | ---: | ---: |
| RPF managed matrix/TRC, direct normalized input | 67 | 195 | 1 / 18 respectively |
| Same calculation with 16-bit input quantization | combined 263 / 1,458 | included in combined count | 18 |
| Native Windows MSCMS, WPF arguments and packing | 0 | 0 | 0 |
| LittleCMS 2.16, same destination bytes and 16-bit packing | 81 | 210–218 | 1 / 18 respectively |

The LittleCMS run covered four intents (0–3) and four flags (default,
`NOOPTIMIZE`, `HIGHRESPRECALC`, and `FORCE_CLUT`); none matched this WPF grid.
It ran on Fedora 45 WSL x64 with package `lcms2-2.16-8.fc45.x86_64`. LittleCMS
is an independent native CMM in this comparison; the result does not rule out
all managed implementations.

For Adobe-compatible `(0, .625, .125)`, WPF returned `(0, 161, 18)` and the
managed candidate returned `(0, 161, 0)`. For `(.125, .25, .125)`, WPF returned
`(18, 62, 25)` and the candidate returned `(0, 62, 23)`.

On this host, MSCMS `BEST_MODE` without the relative flag also matched all
1,458 reference colors. `PROOF_MODE` differed for 1,185 colors (maximum 19),
and `NORMAL_MODE` for 1,071 (maximum 5), using perceptual intent. These
measurements show the quality mode affects results; they do not establish the
internal CMM algorithm or the cause of every discrepancy. A Windows MSCMS
path matching WPF's inputs is supported by this experiment. A managed fallback
must be documented as a separate approximation until independently validated.

## Reproducing the comparison

`CmmReference` contains the C# source used for the grid exporter and the native,
managed, and LittleCMS comparisons. The `.cs.txt` extension keeps these
standalone investigation tools out of normal project compilation. Copy them
to a new scratch directory as `.cs` files, together with the current managed
implementation. The tools print mismatch counts and do not themselves fail
when counts differ; inspect their output. On Windows, from the repository root:

```powershell
$scratch = Join-Path $env:TEMP 'rpf-icc-repro'
$templates = Join-Path $PWD 'validation/IccMatrixProfile/CmmReference'
$fixtures = Join-Path $PWD 'validation/IccMatrixProfile/Genuine'
New-Item -Path $scratch -ItemType Directory -Force | Out-Null
foreach ($name in 'WpfGrid','WindowsNativeGrid','WindowsModeGrid','ManagedGrid','LcmsGrid') {
    Copy-Item -LiteralPath (Join-Path $templates "$name.cs.txt") -Destination (Join-Path $scratch "$name.cs") -Force
}
Copy-Item -LiteralPath 'src/RPF.PresentationCore/IccMatrixProfile.cs' -Destination (Join-Path $scratch 'IccMatrixProfile.cs') -Force
$sampled = Join-Path $fixtures 'sRGB-v2-nano.icc'
$adobe = Join-Path $fixtures 'AdobeCompat-v2.icc'
$grid = Join-Path $scratch 'wpf-grid.csv'
dotnet run --file (Join-Path $scratch 'WpfGrid.cs') -- $grid $sampled $adobe
dotnet run --file (Join-Path $scratch 'WindowsNativeGrid.cs') -- $grid $sampled $adobe
dotnet run --file (Join-Path $scratch 'WindowsModeGrid.cs') -- $grid $sampled $adobe
dotnet run --file (Join-Path $scratch 'ManagedGrid.cs') -- $grid $fixtures
Get-FileHash -Algorithm SHA256 -LiteralPath $grid
```

The exporter requires Windows Desktop runtime 10.0.13 and disables roll-forward.
The native comparison opens the profile returned by the local WPF
`ColorContext(PixelFormats.Bgra32)`; it prints that destination URI. It does not
store or distribute the machine's system profile. `ManagedGrid` modes 0, 1 and
2 are respectively direct input, 16-bit input quantization, and 16-bit input
plus approximated 16-bit output quantization. The input/output quantization
experiments do not emulate the CMM itself.

For the LittleCMS comparison, run `LcmsGrid.cs` on Linux with .NET 10 or
later and `liblcms2.so.2` installed. Pass the WPF CSV, the **same destination
profile file printed by the Windows native tool**, and both source fixture
paths. For a Fedora WSL installation named `RPF-Fedora45-Dev`, the following
example maps those Windows paths without copying the destination profile into
the repository. Set `$destinationProfile` to the local file named by the tool:

```powershell
$destinationProfile = 'C:\Windows\System32\spool\drivers\color\sRGB Color Space Profile.icm'
$distro = 'RPF-Fedora45-Dev'
$linuxScratch = (wsl.exe -d $distro -- wslpath -a $scratch).Trim()
$linuxFixtures = (wsl.exe -d $distro -- wslpath -a $fixtures).Trim()
$linuxDestination = (wsl.exe -d $distro -- wslpath -a $destinationProfile).Trim()
wsl.exe -d $distro -- env DOTNET_ROOT=/opt/rpf/dotnet PATH=/opt/rpf/dotnet:/usr/bin:/bin /opt/rpf/dotnet/dotnet run --file "$linuxScratch/LcmsGrid.cs" -- "$linuxScratch/wpf-grid.csv" $linuxDestination "$linuxFixtures/sRGB-v2-nano.icc" "$linuxFixtures/AdobeCompat-v2.icc"
```

The Linux source opens the supplied ICC files, invokes LittleCMS for all four
ICC intents and four documented optimization flags, then compares the packed
16-bit output to the WPF CSV. It neither uses nor copies the system profile
unless the operator explicitly supplies its path. Local destination profiles,
CMMs and system versions can change the results and the CSV hash.
