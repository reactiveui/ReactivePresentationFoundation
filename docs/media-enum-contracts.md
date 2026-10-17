# Media enum contracts

PresentationCore declares 20 media-related enums in this cohort: 17 in `System.Windows.Media`, two in `System.Windows.Media.Effects`, and one in `System.Windows.Media.Imaging`. Together they expose 79 public field rows: 59 named constants and one `value__` field for each enum. Every enum uses `System.Int32`; `BitmapCreateOptions` has `[Flags]`. Existing `Stretch` and `BitmapCacheOption` are outside this cohort. `KeyTimeType` is owned by a separate animation contract and is not included here.

The public names and values are:

| Enum | Named values |
|---|---|
| `AlignmentX` | `Left=0`, `Center=1`, `Right=2` |
| `AlignmentY` | `Top=0`, `Center=1`, `Bottom=2` |
| `BitmapScalingMode` | `Unspecified=0`, `Linear=1`, `LowQuality=1` (alias of `Linear`), `Fant=2`, `HighQuality=2` (alias of `Fant`), `NearestNeighbor=3` |
| `BrushMappingMode` | `Absolute=0`, `RelativeToBoundingBox=1` |
| `CachingHint` | `Unspecified=0`, `Cache=1` |
| `ClearTypeHint` | `Auto=0`, `Enabled=1` |
| `ColorInterpolationMode` | `ScRgbLinearInterpolation=0`, `SRgbLinearInterpolation=1` |
| `EdgeMode` | `Unspecified=0`, `Aliased=1` |
| `FillRule` | `EvenOdd=0`, `Nonzero=1` |
| `GeometryCombineMode` | `Union=0`, `Intersect=1`, `Xor=2`, `Exclude=3` |
| `GradientSpreadMethod` | `Pad=0`, `Reflect=1`, `Repeat=2` |
| `KernelType` | `Gaussian=0`, `Box=1` |
| `PenDashCap` | `Flat=0`, `Round=2`, `Triangle=3` |
| `PenLineCap` | `Flat=0`, `Square=1`, `Round=2`, `Triangle=3` |
| `PenLineJoin` | `Miter=0`, `Bevel=1`, `Round=2` |
| `RenderingBias` | `Performance=0`, `Quality=1` |
| `SweepDirection` | `Counterclockwise=0`, `Clockwise=1` |
| `TileMode` | `None=0`, `FlipX=1`, `FlipY=2`, `FlipXY=3`, `Tile=4` |
| `ToleranceType` | `Absolute=0`, `Relative=1` |
| `BitmapCreateOptions` `[Flags]` | `None=0`, `PreservePixelFormat=1`, `DelayCreation=2`, `IgnoreColorProfile=4`, `IgnoreImageCache=8` |

The enum names define symbolic API values. `[Flags]` on `BitmapCreateOptions` marks its values as combinable bits; it does not establish that every consuming API implements every combination. These declarations describe metadata and accepted symbolic values only. They do not claim imaging, rendering, caching, geometry, or other runtime behavior.

## Verification

The strict Release PresentationCore build for the composed v156 candidate succeeded in 42.56 seconds with zero warnings and zero errors. The actual assembly comparison passed for all 20 enum types and 79 public field rows, with no owner exemptions. The source, dependency, build-input, and inventory guards passed. The Release metadata contains no conditional analyzer-suppression attributes for this scope. See [the parity validation record](../validation/MediaEnumContractsParity/README.md).

The canonical reference extraction was independently reproduced byte for byte, and all 19 retained negative controls passed. The evidence compares declarations against pinned WindowsDesktop 10.0.13 reference metadata; it does not execute Microsoft code.

Coverage is **N/A for this 20-enum declaration-only cohort**. The actual candidate PE has zero MethodDef rows for these enums. Its portable PDB matches the PE CodeView GUID, stamp, and age, and contains zero source sequence points for the 20 declaration files. The proof is tied to candidate MVID `ca50accf-3127-40bb-9ff0-fdcf5b5a4398`. This does not claim 100% coverage, or assign any coverage percentage to PresentationCore as a whole. Details are in [the declaration proof README](../validation/MediaEnumDeclarationProof/README.md).
