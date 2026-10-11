// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the visual tree's query for a visual's retained placement.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperOffsetTests
{
    /// <summary>A nonzero parent-relative translation.</summary>
    private static readonly Vector Translation = new(10, 20);

    /// <summary>The size used for direct measure and arrange calls.</summary>
    private static readonly Size LayoutSize = new(100, 80);

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(VisualTreeHelper).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Checks the null reference contract and an unpositioned visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullReferenceAndUnpositionedVisual()
    {
        var initial = VisualTreeHelper.GetOffset(new DrawingVisual());
        var error = await Assert.That(static () => VisualTreeHelper.GetOffset(reference: null!))
            .Throws<ArgumentNullException>();

        await Assert.That(error?.ParamName).IsEqualTo("reference");
        await Assert.That(initial).IsEqualTo(default(Vector));
    }

    /// <summary>Checks that a custom visual can supply and update its own offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedVisualProvidesItsProtectedOffset()
    {
        var visual = new PositionedVisual();
        visual.Move(Translation);
        var first = VisualTreeHelper.GetOffset(visual);
        visual.Move(default);
        var second = VisualTreeHelper.GetOffset(visual);

        await Assert.That(first).IsEqualTo(Translation);
        await Assert.That(second).IsEqualTo(default(Vector));
    }

    /// <summary>Checks that the query reads each visual's own offset without composing local or ancestor transforms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainerAndViewportOffsetsStayRelativeToTheirOwnParents()
    {
        const double ScaleX = 2;
        const double ScaleY = 3;
        var parentOffset = -Translation;
        var parent = new ContainerVisual { Offset = parentOffset, Transform = new ScaleTransform(ScaleX, ScaleY) };
        var viewport = new Viewport3DVisual { Offset = Translation, Transform = new TranslateTransform(Translation.Y, Translation.X) };
        _ = parent.Children.Add(viewport);
        var assignedParentOffset = parent.Offset;
        var parentResult = VisualTreeHelper.GetOffset(parent);
        var viewportResult = VisualTreeHelper.GetOffset(viewport);

        await Assert.That(assignedParentOffset).IsEqualTo(parentOffset);
        await Assert.That(parentResult).IsEqualTo(parentOffset);
        await Assert.That(viewportResult).IsEqualTo(Translation);
    }

    /// <summary>Checks that margin and alignment affect the arranged position.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ElementOffsetUsesItsArrangedPosition()
    {
        const double Width = 20;
        const double Height = 30;
        const double LeftMargin = 4;
        const double TopMargin = 6;
        const double RightMargin = 8;
        const double BottomMargin = 10;
        const double ExpectedX = 48;
        const double ExpectedY = 60;
        Vector expected = new(ExpectedX, ExpectedY);
        var element = new Border
        {
            Width = Width,
            Height = Height,
            Margin = new(LeftMargin, TopMargin, RightMargin, BottomMargin),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
        };

        ArrangeAt(element, Translation);

        await Assert.That(VisualTreeHelper.GetOffset(element)).IsEqualTo(expected);
    }

    /// <summary>Checks that the actual width notification sees the newly arranged visual position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualWidthNotificationSeesTheNewOffset()
    {
        var element = new WidthNotificationProbe();
        ArrangeAt(element, Translation);
        element.UpdateLayout();
        element.WidthNotificationOffsets.Clear();

        var later = Translation + Translation;
        element.Arrange(new(later.X, later.Y, LayoutSize.Width + LayoutSize.Width, LayoutSize.Height));
        element.UpdateLayout();

        await Assert.That(element.WidthNotificationOffsets.Count).IsEqualTo(1);
        await Assert.That(element.WidthNotificationOffsets[0]).IsEqualTo(later);
    }

    /// <summary>Checks that an otherwise necessary arrangement retains an offset within the layout tolerance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangeRetainsANearlyEqualOffset()
    {
        var element = new Border();
        ArrangeAt(element, Translation);
        var nearX = Math.BitIncrement(Translation.X);
        var wider = LayoutSize.Width + LayoutSize.Width;

        element.Arrange(new(nearX, Translation.Y, wider, LayoutSize.Height));
        var retained = VisualTreeHelper.GetOffset(element);

        await Assert.That(element.ActualWidth).IsEqualTo(wider);
        await Assert.That(BitConverter.DoubleToInt64Bits(retained.X))
            .IsEqualTo(BitConverter.DoubleToInt64Bits(Translation.X));
        await Assert.That(retained.Y).IsEqualTo(Translation.Y);
    }

    /// <summary>Checks that a NaN arrange origin is retained and a later finite arrangement replaces it.</summary>
    /// <param name="x">The horizontal origin of the nonfinite arrangement.</param>
    /// <param name="y">The vertical origin of the nonfinite arrangement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, 20D)]
    [Arguments(10D, double.NaN)]
    public async Task ArrangePublishesNaNOriginsAndRecovers(double x, double y)
    {
        var element = new Border();
        ArrangeAt(element, Translation);
        var wider = LayoutSize.Width + LayoutSize.Width;
        element.Arrange(new(x, y, wider, LayoutSize.Height));
        var nonfinite = VisualTreeHelper.GetOffset(element);
        ArrangeAt(element, Translation);
        var recovered = VisualTreeHelper.GetOffset(element);

        await Assert.That(nonfinite.X).IsEqualTo(x);
        await Assert.That(nonfinite.Y).IsEqualTo(y);
        await Assert.That(recovered).IsEqualTo(Translation);
    }

    /// <summary>Checks that the final arranged position replaces a visual offset written during framework arrangement.</summary>
    /// <param name="x">The horizontal component written during arrangement.</param>
    /// <param name="y">The vertical component written during arrangement.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(-10D, -20D)]
    [Arguments(double.NaN, 20D)]
    [Arguments(10D, double.NaN)]
    public async Task FrameworkArrangeReplacesAnOffsetWrittenByArrangeOverride(double x, double y)
    {
        var element = new OffsetWritingElement(new(x, y));
        ArrangeAt(element, Translation);

        await Assert.That(VisualTreeHelper.GetOffset(element)).IsEqualTo(Translation);
    }

    /// <summary>Checks that collapsed arrangement retains the previous offset until visible layout runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollapsedArrangementRetainsTheLastVisualOffset()
    {
        const double LaterX = 40;
        const double LaterY = 50;
        var element = new Border();
        Vector later = new(LaterX, LaterY);
        ArrangeAt(element, Translation);
        var visible = VisualTreeHelper.GetOffset(element);

        element.Visibility = Visibility.Collapsed;
        ArrangeAt(element, later);
        var collapsed = VisualTreeHelper.GetOffset(element);

        element.Visibility = Visibility.Visible;
        ArrangeAt(element, later);
        var restored = VisualTreeHelper.GetOffset(element);

        await Assert.That(visible).IsEqualTo(Translation);
        await Assert.That(collapsed).IsEqualTo(Translation);
        await Assert.That(restored).IsEqualTo(later);
    }

    /// <summary>Checks the offset of an element collapsed before its first arrange pass.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task InitiallyCollapsedArrangementKeepsTheDefaultOffset()
    {
        var element = new Border { Visibility = Visibility.Collapsed };
        ArrangeAt(element, Translation);

        await Assert.That(VisualTreeHelper.GetOffset(element)).IsEqualTo(default(Vector));
    }

    /// <summary>Checks that a foreign thread can read the retained offset.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task QueryAllowsReadsFromAnotherThread()
    {
        var visual = new ContainerVisual { Offset = Translation };
        var result = await Task.Run(() => VisualTreeHelper.GetOffset(visual));

        await Assert.That(result).IsEqualTo(Translation);
    }

    /// <summary>Measures and arranges an element at a specific parent-relative location.</summary>
    /// <param name="element">The element to arrange.</param>
    /// <param name="offset">The location of its layout slot.</param>
    private static void ArrangeAt(UIElement element, Vector offset)
    {
        element.Measure(LayoutSize);
        element.Arrange(new(new Point(offset.X, offset.Y), LayoutSize));
    }

    /// <summary>Exposes the visual's protected offset setter for the test.</summary>
    private sealed class PositionedVisual : Visual
    {
        /// <summary>Moves this visual relative to its parent.</summary>
        /// <param name="offset">The new translation.</param>
        public void Move(Vector offset) => VisualOffset = offset;
    }

    /// <summary>Records the visual offset at each actual width notification.</summary>
    private sealed class WidthNotificationProbe : FrameworkElement
    {
        /// <summary>Gets the recorded offsets.</summary>
        public List<Vector> WidthNotificationOffsets { get; } = [];

        /// <summary>Captures the current visual placement when the actual width changes.</summary>
        /// <param name="e">The dependency property change.</param>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (!ReferenceEquals(e.Property, ActualWidthProperty))
            {
                return;
            }

            WidthNotificationOffsets.Add(VisualTreeHelper.GetOffset(this));
        }
    }

    /// <summary>Writes a visual offset while its framework arrangement is in progress.</summary>
    /// <param name="offset">The position to write during arrangement.</param>
    private sealed class OffsetWritingElement(Vector offset) : FrameworkElement
    {
        /// <summary>Writes a position and accepts the offered size.</summary>
        /// <param name="finalSize">The offered size.</param>
        /// <returns>The accepted size.</returns>
        protected override Size ArrangeOverride(Size finalSize)
        {
            VisualOffset = offset;
            return finalSize;
        }
    }
}
