# Headered content layout callbacks

This bounded change makes subclasses of `HeaderedContentControl` participate in the inherited `Control.MeasureOverride(Size constraint)` and `Control.ArrangeOverride(Size arrangeBounds)` pipeline. The class remains open and declares neither canonical protected override itself. Calling base requests the existing header-above-content presentation or the explicit control template. Returning without base replaces that default layout work. `FrameworkElement` still handles the outer margin and returned-size alignment.

```csharp
using System.Windows;
using System.Windows.Controls;

public sealed class Badge : HeaderedContentControl
{
    public int MeasureCalls { get; private set; }
    public int ArrangeCalls { get; private set; }

    protected override Size MeasureOverride(Size constraint)
    {
        MeasureCalls++;
        return base.MeasureOverride(constraint);
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        ArrangeCalls++;
        return base.ArrangeOverride(arrangeBounds);
    }
}
```

The old RPF `MeasureCore(Size)` and `ArrangeCore(Size)` extension points remain open as base-forwarding bridges. Existing RPF subclasses which forward those calls continue into canonical callbacks. New application layout extensions should use the canonical inherited slots. This change does not seal FrameworkElement Core methods or migrate Browser/Servo code.

An explicit template still delegates through ContentControl's existing internal hook and content-version cleanup. When an application callback clears Template before calling base, the HeaderedContentControl hook reads the current property and selects composed presenters; it no longer enters ContentControl's direct-content path with a visual already owned by a presenter. No new cleanup fence, version field, retry or lifecycle algorithm is added.

`HeaderedContentLayoutProbe` in `samples/LayoutControlLab` demonstrates both choices with a real header: replacement draws a red returned extent; base forwarding lays out a four-pixel green header above blue content. The headless lab exports both modes before/after resize, including desired/render/bounds, callback counts, header/content pixels and pointer identity. OperationsDashboard's Layout lab exposes the same modes with routed resize/mode buttons. Software-rendered output or an SDK library-scene check alone does not establish native window hosting or a complete executable/XAML build.

Validation passes 2,452 Linux tests: 439 WindowsBase, 1,838 PresentationFramework and 175 Skia. Sixteen new PF rows cover canonical replacement/base/cache, explicit templates, live Header/Content/Template changes, content factory first errors/current ownership, invalid-pass recovery, legacy forwarding, margin, collapse, wrong-thread rejection and live-idle collection with a held-root positive control. Two new raster rows cover header/content pixels, hit identity and resize. The same original genuine-reference and actual SDK binaries pass all eight public entries after three previously skipped untemplated cases failed before. Normal project compilation and the actual SDK dashboard library scene pass; this is not a claim that the complete dashboard executable or native window host ran.

The fixed .NET10.0.12 allocation actor preserves constructor/read/cached/positive controls and 25 of 32 paired rows exactly. Seven replacement-mode rows allocate less because no-base callbacks skip default work. Raw timings are diagnostic and do not establish a CPU ranking. [Validation and provenance](../validation/headered-content-control-layout-dispatch/README.md) retain exact source, runtime, actor and compiler inputs, plus the original before errors.

Separate base-class debt requires review before derived-control work. The frozen BEFORE journal records an outer selector result retained after a nested Header change, outer formatted text differing from current Header, and a nested Template=null notification attempting to reattach an already attached presenter. In the latter diagnostic, Header/Content replacement statements and the sentinel throw are never reached. These routines remain byte-for-byte unchanged; successful layout-dispatch tests do not fix them. GroupBox, Expander and TabItem retain additional legacy Core routes; native Windows themes, exact selection/formatting order, ContentPresenter inheritance and final Core API sealing remain separate work.
