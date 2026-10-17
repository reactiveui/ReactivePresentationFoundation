# RibbonDismissPopupMode

`RibbonDismissPopupMode` is a public enum with underlying type `System.Int32` in namespace `System.Windows.Controls.Ribbon`, assembly `System.Windows.Controls.Ribbon` (`System.Windows.Controls.Ribbon.dll`). Its current source is [RibbonDismissPopupMode.cs](../src/RPF.Ribbon/RibbonDismissPopupMode.cs).

| Member | Value | Meaning |
| --- | --- | --- |
| `Always` | `0` | Always dismisses the popup. |
| `MousePhysicallyNotOver` | `1` | Dismisses the popup when the mouse is physically outside it. |

Use a typed variable to represent a mode:

```csharp
System.Windows.Controls.Ribbon.RibbonDismissPopupMode mode =
    System.Windows.Controls.Ribbon.RibbonDismissPopupMode.MousePhysicallyNotOver;
```

This enum supplies constants only. Actual popup dismissal producers and control behavior are outside this contract; the example does not dismiss a popup or provide mouse hit testing.

The [parity fixture](../validation/RibbonDismissPopupModeParityV1719/README.md) describes the checks. Coverage is **N/A** because this enum has zero executable methods. The actual Ribbon product passes a strict Release build and complete raw metadata comparison, including rejection of all 29 metadata leaf mutations. All three final isolated genuine-reference caller replays pass on .NET 10.0.13; see the [accepted joint validation receipt](validation/ribbon-enum-contracts-2026-10-17/README.md). Its source-only archive is independently verified. Popup dismissal behavior remains outside this declaration contract.
