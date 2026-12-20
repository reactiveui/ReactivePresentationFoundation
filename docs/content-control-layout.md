# Extending content-control layout

Ordinary WPF subclasses of `ContentControl` and `UserControl` override the inherited `MeasureOverride(Size constraint)` and `ArrangeOverride(Size arrangeBounds)` slots. Call base to lay out real default content or an explicit template; omit base when the subclass supplies all of its own layout. The slots remain declared by `Control`, matching the WPF API and genuine binary base calls. RPF uses internal content-policy dispatch rather than adding protected declarations to these classes.

```csharp
public class MeasuredView : UserControl
{
    public int MeasureCalls { get; private set; }

    protected override Size MeasureOverride(Size constraint)
    {
        MeasureCalls++;
        return base.MeasureOverride(constraint);
    }
}
```

Returning a custom arrangement size retains the framework's outer alignment behavior. Existing RPF subclasses that override the legacy Size-based Core methods and call base still reach the canonical overrides. Those extra Core extension points remain temporary compatibility debt: WPF seals the FrameworkElement Core implementations and uses a Rect-based arrangement Core. That final migration remains separate, including the Browser-owned override dependency.

A canonical override runs before default layout work. Its base call reads the current Template and Content after the callback's mutations. A no-base override replaces default layout work; property-change notifications continue their normal independent cleanup. Native WPF's internal callback order is not asserted. RPF's portable direct-content fallback and built-in brush/alignment styles are not a claim that every native WPF theme tree has been reproduced.

When an old visual's removal callback accepts newer content, the obsolete default-content request stops before marking that newer content dirty. It returns zero **content** size, leaving the invalidated request for a later ordinary layout pass; outer margins are applied once. It does not retry callbacks, detach the winning content again, or run cleanup after an exception. This is an explicit portable superseded-pass policy, not a native callback-order claim.

The [C# headless lab](../samples/LayoutControlLab/README.md) and the dashboard **Layout lab** compare replacement and base-forwarding ContentControl/UserControl scenes. The headless output includes actual geometry, callback counts, pixel samples, hit identities and small PNGs. The dashboard routes real resize and mode-button clicks through the same scene classes.

The validation record covers 2,290 passing Linux tests, unchanged WPF-compiled callers, thread/lifetime controls and actual raster output. The dashboard check builds and exercises the real window as an SDK library scene; it does not establish a complete executable/XAML or native-window launch. Native Windows and macOS verification remains pending.

The same allocation actor on .NET 10.0.12 observed unchanged construction costs (1,832 bytes for ContentControl/UserControl), zero allocation for cached layout and 72 bytes for invalidated content layout. No instance fields were added. Raw CPU timings are retained as diagnostics, without a speed-improvement claim.

Replacement layout and real base-content rendering, before and after resizing:

ContentControl replacement layout
Resized ContentControl replacement layout
UserControl base content
Resized UserControl base content

The subsequent [ItemsControl layout repair](items-control-layout-dispatch.md) extends inherited override dispatch to its existing item host. Headered/selector layout routes, proper ItemsPresenter/template hosting, framework Core sealing and native Windows/macOS visual verification remain separate work; these changes do not establish complete WPF or control-family parity.

ContentPresenter now derives from FrameworkElement, as in WPF, so it no longer inherits the ContentControl layout described above. It measures and arranges its single child in its whole slot; padding and content alignment belong to the control template around it. ContentControl without a control template still lays out its default content through the same internal presentation helper that the presenter uses.

Verified on Linux. Not verified on Windows or macOS.
