# BitmapPalettes genuine WPF oracle

This Windows-only validation project probes the actual public static properties of
`System.Windows.Media.Imaging.BitmapPalettes` from Microsoft Windows Desktop
10.0.13. It references the installed WPF framework, never an RPF assembly. Both
the .NET runtime and Windows Desktop runtime are pinned to 10.0.13 with runtime
roll-forward disabled. Repository analyzers, build targets, and central package
versions remain enabled.

The recorded assembly is
`C:/Program Files/dotnet/shared/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll`,
product version
`10.0.13-servicing.26504.104+4099f83977f4d29604a9aeb971fb0a7bc1d5f699`.

## Reproduction

From the repository root on Windows with .NET 10.0.13 and Windows Desktop 10.0.13
installed:

```powershell
dotnet run --project validation/BitmapPalettesOracle/Capture/Capture.csproj -- validation/BitmapPalettesOracle/reproduced
dotnet test --project validation/BitmapPalettesOracle/Tests/Tests.csproj
```

The capture writes `wpf-10.0.13-palettes.json` into its output directory. The
committed snapshot and an independent fresh-process reproduction had the same
SHA256: `2A01FDE04ECF0A131ECB28BBB25054C3D84C7C831074B2EFDF7C942F4AF4C771`.
JSON uses ordinal property-name order and hexadecimal `AARRGGBB` strings in the
original palette index order. Its assembly location field varies with the .NET
installation directory; tests validate the installed framework/version suffix.

The TUnit test compares every recorded palette field, every color, both alias
pairs, and genuine runtime/assembly provenance. It must run in a fresh process:
the first access to each WPF static property creates a process-wide singleton
whose `Dispatcher` belongs to that first accessing thread.

## Observations

| Palette | Normal count | Transparent count |
| --- | ---: | ---: |
| BlackAndWhite | 2 | 2 |
| Gray4 | 4 | 4 |
| Gray16 | 16 | 16 |
| Gray256 | 256 | 256 |
| Halftone8 | 16 | 17 |
| Halftone27 | 28 | 29 |
| Halftone64 | 72 | 73 |
| Halftone125 | 126 | 127 |
| Halftone216 | 224 | 225 |
| Halftone252 | 252 | 253 |
| Halftone256 | 256 | 256 |
| WebPalette | 224 | 225 |

`BlackAndWhiteTransparent` and all gray transparent properties contain exactly
the same opaque colors as their normal counterpart, in distinct palette objects.
The other transparent palettes append `00000000`, except
`Halftone256Transparent`, which replaces the final opaque white entry with
`00000000`. Transparent black is all-zero ARGB, unlike `Colors.Transparent`.

`WebPalette` is the same object as `Halftone216`; their transparent variants also
share identity. All 22 distinct instances are cached across repeated
reads and across threads. `Colors` returns the same `ReadOnlyCollection<Color>`
instance. All six generic collection mutation operations throw
`NotSupportedException`; both generic and non-generic read-only indicators are
true, and the non-generic fixed-size indicator is true.

Each `BitmapPalette` derives from `DispatcherObject`. After first creation on an
STA thread, its non-null dispatcher equals that thread's dispatcher;
`CheckAccess()` is true there and false on the observing threads.
`VerifyAccess()` throws `InvalidOperationException` across threads, while reading
`Colors` across threads succeeds. A subsequent MTA thread receives the same
palette instances and can read their colors with `CheckAccess()` false.

For compact implementations the color cubes use red as the outer index, green
as the middle index, and blue as the inner index. Halftone8/27/64/125/216 have
2/3/4/5/6 levels per channel respectively. The five levels are
`00,40,80,BF,FF`. Halftone252 uses six red and blue levels
`00,33,66,99,CC,FF` and seven green levels `00,2B,55,80,AA,D5,FF`.
Halftone256 uses eight red and green levels `00,24,49,6D,92,B6,DB,FF` and four
blue levels `00,55,AA,FF`.

Halftone27/125 append opaque `C0C0C0` after the cube. Halftone8/64/216 append
opaque `C0C0C0,808080,800000,008000,000080,808000,800080,008080` in that order.
Halftone252/256 append no system colors. The JSON snapshot is authoritative for
all individual channel bytes and indices.

Verified on Windows: both capture and TUnit projects build with zero warnings;
the TUnit oracle passes 1/1. This genuine WPF oracle cannot run on Linux or macOS
and makes no claim of RPF parity or Native AOT support. The coverage MCP server
was consulted, but the emitted report excluded the test assembly and contained
no packages, so it supplies no meaningful oracle coverage metric.
