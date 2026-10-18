# Presentation enum contracts

PresentationCore declares this cohort of 20 enums across layout, drag/drop, diagnostics, ink, interop, animation, effects, imaging, and intersection values. The exact scope contains 90 public field rows: 70 named constants and one `value__` field per enum. `System.Windows.Media.Animation.PathAnimationSource` uses `System.Byte`; the other 19 enums use `System.Int32`. Only `DragDropEffects` and `DragDropKeyStates` carry `[Flags]`.

The tables list every named constant, grouped by namespace.

## System.Windows

| Enum | Named values |
| --- | --- |
| `DragAction` | `Continue=0`, `Drop=1`, `Cancel=2` |
| `DragDropEffects` `[Flags]` | `Scroll=-2147483648`, `All=-2147483645`, `None=0`, `Copy=1`, `Move=2`, `Link=4` |
| `DragDropKeyStates` `[Flags]` | `None=0`, `LeftMouseButton=1`, `RightMouseButton=2`, `ShiftKey=4`, `ControlKey=8`, `MiddleMouseButton=16`, `AltKey=32` |
| `SizeToContent` | `Manual=0`, `Width=1`, `Height=2`, `WidthAndHeight=3` |
| `TextTrimming` | `None=0`, `CharacterEllipsis=1`, `WordEllipsis=2` |

`DragDropEffects.Scroll` occupies the signed `Int32` sign bit (`int.MinValue`). `All` is the named composite `Scroll | Copy | Move`, with value `-2147483645`; it excludes `Link`. Neither flags enum defines duplicate-value aliases. `SizeToContent` and `TextTrimming` retain `[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]`.

## Diagnostics, ink, and interop

| Namespace | Enum | Named values |
| --- | --- | --- |
| `System.Windows.Diagnostics` | `VisualTreeChangeType` | `Add=0`, `Remove=1` |
| `System.Windows.Ink` | `RecognitionConfidence` | `Strong=0`, `Intermediate=1`, `Poor=2` |
| `System.Windows.Ink` | `StylusTip` | `Rectangle=0`, `Ellipse=1` |
| `System.Windows.Interop` | `D3DResourceType` | `IDirect3DSurface9=0` |
| `System.Windows.Interop` | `RenderMode` | `Default=0`, `SoftwareOnly=1` |

## Media and animation

| Namespace | Enum | Named values |
| --- | --- | --- |
| `System.Windows.Media` | `IntersectionDetail` | `NotCalculated=0`, `Empty=1`, `FullyInside=2`, `FullyContains=3`, `Intersects=4` |
| `System.Windows.Media.Animation` | `EasingMode` | `EaseIn=0`, `EaseOut=1`, `EaseInOut=2` |
| `System.Windows.Media.Animation` | `PathAnimationSource` (`Byte`) | `X=0`, `Y=1`, `Angle=2` |
| `System.Windows.Media.Animation` | `SlipBehavior` | `Grow=0`, `Slip=1` |

## Effects and imaging

| Namespace | Enum | Named values |
| --- | --- | --- |
| `System.Windows.Media.Effects` | `EdgeProfile` | `Linear=0`, `CurvedIn=1`, `CurvedOut=2`, `BulgedUp=3` |
| `System.Windows.Media.Effects` | `SamplingMode` | `NearestNeighbor=0`, `Bilinear=1`, `Auto=2` |
| `System.Windows.Media.Effects` | `ShaderRenderMode` | `Auto=0`, `SoftwareOnly=1`, `HardwareOnly=2` |
| `System.Windows.Media.Imaging` | `PngInterlaceOption` | `Default=0`, `On=1`, `Off=2` |
| `System.Windows.Media.Imaging` | `Rotation` | `Rotate0=0`, `Rotate90=1`, `Rotate180=2`, `Rotate270=3` |
| `System.Windows.Media.Imaging` | `TiffCompressOption` | `Default=0`, `None=1`, `Ccitt3=2`, `Ccitt4=3`, `Lzw=4`, `Rle=5`, `Zip=6` |

These are symbolic declaration contracts. Their presence does not establish drag/drop delivery, gesture recognition, native D3D integration, ink recognition, rendering effects, imaging codecs, animation, layout, or text-trimming behavior in consuming APIs.

## Verification

The strict Release PresentationCore build for the composed v206 candidate passed in 27.32 seconds with zero warnings and zero errors. The actual assembly comparison passed for all 20 types and 90 public field rows, with no owner exemption. Source and build-input guards passed. Narrow conditional analyzer suppressions preserve canonical ABI names and signed flags without adding public Release metadata. Existing analyzer attributes were globally qualified where the new `System.Windows.Diagnostics` namespace would otherwise shadow `System.Diagnostics`; those edits change no executable behavior. See [the parity validation record](../validation/NextEnumContractsParityV201/README.md).

