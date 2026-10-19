# MultiBinding parity evidence — 2026-10-19

The shared `MultiBindingParitySample` was built and run serially from the same XAML and C# sources as native Microsoft WPF, Windows Portable RPF, WSL2 Portable RPF through X11/XWayland, and WSL2 Portable RPF through native Wayland. All four routes produced this deterministic receipt:

```text
RPF_MULTI_BINDING_RECEIPT PASS | primary[True] initial=True,liveEdit=True,parameter=True,format=True,culture=True,elementNames=True,fallback=True,nullPolicy=True,oneTimeFrozen=True,oneTimeRefresh=True,nullToValue=True,attached=True,gallery=True,getters=True,clear=True,reapply=True | final=Katherine Coleman | secondary[True] initial=True,liveEdit=True,parameter=True,format=True,culture=True,elementNames=True,fallback=True,nullPolicy=True,oneTimeFrozen=True,oneTimeRefresh=True,nullToValue=True,attached=True,gallery=True,getters=True,clear=True,reapply=True | final=Katherine Coleman | isolated=True
```

The scenario covers inline and resource-backed definitions, ordered converter values, converter parameters and culture, canonical escaped composite formats, ElementName children, independent DataTemplate expressions, fallback and null policies, explicit OneTime refresh, attached `Grid.Row`, inspection getters, clear/reapply lifetime and isolation between two reusable workspaces. On both Windows routes, actual text input changed `Katherine` to `Dorothy` and immediately updated the ElementName preview, converter outputs, culture output, resource targets and first gallery row.

| Host | Result | Evidence | SHA-256 |
|---|---|---|---|
| Windows Microsoft WPF | PASS, all 32 workspace checks and isolation | [windows-wpf.png](windows-wpf.png) | `D0D55B4E761DF3D3941A3E5D3FDF624F5DDABA2106B94E141FF5B4F41DFEDCB9` |
| Windows Microsoft WPF typed input | `Dorothy` propagated to every live target | [windows-wpf-native-input.png](windows-wpf-native-input.png) | `F31C054428768F64A99F51554F67327FBF2C572177F329420F19D7FE5D70AB53` |
| Windows Portable RPF | PASS, all 32 workspace checks and isolation | [windows-rpf.png](windows-rpf.png) | `7FD5FC9C9F831C4350EAC9147F1D4FE54A8BEEABF2A650815B51404CEF259723` |
| Windows Portable RPF typed input | `Dorothy` propagated to every live target | [windows-rpf-native-input.png](windows-rpf-native-input.png) | `CBA8EB553A0391B99FECB00F749B3E887E3818CB045B2AAA9B7FCB207C42B518` |
| WSL2 X11/XWayland | PASS, `WAYLAND_DISPLAY` unset and `RPF_BACKEND=x11` | [wsl2-x11.png](wsl2-x11.png) | `5234CD092FC85080C50A5D4903A595B25B9E0EDFCEBEBBE58A2662D4AF802D47` |
| WSL2 native Wayland | PASS, `DISPLAY` unset and `RPF_BACKEND=wayland` | [wsl2-wayland.png](wsl2-wayland.png) | `B8D789729998B7A6B5E3975BC11D61FADDA2D1ECAECEE571BC655932695C53E7` |

The self-contained Linux executable used by both WSL2 routes has SHA-256 `0DFCB1B0A1E53BF6534A11D8CC2665F6A1375EC8EDCFA324BBD5410D3237CBF6`. A separate native Linux desktop was not available on this Windows host; the validation project retains native X11 and Wayland commands for an external Linux session. The WSL2 screenshots establish semantic and rendered output for both Linux backends, not physical Linux keyboard delivery.

Strict analyzer builds completed with zero warnings and errors for `RPF.Xaml.Compiler`, the SDK tests, `RPF.PresentationFramework` on net8.0/net9.0/net10.0/net11.0, the presentation tests, native WPF, Windows Portable RPF and the self-contained linux-x64 publish. Focused TUnit runs passed 8/8 compiler cases, 12/12 MultiBinding runtime cases and the direct missing-member fallback case. Mtpunittestmcp reported 80.16% line and 49.35% branch coverage for `MultiBindingElementEmitter`, plus 74.30% line and 58.51% branch coverage for `BindingValueObserver`, within those focused runs. These percentages describe the focused scope and are not whole-suite coverage claims.

Three issues were found and resolved during the shared-source validation:

- the compiler now removes WPF's leading `{}` escaped-markup prefix from `MultiBinding.StringFormat`;
- converter resource lookups are parenthesized before the `IMultiValueConverter` cast, including lexical fallback expressions;
- an unresolved CLR binding member now produces `DependencyProperty.UnsetValue`, allowing ordinary and aggregate fallback policy instead of terminating the application.

Aggregate TwoWay/OneWayToSource transfer and `ConvertBack`, BindingGroup transactions containing MultiBinding expressions, nested MultiBinding/PriorityBinding children, and complete validation/notification/delay behavior remain portable compatibility work. They are not Windows-only. HWND/Win32 interop, Windows UI Automation providers, shell/COM services and Windows-specific native hosting remain genuine Windows-only boundaries.
