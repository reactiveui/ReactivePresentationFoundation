# UI Automation enumeration contracts

`RPF.UIAutomationTypes` supplies twenty-five portable WPF enumeration contracts in the canonical `UIAutomationTypes` assembly. This development-preview package provides names, constants and type attributes for managed code. Its current public scope is the twenty-five types listed below.

Use the portable WPF profile of `ReactiveUI.RPF.Sdk` to select the owner package automatically. For a headless project, reference the owner directly and replace the version placeholder with the version from your verified artifact or local feed. Keep RPF package versions aligned.

```xml
<ItemGroup>
  <PackageReference Include="RPF.UIAutomationTypes" Version="YOUR_ARTIFACT_VERSION" />
</ItemGroup>
```

The package contains `lib/net8.0`, `lib/net9.0`, `lib/net10.0`, and `lib/net11.0` implementations and XML documentation. A minimal use is:

```csharp
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

TreeScope scope = TreeScope.Element | TreeScope.Children;
TextUnit unit = TextUnit.Word;
SupportedTextSelection selection = SupportedTextSelection.Single;
ProviderOptions options = ProviderOptions.ServerSideProvider;
```

| Namespace | Types |
| --- | --- |
| `System.Windows.Automation` | `AsyncContentLoadedState`, `AutomationNotificationKind`, `AutomationNotificationProcessing`, `DockPosition`, `ExpandCollapseState`, `OrientationType`, `RowOrColumnMajor`, `ScrollAmount`, `StructureChangeType`, `SupportedTextSelection`, `SynchronizedInputType`, `ToggleState`, `TreeScope`, `WindowInteractionState`, `WindowVisualState` |
| `System.Windows.Automation.Text` | `AnimationStyle`, `BulletStyle`, `CapStyle`, `FlowDirections`, `HorizontalTextAlignment`, `OutlineStyles`, `TextDecorationLineStyle`, `TextPatternRangeEndpoint`, `TextUnit` |
| `System.Windows.Automation.Provider` | `ProviderOptions` |

`TreeScope`, `SupportedTextSelection`, `FlowDirections`, `OutlineStyles` and `ProviderOptions` retain their genuine `FlagsAttribute`. `SynchronizedInputType` retains its genuine absence of that attribute. COM visibility and GUID attributes remain part of the runtime metadata contract where present; their presence alone does not implement COM activation. `ProviderOptions` is physically defined by `UIAutomationTypes` despite its provider namespace.

The owner identity is `UIAutomationTypes, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves the compatibility identity; it does not establish a Microsoft signature or Microsoft provenance. The owner physically defines the twenty-five enums and has no methods or type forwarders.

The package does not supply UI Automation clients, providers, identifiers, event delivery, accessibility trees or a native backend. The retained Linux replay demonstrates managed enum contracts and binding of a caller compiled against the genuine WPF reference. It establishes no Windows provider behavior or parity with the whole UI Automation API.

[Current extension evidence](validation/uiautomation-additional-enums-2026-10-18/README.md) records the strict four-framework build, eight added enum comparisons, full twenty-five-enum genuine-runtime comparison and genuine-reference-compiled caller replay, and actual package check. The genuine reference omits some runtime COM attributes; exact runtime parity is recorded separately from expected reference mismatches.

[Historical seventeen-enum evidence](validation/uiautomation-enums-2026-10-18/README.md) retains eleven SDK tests, thirteen focused owner-admission tests, coverage gates and three rejection controls against that earlier snapshot. Those tests and controls were not rerun as part of the twenty-five-enum extension. Archive admission requires exactly the four canonical framework DLLs; loader admission handles owner-name casing. The unchanged package catalog admits 23 IDs. The current single-package check uses the actual new archive. The historical release-catalog test used manifest-only fixtures for the other packages. Neither establishes a complete-feed, signing or publishing result.

Adapted source is from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` under the MIT license. The package includes the full upstream license and source-provenance notice.
