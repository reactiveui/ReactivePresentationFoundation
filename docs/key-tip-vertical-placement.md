# KeyTipVerticalPlacement

`System.Windows.Controls.KeyTipVerticalPlacement` is an `Int32` enum in the
`System.Windows.Controls.Ribbon` assembly. Its nine constants describe a key tip
vertical anchor paired with a target vertical anchor:

| Member | Value | Key tip anchor | Target anchor |
| --- | --- | --- | --- |
| `KeyTipTopAtTargetTop` | 0 | Top | Top |
| `KeyTipTopAtTargetCenter` | 1 | Top | Center |
| `KeyTipTopAtTargetBottom` | 2 | Top | Bottom |
| `KeyTipCenterAtTargetTop` | 3 | Center | Top |
| `KeyTipCenterAtTargetCenter` | 4 | Center | Center |
| `KeyTipCenterAtTargetBottom` | 5 | Center | Bottom |
| `KeyTipBottomAtTargetTop` | 6 | Bottom | Top |
| `KeyTipBottomAtTargetCenter` | 7 | Bottom | Center |
| `KeyTipBottomAtTargetBottom` | 8 | Bottom | Bottom |

A consumer can name a placement as a typed enum value:

```csharp
using System.Windows.Controls;

KeyTipVerticalPlacement placement =
    KeyTipVerticalPlacement.KeyTipCenterAtTargetBottom;
```

The [source declaration](../src/RPF.Ribbon/KeyTipVerticalPlacement.cs) contains
constants and zero executable methods, so executable line coverage is **N/A**.
The [parity fixture](../validation/KeyTipVerticalPlacementParityV1718/README.md) documents the checks. The actual Ribbon product passes a strict Release build and complete raw metadata comparison, including rejection of all 78 metadata leaf mutations. All three final isolated genuine-reference caller replays pass on .NET 10.0.13; see the [accepted joint validation receipt](validation/ribbon-enum-contracts-2026-10-17/README.md). Its source-only archive is independently verified. Runtime key tip behavior remains outside this declaration contract.
