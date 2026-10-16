# Automation enum contracts

RPF supplies six complete WPF enum contracts in `PresentationCore`:

| Namespace | Enum | Literals |
| --- | --- | ---: |
| `System.Windows.Automation` | `AutomationHeadingLevel` | 10 |
| `System.Windows.Automation` | `AutomationLiveSetting` | 3 |
| `System.Windows.Automation.Peers` | `AutomationControlType` | 39 |
| `System.Windows.Automation.Peers` | `AutomationEvents` | 21 |
| `System.Windows.Automation.Peers` | `AutomationOrientation` | 3 |
| `System.Windows.Automation.Peers` | `PatternInterface` | 21 |

Their public owners, names, underlying `int` type, flags and all 97 literal values match the pinned WPF reference declarations. They have no `FlagsAttribute` or additional custom attributes.

```csharp
using System;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

AutomationControlType controlType = AutomationControlType.Button;
AutomationLiveSetting announcement = AutomationLiveSetting.Polite;
Console.WriteLine($"{controlType}: {announcement}");
```

These declarations provide prerequisites for later automation contracts. They do not implement automation peers, provider assemblies, pattern behavior, accessibility events, or a Linux AT-SPI2 tree. RPF's optional D-Bus transport is a separate foundation; an accessible application tree still needs a bridge and screen-reader validation.

[Validation and reproducible callers](validation/automation-enums/README.md) cover exact public metadata, unchanged existing PresentationCore code and six exhaustive contract tests. Validation ran on Linux managed actors; native Windows and macOS accessibility behavior was not tested by this change.
