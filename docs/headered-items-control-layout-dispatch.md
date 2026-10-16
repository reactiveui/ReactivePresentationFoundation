# HeaderedItemsControl layout dispatch

This bounded change routes HeaderedItemsControl through the inherited canonical `Control.MeasureOverride(Size constraint)` and `Control.ArrangeOverride(Size arrangeBounds)` callbacks. An application override can replace default layout by returning its own size, or call base to request the existing portable header, item and explicit-template behavior. It adds no product fields or public/protected owned callback slots.

Previously, HeaderedItemsControl measured its header before entering an application measure override, added that header height after the application result, and bypassed the application arrange override. Explicit control templates bypassed both callbacks. The frozen genuine-reference and actual SDK callers reproduce all three dispatch failures; a direct Selector subclass is already healthy through the published ItemsControl route.

Default work now sits in the existing internal Control content hooks. The legacy RPF Size-based Core slots stay open as pure base forwards, preserving existing RPF extensions while the inherited canonical callbacks remain declared by Control. A base call from an application override therefore keeps the canonical declaring owner.

## Application behavior

```csharp
public sealed class BadgeGroup : HeaderedItemsControl
{
    protected override Size MeasureOverride(Size constraint) => new(40, 24);
    protected override Size ArrangeOverride(Size arrangeBounds) => new(40, 24);
}
```

This replaces default header/item layout. To retain it, call `base.MeasureOverride(constraint)` and `base.ArrangeOverride(arrangeBounds)` instead. Canonical entry occurs before default work, so mutations made by that entry are read as current Header/Template state by the base implementation. Accepted property/tree changes still run independently of whether layout calls base.

HeaderedItemsControl retains its own explicit-template branch: base forwarding can apply and lay out a control template. This differs from the current portable ItemsControl default, which intentionally ignores Template. No general ItemsPresenter or native theme behavior is added here.

## Scope and verification

The initial before journal records header/item first realization, stable caching, explicit-template factory suppression/bypass, current-header replacement, template changes during child measurement, header detach replacement and exact original exception identity. The existing invalid-pass behavior remains: a child that changes Template can leave the current measure/arrange pass invalid; a separately requested pass converges. This change adds no retries or broad layout authority mechanism.

The current Linux closure passes 2,386 tests: 432 WB, 1,781 PF and 173 Skia, with no failures or skips. Sixteen new PF rows cover no-base/base forwarding, margin once, retained header geometry, explicit templates, current-state callback changes, legacy Core forwarding, Selector controls, foreign-thread rejection, collapsed recovery and held/released lifetime on a still-live owner thread. Two Skia rows check returned-size alignment, green header/blue item pixels, hit identity and resizing. The [validation record](validation/headered-items-control-layout-dispatch/README.md) pins the normal builds, complete body/metadata comparison and same-actor observations.

The same frozen .NET10.0.12 allocation actor records 36 rows before/after. Thirty-five allocation totals match exactly, including ordinary DO construction120B, GetValue0B, cached passes0B and the warmed headered-constructor protocol11366.140625B/op. The no-header/no-base/template invalidation case drops72B to0B because default template work is skipped. These are protocol observations, not fixed instance-size or CPU speed claims; raw cold/warm results and positive/foreign-thread controls remain pinned.

The [C# layout lab](../samples/LayoutControlLab/README.md) adds two header scenes; the dashboard Layout lab exposes the same scenes through routed mode/resize buttons. Headless rendering or SDK library-scene execution is separate from a native window or complete dashboard executable/XAML build.

![Canonical replacement returns its own extent](validation/headered-items-control-layout-dispatch/images/HeaderedLayoutProbe-replace-small.png)
![Base forwarding lays out the green header above the blue item](validation/headered-items-control-layout-dispatch/images/HeaderedLayoutProbe-base-small.png)

MenuItem retains its own Core overrides and is only partially affected. ListBox, ComboBox, TabControl and HeaderedContentControl require separate dispatch work. Canonical final FrameworkElement Core slots remain blocked in part by the excluded Browser-owned legacy override; Browser sources are untouched. Native Windows theme layout and callback ordering remain unverified.
