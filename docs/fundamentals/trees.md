# Element trees

[Docs](../README.md) > [Fundamentals](README.md) > Element trees

**In one line:** every element sits inside a parent element, up to the window, which makes a tree.

RPF tracks two trees of the same window.

## Choose between the two trees

The logical tree is the tree as you wrote it: the window, its panel, its button.

The visual tree also includes the elements inside each control's [template](templates.md). A button in the visual tree has a border, a presenter and a text block under it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    subgraph Logical["Logical tree"]
        direction TB
        W1(["Window"]):::view --> G1(["Grid"]):::view --> B1(["Button"]):::view
    end
    subgraph Visual["Visual tree"]
        direction TB
        W2(["Window"]):::view --> P2(["Window template parts"]):::neutral --> G2(["Grid"]):::view
        G2 --> B2(["Button"]):::view --> R2(["Border"]):::neutral
        R2 --> C2(["ContentPresenter"]):::neutral --> T2(["TextBlock"]):::neutral
    end
    Logical ~~~ Visual
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

| Question | Use |
| --- | --- |
| Which elements did I declare? | The logical tree. |
| What is drawn, down to the smallest part? | The visual tree. |

Resource lookup and [data context](../data/data-binding.md) inheritance mainly follow the logical tree. [Routed events](routed-events.md) follow the visual tree.

## Walk the logical tree

`LogicalTreeHelper` reads the logical tree.

```csharp
using System.Windows;

static void PrintLogical(DependencyObject node, int depth)
{
    Console.WriteLine($"{new string(' ', depth * 2)}{node.GetType().Name}");

    foreach (var child in LogicalTreeHelper.GetChildren(node))
    {
        if (child is DependencyObject element)
        {
            PrintLogical(element, depth + 1);
        }
    }
}
```

`GetParent` goes up. `FindLogicalNode` finds a child by name.

## Walk the visual tree

`VisualTreeHelper` reads the visual tree. It is in `System.Windows.Media`.

```csharp
using System.Windows;
using System.Windows.Media;

static T? FindVisualChild<T>(DependencyObject parent)
    where T : DependencyObject
{
    for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
    {
        var child = VisualTreeHelper.GetChild(parent, index);
        if (child is T match)
        {
            return match;
        }

        if (FindVisualChild<T>(child) is { } nested)
        {
            return nested;
        }
    }

    return null;
}
```

> [!WARNING]
> **Watch out: the visual tree is not there yet.** It exists only after layout has run. Search it from a `Loaded` handler or later.

Parts inside a template are private to the control. Prefer a property or a `Style` over digging into them.

## Find names

`FindName` looks up an `x:Name` in the name scope of the element you call it on. A name scope is the set of names that one part of the XAML keeps.

> [!WARNING]
> **Watch out: names inside a template are hidden.** A template has its own name scope, so a name inside it is not visible from the window.

## Find what is under a point

[Hit testing](../graphics/drawings-and-visuals.md) answers this. This example reads the name of the clicked element.

```csharp
private void OnClick(object sender, MouseButtonEventArgs e)
{
    Point where = e.GetPosition(canvas);
    HitTestResult? result = VisualTreeHelper.HitTest(canvas, where);
    if (result?.VisualHit is FrameworkElement element)
    {
        Title = element.Name;
    }
}
```

`InputHitTest` returns the element that input would go to. An element with `IsHitTestVisible` set to `false` is ignored.

## Watch loading reactively

This example prints the tree when the panel loads.

```csharp
using ReactiveUI.Primitives;

IDisposable subscription = panel.ObserveLoaded()
    .Subscribe(_ => PrintLogical(panel, 0));

subscription.Dispose();
```

## Go deeper

The reference lists [`LogicalTreeHelper`](../reference/system-windows-framework.md), [`VisualTreeHelper`](../reference/system-windows-media.md) and [`NameScope`](../reference/windows-base.md).

### How it works

A control sets its logical children when you give it content or items. `AddVisualChild` builds the visual tree. A template adds visual children that are not logical children.

| Feature | Parent it follows |
| --- | --- |
| Resource lookup | Logical parent, else visual parent |
| Routed events | Visual parent, else `GetUIParentCore()` |
| `FindName` | Walks up to the nearest name scope |
| `VisualTreeHelper.GetParent` | Visual parent only |

`FindName` uses the element's own name scope if it has one. Otherwise it uses the nearest one above. `FindLogicalNode` ignores name scopes. It searches depth first for a matching `Name`, starting with the node itself.

RPF raises `Loaded` as soon as a window is shown. For an element added later, it queues the event at `Loaded` priority and runs a layout pass first. It queues `Unloaded` in the same way. RPF cancels it if you put the element back under the same parent first.

### Exceptions and edge cases

| Call | Result |
| --- | --- |
| `VisualTreeHelper.GetChildrenCount` on a non-visual | `0` |
| `VisualTreeHelper.GetChild` on a non-visual | `ArgumentException` |
| `VisualTreeHelper.GetParent` on a non-visual | `null` |
| `LogicalTreeHelper.GetChildren` on a plain object | Empty list |
| `FindLogicalNode` with an empty name | `ArgumentException` |
| `LogicalTreeHelper.BringIntoView` on a non-framework node | `ArgumentException` |

`HitTest` with a `Visual` accepts point and geometry parameters only. Other parameter types throw `NotSupportedException`.

### Threading

`GetChild`, `GetChildrenCount`, `GetDpi`, `InputHitTest` and `FindName` need the element's thread.

### Performance

A tree walk visits every child, so keep the result if you need it often. `InputHitTest` may run a layout pass first when a text element is out of date.

### Extend or replace it

- Call `AddVisualChild` and `AddLogicalChild` in your own element.
- Override `VisualChildrenCount` and `GetVisualChild` so that walks and drawing see your children.

Pass callbacks to `HitTest` to get all [visuals](../graphics/drawings-and-visuals.md) at a point, from top to bottom.

```csharp
VisualTreeHelper.HitTest(
    canvas,
    filterCallback: null,
    result =>
    {
        Console.WriteLine(result.VisualHit);
        return HitTestResultBehavior.Continue;
    },
    new PointHitTestParameters(where));
```

Return `Stop` to end the search early.

### Source

- `src/RPF.PresentationFramework/LogicalTreeHelper.cs`
- `src/RPF.PresentationCore/VisualTreeHelper.cs`
- `src/RPF.PresentationFramework/FrameworkElement.NameScope.cs`
- `src/RPF.PresentationFramework/FrameworkElement.Lifecycle.cs`

## See also

- [Routed events](routed-events.md)
- [Control templates](templates.md)
- [Resources](resources.md)
