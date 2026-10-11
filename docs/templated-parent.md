# Template origins and TemplatedParent

`FrameworkElement.TemplatedParent` now has WPF's public getter-only `DependencyObject` return contract. An ordinary WPF caller can keep its source and compiled getter reference when selecting the RPF SDK. The nullable metadata follows WPF's oblivious contract; an element outside a control template returns null.

```csharp
using System.Windows;
using System.Windows.Controls;

DependencyObject origin = templatePart.TemplatedParent;
if (origin is Control owner)
{
    // Use the control whose template created this part.
}
```

The origin identifies the control template that created the part. It is separate from the part's immediate visual parent, logical parent and DataContext. Existing ElementName lookup keeps template and explicit NameScope boundaries, while `RelativeSource.TemplatedParent` observes the same actual owner. Template replacement and retirement clear the old origin; nested template parts keep their own origin. Reentrant callbacks preserve a later accepted owner and its visual tree.

Applications compiled against older RPF versions encoded a `Control` getter return. Rebuild those assemblies after this update. RPF-only source that assigned the getter directly to `Control` can use `element.TemplatedParent as Control` or the pattern above, both valid WPF source. No public typed alias is added.

The repair retains one control-owner storage slot. A paired frozen C# actor observed these unchanged warm allocations over10,000 operations on the available Linux runtime:

| Operation | Before | After |
| --- | ---: | ---: |
| Public getter read | 0 B | 0 B |
| FrameworkElement construction | 1744.0152 B | 1744.0152 B |
| Cached control-template apply/retire cycle | 568 B | 568 B |
| Allocating positive control | 4120 B | 4120 B |

These are measured RPF paths, not native WPF performance comparisons. The lifetime checks retain a real bound template part, first hold its retired owner as a positive control, then release that owner and verify collection. Template mutation retains its owner-thread checks. The existing RPF getter-read policy is preserved; native WPF cross-thread getter behavior has not been established.

This update covers the operational FrameworkElement/control-template origin path. FrameworkContentElement's missing getter and nonvisual template-origin producers, the missing FrameworkTemplate base, and ContentPresenter's differing inheritance remain separate compatibility work. Standalone DataTemplate loading currently does not assign an origin. Windows and macOS runtime behavior remains to be verified on those operating systems.
