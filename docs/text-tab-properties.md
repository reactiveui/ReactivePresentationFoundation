# Text tab properties

`System.Windows.Media.TextFormatting.TextTabProperties` describes a user-defined tab stop through four getter-only properties. The PresentationCore implementation has actual-product tests, exact public metadata comparison, genuine-reference consumer replay and whole new-file coverage; the [dated dossier](validation/text-tab-properties-2026-10-18/README.md) records that boundary.

Its sole public constructor takes four required arguments, in this order: `TextTabProperties(TextTabAlignment alignment, double location, int tabLeader, int aligningChar)`. Use these exact names for named arguments:

```csharp
using System.Windows.Media.TextFormatting;

var tab = new TextTabProperties(
    alignment: TextTabAlignment.Character,
    location: 120.0,
    tabLeader: '.',
    aligningChar: ',');

// tab.Alignment == TextTabAlignment.Character
// tab.Location == 120.0
// tab.TabLeader == (int)'.'
// tab.AligningCharacter == (int)','
```

`Alignment` describes how text is aligned at the tab location. The existing `TextTabAlignment` enum provides `Left = 0`, `Center = 1`, `Right = 2` and `Character = 3`. `Character` describes alignment at the character identified by `AligningCharacter`. `Location` stores the tab location; `TabLeader` identifies the character used to display the tab leader. The constructor parameter for `AligningCharacter` is named `aligningChar`.

The canonical constructor stores all four supplied values without validation, clamping or normalization. Undefined alignment values, including negative values and signed `int` endpoints, are accepted. `Location` accepts every `double`, including negative values, signed zero, subnormal values, finite extremes, infinities and NaNs. The implementation preserves the exact supplied bits, including negative zero and NaN payloads. `TabLeader` and `AligningCharacter` accept the full signed `int` range, including negative values, surrogate values and values above the Unicode scalar range. Their character-related meanings do not impose Unicode validation.

The public properties have no setters. This class supplies no tab-position calculation, text measurement, leader generation, shaping, layout, rendering or native formatter integration. Constructing an instance does not establish that a text engine consumes it. The existing enum is reused without modification. These semantics are supported by the pinned WPF source and actual-product validation; they are not observations from executing Windows WPF.
