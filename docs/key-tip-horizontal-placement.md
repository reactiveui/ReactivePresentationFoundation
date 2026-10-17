# Key tip horizontal placement

`System.Windows.Controls.KeyTipHorizontalPlacement` defines nine horizontal anchor pairs in the `System.Windows.Controls.Ribbon` assembly. Its underlying type is `int`. Each name identifies a key tip anchor and the target anchor it aligns with:

| Value | Constant | Key tip anchor | Target anchor |
| ---: | --- | --- | --- |
| 0 | `KeyTipLeftAtTargetLeft` | Left edge | Left edge |
| 1 | `KeyTipLeftAtTargetCenter` | Left edge | Center |
| 2 | `KeyTipLeftAtTargetRight` | Left edge | Right edge |
| 3 | `KeyTipCenterAtTargetLeft` | Center | Left edge |
| 4 | `KeyTipCenterAtTargetCenter` | Center | Center |
| 5 | `KeyTipCenterAtTargetRight` | Center | Right edge |
| 6 | `KeyTipRightAtTargetLeft` | Right edge | Left edge |
| 7 | `KeyTipRightAtTargetCenter` | Right edge | Center |
| 8 | `KeyTipRightAtTargetRight` | Right edge | Right edge |

Use the enum to represent a placement choice:

```csharp
using System.Windows.Controls;

KeyTipHorizontalPlacement placement =
    KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
```

This is a constant contract. The declaration does not implement keyboard key tips, placement execution, or `ActivatingKeyTipEventArgs`.

Executable coverage is **N/A** because the enum declares no executable methods. The actual Ribbon product passes a strict Release build and complete raw metadata comparison, including rejection of all 78 metadata leaf mutations. All three final isolated genuine-reference caller replays pass on .NET 10.0.13; see the [accepted joint validation receipt](validation/ribbon-enum-contracts-2026-10-17/README.md). Its source-only archive is independently verified. See the [validation fixture](../validation/KeyTipHorizontalPlacementParityV1717/README.md) for scope and reproduction. Key tip placement execution remains outside this declaration contract.
