# UI Automation enumeration contracts

`RPF.UIAutomationTypes` supplies seventeen portable WPF enumeration contracts in the canonical `UIAutomationTypes` assembly. This development-preview package provides names, constants and type attributes for managed code. Its current public scope is the seventeen types listed below; additional private proposals do not expand that scope.

Use the portable WPF profile of `RPF.Sdk` to select the owner package automatically. For a headless project, reference the owner directly and replace the version placeholder with the version from your verified artifact or local feed. Keep RPF package versions aligned.

```xml
<ItemGroup>
  <PackageReference Include="RPF.UIAutomationTypes" Version="YOUR_ARTIFACT_VERSION" />
</ItemGroup>
```

The package contains `lib/net8.0`, `lib/net9.0`, `lib/net10.0`, and `lib/net11.0` implementations and XML documentation. A minimal use is:

```csharp
using System.Windows.Automation;
using System.Windows.Automation.Text;

TreeScope scope = TreeScope.Element | TreeScope.Children;
TextUnit unit = TextUnit.Word;
SupportedTextSelection selection = SupportedTextSelection.Single;
```

| Namespace | Types |
| --- | --- |
| `System.Windows.Automation` | `AsyncContentLoadedState`, `AutomationNotificationKind`, `AutomationNotificationProcessing`, `DockPosition`, `ExpandCollapseState`, `OrientationType`, `RowOrColumnMajor`, `ScrollAmount`, `StructureChangeType`, `SupportedTextSelection`, `SynchronizedInputType`, `ToggleState`, `TreeScope`, `WindowInteractionState`, `WindowVisualState` |
| `System.Windows.Automation.Text` | `TextPatternRangeEndpoint`, `TextUnit` |

`TreeScope` and `SupportedTextSelection` retain their genuine `FlagsAttribute`. `SynchronizedInputType` retains its genuine absence of that attribute. COM visibility and GUID attributes remain part of the runtime metadata contract where present; their presence alone does not implement COM activation.

The owner identity is `UIAutomationTypes, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Public signing preserves the compatibility identity; it does not establish a Microsoft signature or Microsoft provenance. The owner physically defines the seventeen enums and has no methods or type forwarders.

The package does not supply UI Automation clients, providers, identifiers, event delivery, accessibility trees or a native backend. The retained Linux replay demonstrates managed enum contracts and binding of a caller compiled against the genuine WPF reference. It establishes no Windows provider behavior.

[Validation evidence](validation/uiautomation-enums-2026-10-18/README.md) records the strict four-framework build, exact genuine-runtime metadata comparisons, genuine-reference-compiled caller replay, eleven SDK tests, and thirteen focused owner-admission tests. Archive admission requires exactly the four canonical framework DLLs; loader admission handles owner-name casing. The package catalog admits 23 IDs. The release-catalog test uses the actual new archive with manifest-only fixtures for the other packages; it establishes no complete-feed, signing or publishing result.

Adapted source is from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` under the MIT license. The package includes the full upstream license and source-provenance notice.