The WindowsDesktop 10.0.13 reference extraction was independently reproduced byte for byte; the canonical self-comparison and 19 negative controls passed. Discovery inventories all 109 canonical public PresentationCore enums, while this acceptance result covers only the exact 20-type cohort. It does not update historical repository-wide API baseline totals or establish all-enum parity. Reference metadata inspection did not execute Microsoft code.

Coverage is **N/A for this declaration-only cohort**. Its actual PE has zero scoped MethodDef rows and its paired portable PDB has zero scoped source sequence points. The proof checks CodeView GUID, stamp, and age 1 and is tied to candidate MVID `a5443bf3-b7c0-4356-86d6-83d9a65a7c64`. It makes no 100% runtime-coverage claim and assigns no coverage percentage to PresentationCore as a whole. See [the declaration proof](../validation/NextEnumContractsParityV201/DeclarationProof/README.md).

## Additional enum candidate — 17 October 2026

The [new scoped validation receipt](validation/presentation-enum-contracts-2026-10-17/README.md) records `ApplicationGesture` (44 named constants; 45 public field rows) and `IsOffscreenBehavior` (`Default=0`, `Onscreen=1`, `Offscreen=2`, `FromClip=3`; 5 public field rows), plus canonical localization attributes on `FlowDirection`, `TextAlignment` and `TextWrapping`. It also records 17 globally qualified CodeAnalysis attributes in six PresentationFramework files to avoid `System.Windows.Diagnostics` namespace shadowing.

The root's composed v220 candidate passes strict metadata comparison for all 109 canonical PresentationCore enums and the paired PE/PDB declaration-only proof, with strict .NET 10 PresentationCore and PresentationFramework builds reporting zero warnings/errors. This full-scope result includes the pending `TextDataFormat` CSV enum repair and does not certify a fully closed committed baseline. Associated Clipboard/DataFormats/Rust executable work still requires separate runtime and coverage acceptance. The earlier 20-type result above keeps its original actor and scope.

## PresentationFramework enum declarations — 17 October 2026

The [v231 framework validation receipt](validation/framework-enum-contracts-2026-10-17/README.md) records 69 added PresentationFramework enums and five existing-enum repairs. The new declarations cover calendar/data-grid/control values, annotations, documents, navigation, message boxes, shell and window settings. Their four fixed cohorts contain 20/20/20/9 types and 85/111/121/49 public field rows, respectively: 366 rows and 297 named constants in total. Exact type inventories, all literals and attributes, and an archive of the actual promoted sources are retained in the receipt.

The complete strict actual comparison passes for all **95 canonical public PresentationFramework enums**, with 508 public field rows and 413 named literals, and no actual-owner exemption. This includes the 26 previously present enums, with five repaired. `Orientation`, `HorizontalAlignment`, `VerticalAlignment` and `PlacementMode` gain canonical localization attributes. `PlacementMode.AbsolutePoint` becomes 5 and `Mouse` becomes 7. `ShutdownMode` changes underlying storage from `Int32` to `Byte`.

**External consumers must recompile.** Old compiled RPF constants can encode `Mouse` as 5 and `AbsolutePoint` as 7; the corrected contract interprets those values in reverse. Recompilation fixes embedded constants but does not migrate persisted numeric data. Applications must migrate stored values according to their originating contract and intended meaning; no silent automatic alias is provided. `ShutdownMode` also changes its ABI/storage and marshalling contract, so review any assumptions that it occupies an `Int32`.

The strict Release .NET 10 PresentationFramework build passes with zero warnings/errors. The matching actual PE/PDB proof establishes declaration-only coverage **N/A** for these 95 enums, with zero owned methods or sequence points. Internal consumer closure and relevant runtime regressions remain pending in that frozen receipt, along with full package closure. The later [03:13 UTC hourly receipt](validation/hourly-regression-2026-10-17-0313/report.md) records eight Linux .NET 10 internal consumer rebuilds, 2,884 passing existing tests and two successful samples against the hash-guarded composition containing these enum changes. This establishes no whole-WPF parity, drag/drop UI delivery or new popup, window, message-box, navigation or shell runtime behavior. The earlier PresentationCore receipts retain their own actors and acceptance boundaries.

## Current runtime metadata note — 18 October 2026

`JournalOwnership` now follows the genuine WPF runtime's `Serializable` flag.
WPF's generated reference assembly omits that flag, so the earlier exact-REF
result remains tied to its historical actor. See the
[current contract guide](serializable-enum-contracts.md) and
[four-target validation record](validation/serializable-enums-2026-10-18/README.md).
