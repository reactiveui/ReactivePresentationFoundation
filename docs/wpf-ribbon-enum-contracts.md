# WPF Ribbon enum contracts

These public `System.Int32` enums belong to `System.Windows.Controls.Ribbon`, supplied by `RPF.Ribbon`. Each has no explicit custom attributes and is not a flags enum.

| Type | Named values | Meaning |
| --- | --- | --- |
| `RibbonApplicationMenuItemLevel` | `Top = 0`, `Middle = 1`, `Sub = 2` | Application menu item level. |
| `RibbonImageSize` | `Collapsed = 0`, `Small = 1`, `Large = 2` | Image-size selection. Source comments describe small as usually 16 × 16 pixels and large as usually 32 × 32 pixels at 96 dpi. |
| `RibbonSplitButtonLabelPosition` | `Header = 0`, `DropDown = 1` | Label placement with the header or drop-down part. |

The declarations establish names and numeric values. Image sizing, label placement, menu interaction, rendering, and other Ribbon control behavior are outside this validation.

The [validation dossier](validation/ribbon-enums-2026-10-18/README.md) retains source, licensing, build evidence, and exact metadata comparisons against genuine WPF 10.0.13 reference and runtime assemblies. All six comparisons passed. These were metadata inspections, not Windows runtime behavior tests.
