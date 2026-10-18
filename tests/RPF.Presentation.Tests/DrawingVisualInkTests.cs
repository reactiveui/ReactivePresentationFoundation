// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Exercises retained drawing bounds and shape-aware point hit testing.</summary>
public sealed class DrawingVisualInkTests
{
    /// <summary>The retained text used by current-constructor coverage.</summary>
    private const string RetainedText = "retained";

    /// <summary>The test font size.</summary>
    private const double TextSize = 18;

    /// <summary>The stroke width used by the retained rectangle.</summary>
    private const double StrokeWidth = 4;

    /// <summary>The corner radius used by the rounded rectangle.</summary>
    private const double CornerRadius = 20;

    /// <summary>The valid device-independent display scale.</summary>
    private const double UnitDisplayScale = 1;

    /// <summary>The invalid device-independent display scale.</summary>
    private const double InvalidDisplayScale = 0;

    /// <summary>The number of invalidations caused by changing both clip radii.</summary>
    private const int RadiusMutationInvalidations = 2;

    /// <summary>An invalid negative geometry radius.</summary>
    private const double NegativeRadius = -1;

    /// <summary>The live ellipse horizontal radius.</summary>
    private const double EllipseRadiusX = 20;

    /// <summary>The live ellipse vertical radius.</summary>
    private const double EllipseRadiusY = 10;

    /// <summary>The retained rectangle before stroke inflation.</summary>
    private static readonly Rect StrokedRectangle = new(40, 40, 180, 120);

    /// <summary>The expected bounds after stroke inflation.</summary>
    private static readonly Rect InflatedRectangle = new(38, 38, 184, 124);

    /// <summary>The clip applied to the rounded rectangle.</summary>
    private static readonly Rect RoundedClip = new(10, 10, 80, 80);

    /// <summary>The unclipped rounded rectangle.</summary>
    private static readonly Rect RoundedRectangle = new(10, 10, 100, 80);

    /// <summary>A clipped rounded corner that contains no ink.</summary>
    private static readonly Point RoundedCorner = new(10, 10);

    /// <summary>An interior point inside the clipped rounded rectangle.</summary>
    private static readonly Point RoundedInterior = new(40, 40);

    /// <summary>A point removed by the active drawing clip.</summary>
    private static readonly Point ClippedAway = new(95, 50);

    /// <summary>The initial replacement-test rectangle.</summary>
    private static readonly Rect InitialRectangle = new(10, 20, 30, 40);

    /// <summary>The replacement-test rectangle.</summary>
    private static readonly Rect ReplacementRectangle = new(100, 120, 30, 40);

    /// <summary>A point in the initial rectangle.</summary>
    private static readonly Point InitialPoint = new(20, 30);

    /// <summary>A point in the replacement rectangle.</summary>
    private static readonly Point ReplacementPoint = new(110, 130);

    /// <summary>The drawing rectangle used by the live geometry test.</summary>
    private static readonly Rect GeometryDrawing = new(0, 0, 100, 100);

    /// <summary>The initial live geometry clip.</summary>
    private static readonly Rect InitialGeometryClip = new(10, 10, 20, 20);

    /// <summary>The mutated live geometry clip.</summary>
    private static readonly Rect MutatedGeometryClip = new(50, 50, 20, 20);

    /// <summary>A point retained only by the initial clip.</summary>
    private static readonly Point InitialGeometryPoint = new(15, 15);

    /// <summary>A point retained only by the mutated clip.</summary>
    private static readonly Point MutatedGeometryPoint = new(55, 55);

    /// <summary>A point painted by the square outer corner of the stroked rectangle.</summary>
    private static readonly Point SquareStrokeCorner = new(38.5, 38.5);

    /// <summary>A rounded geometry clip used to distinguish its corners from its bounds.</summary>
    private static readonly Rect RoundedGeometryClip = new(0, 0, 100, 100);

    /// <summary>A point inside the rounded clip bounds but outside its curved corner.</summary>
    private static readonly Point RoundedGeometryCorner = new(0, 0);

    /// <summary>A point retained by the rounded clip.</summary>
    private static readonly Point RoundedGeometryInterior = new(50, 50);

    /// <summary>The initial live ellipse center.</summary>
    private static readonly Point InitialEllipseCenter = new(30, 30);

    /// <summary>The mutated live ellipse center.</summary>
    private static readonly Point MutatedEllipseCenter = new(80, 80);

    /// <summary>The initial stroked ellipse bounds.</summary>
    private static readonly Rect InitialEllipseInk = new(8, 18, 44, 24);

    /// <summary>The mutated stroked ellipse bounds.</summary>
    private static readonly Rect MutatedEllipseInk = new(58, 68, 44, 24);

    /// <summary>The constructor bounds used by the ellipse clone proof.</summary>
    private static readonly Rect EllipseConstructorBounds = new(10, 20, 40, 20);

    /// <summary>The ellipse bounds after moving the constructor-created geometry.</summary>
    private static readonly Rect MovedEllipseConstructorBounds = new(60, 70, 40, 20);

    /// <summary>The default degenerate ellipse bounds.</summary>
    private static readonly Rect DefaultEllipseBounds = new(0, 0, 0, 0);

    /// <summary>The elliptical drawing clip bounds.</summary>
    private static readonly Rect EllipseClipBounds = new(10, 10, 80, 40);

    /// <summary>A corner excluded by the elliptical clip.</summary>
    private static readonly Point EllipseClipCorner = new(10, 10);

    /// <summary>The center retained by the elliptical clip.</summary>
    private static readonly Point EllipseClipCenter = new(50, 30);

    /// <summary>Rectangle ink includes half the stroke width on every edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleContentBoundsIncludeStrokeInflation()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, new(Brushes.Black, StrokeWidth), StrokedRectangle);
        }

        await Assert.That(visual.ContentBounds).IsEqualTo(InflatedRectangle);
        await Assert.That(VisualTreeHelper.GetContentBounds(visual)).IsEqualTo(InflatedRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, SquareStrokeCorner)?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>An empty stroked rectangle publishes no ink and does not fail the drawing transaction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyStrokedRectanglePublishesNoInk()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, new(Brushes.Black, StrokeWidth), Rect.Empty);
        }

        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.HitTest(visual, SquareStrokeCorner)).IsNull();
    }

    /// <summary>Rounded corners and drawing clips participate in point hit testing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingUsesRoundedGeometryAndActiveClip()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(RoundedClip);
            drawing.DrawRoundedRectangle(Brushes.Red, null, RoundedRectangle, CornerRadius, CornerRadius);
            drawing.Pop();
        }

        var corner = VisualTreeHelper.HitTest(visual, RoundedCorner);
        var interior = VisualTreeHelper.HitTest(visual, RoundedInterior);
        var clippedAway = VisualTreeHelper.HitTest(visual, ClippedAway);
        await Assert.That(corner).IsNull();
        await Assert.That(ReferenceEquals(interior?.VisualHit, visual)).IsTrue();
        await Assert.That(clippedAway).IsNull();
        await Assert.That(visual.ContentBounds).IsEqualTo(RoundedClip);
    }

    /// <summary>Replacing and clearing retained content updates bounds and hits without changing visual identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementAndClearRepublishInkMetadata()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Blue, null, InitialRectangle);
        }

        var firstHit = VisualTreeHelper.HitTest(visual, InitialPoint);
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, ReplacementRectangle);
        }

        var retiredHit = VisualTreeHelper.HitTest(visual, InitialPoint);
        var replacementHit = VisualTreeHelper.HitTest(visual, ReplacementPoint);
        visual.RenderOpen().Close();

        await Assert.That(ReferenceEquals(firstHit?.VisualHit, visual)).IsTrue();
        await Assert.That(retiredHit).IsNull();
        await Assert.That(ReferenceEquals(replacementHit?.VisualHit, visual)).IsTrue();
        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.HitTest(visual, ReplacementPoint)).IsNull();
    }

    /// <summary>A mutable rectangle geometry refreshes retained bounds, hits, and visual invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableRectangleGeometryRefreshesRetainedClip()
    {
        var geometry = new RectangleGeometry(InitialGeometryClip);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(geometry);
            drawing.DrawRectangle(Brushes.Red, null, GeometryDrawing);
            drawing.Pop();
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        geometry.Rect = MutatedGeometryClip;

        await Assert.That(invalidations).IsEqualTo(1);
        await Assert.That(visual.ContentBounds).IsEqualTo(MutatedGeometryClip);
        await Assert.That(VisualTreeHelper.HitTest(visual, InitialGeometryPoint)).IsNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, MutatedGeometryPoint)?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Rounded geometry clips constrain hits and refresh when their live radii change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedRectangleGeometryClipConstrainsAndRefreshesHits()
    {
        var geometry = new RectangleGeometry(RoundedGeometryClip, CornerRadius, CornerRadius);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(geometry);
            drawing.DrawRectangle(Brushes.Red, null, RoundedGeometryClip);
            drawing.Pop();
        }

        var roundedCorner = VisualTreeHelper.HitTest(visual, RoundedGeometryCorner);
        var roundedInterior = VisualTreeHelper.HitTest(visual, RoundedGeometryInterior);
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        geometry.RadiusX = 0;
        geometry.RadiusY = 0;
        var squareCorner = VisualTreeHelper.HitTest(visual, RoundedGeometryCorner);

        await Assert.That(roundedCorner).IsNull();
        await Assert.That(roundedInterior?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(invalidations).IsEqualTo(RadiusMutationInvalidations);
        await Assert.That(squareCorner?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Rectangle geometry clones preserve current values and remain independent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleGeometryClonesPreserveIndependentValues()
    {
        var empty = new RectangleGeometry();
        var geometry = new RectangleGeometry(RoundedGeometryClip, CornerRadius, CornerRadius);
        var clone = geometry.Clone();
        var currentClone = geometry.CloneCurrentValue();
        geometry.Rect = MutatedGeometryClip;

        await Assert.That(empty.Bounds.IsEmpty).IsTrue();
        await Assert.That(clone.Rect).IsEqualTo(RoundedGeometryClip);
        await Assert.That(clone.RadiusX).IsEqualTo(CornerRadius);
        await Assert.That(clone.RadiusY).IsEqualTo(CornerRadius);
        await Assert.That(currentClone.Rect).IsEqualTo(RoundedGeometryClip);
        await Assert.That(currentClone.RadiusX).IsEqualTo(CornerRadius);
        await Assert.That(currentClone.RadiusY).IsEqualTo(CornerRadius);
    }

    /// <summary>Rectangle geometry rejects negative and non-finite radii.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleGeometryRejectsInvalidRadii()
    {
        var rejectedNegative = false;
        var rejectedNonFinite = false;
        try
        {
            _ = new RectangleGeometry { RadiusX = NegativeRadius };
        }
        catch (ArgumentException)
        {
            rejectedNegative = true;
        }

        try
        {
            _ = new RectangleGeometry { RadiusY = double.PositiveInfinity };
        }
        catch (ArgumentException)
        {
            rejectedNonFinite = true;
        }

        await Assert.That(rejectedNegative).IsTrue();
        await Assert.That(rejectedNonFinite).IsTrue();
    }

    /// <summary>A retained ellipse keeps live geometry identity and refreshes shape-aware bounds and hits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableEllipseGeometryRefreshesRetainedDrawing()
    {
        var geometry = new EllipseGeometry(InitialEllipseCenter, EllipseRadiusX, EllipseRadiusY);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawGeometry(Brushes.Blue, new(Brushes.Black, StrokeWidth), geometry);
        }

        var initialBounds = visual.ContentBounds;
        var cornerBeforeMutation = VisualTreeHelper.HitTest(visual, new(EllipseConstructorBounds.X, EllipseConstructorBounds.Y));
        var centerBeforeMutation = VisualTreeHelper.HitTest(visual, InitialEllipseCenter);
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        geometry.Center = MutatedEllipseCenter;

        await Assert.That(initialBounds).IsEqualTo(InitialEllipseInk);
        await Assert.That(cornerBeforeMutation).IsNull();
        await Assert.That(centerBeforeMutation?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(invalidations).IsEqualTo(1);
        await Assert.That(visual.ContentBounds).IsEqualTo(MutatedEllipseInk);
        await Assert.That(VisualTreeHelper.HitTest(visual, InitialEllipseCenter)).IsNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, MutatedEllipseCenter)?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Ellipse geometry supports WPF-shaped constructors, independent clones, and freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometrySupportsBoundsCloneAndFreeze()
    {
        var fromBounds = new EllipseGeometry(EllipseConstructorBounds);
        var fromEmptyBounds = new EllipseGeometry(Rect.Empty);
        var clone = fromBounds.Clone();
        var currentClone = fromBounds.CloneCurrentValue();
        clone.Freeze();
        fromBounds.Center = MutatedEllipseCenter;

        await Assert.That(fromBounds.Bounds).IsEqualTo(MovedEllipseConstructorBounds);
        await Assert.That(clone.Bounds).IsEqualTo(EllipseConstructorBounds);
        await Assert.That(currentClone.Bounds).IsEqualTo(EllipseConstructorBounds);
        await Assert.That(clone.IsFrozen).IsTrue();
        await Assert.That(new EllipseGeometry().Bounds).IsEqualTo(DefaultEllipseBounds);
        await Assert.That(fromEmptyBounds.Bounds).IsEqualTo(DefaultEllipseBounds);
    }

    /// <summary>Ellipse geometry rejects negative and non-finite radii.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometryRejectsInvalidRadii()
    {
        var rejectedNegative = false;
        var rejectedNonFinite = false;
        try
        {
            _ = new EllipseGeometry { RadiusX = NegativeRadius };
        }
        catch (ArgumentException)
        {
            rejectedNegative = true;
        }

        try
        {
            _ = new EllipseGeometry { RadiusY = double.PositiveInfinity };
        }
        catch (ArgumentException)
        {
            rejectedNonFinite = true;
        }

        await Assert.That(rejectedNegative).IsTrue();
        await Assert.That(rejectedNonFinite).IsTrue();
    }

    /// <summary>An ellipse geometry clip rejects the corners of its bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EllipseGeometryClipUsesEllipticalShape()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushClip(new EllipseGeometry(EllipseClipBounds));
            drawing.DrawRectangle(Brushes.Red, null, GeometryDrawing);
            drawing.Pop();
        }

        await Assert.That(visual.ContentBounds).IsEqualTo(EllipseClipBounds);
        await Assert.That(VisualTreeHelper.HitTest(visual, EllipseClipCorner)).IsNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, EllipseClipCenter)?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Animated video destinations refresh retained bounds and hits when their clock changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedVideoDestinationRefreshesInkMetadata()
    {
        var player = new MediaPlayer();
        var clock = new ConstantRectAnimation().CreateClock();
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawVideo(player, InitialRectangle, clock);
        }

        var animatedBounds = visual.ContentBounds;
        clock.Controller!.Stop();

        await Assert.That(animatedBounds).IsEqualTo(ReplacementRectangle);
        await Assert.That(visual.ContentBounds).IsEqualTo(InitialRectangle);
        await Assert.That(VisualTreeHelper.HitTest(visual, ReplacementPoint)).IsNull();
        await Assert.That(VisualTreeHelper.HitTest(visual, InitialPoint)?.VisualHit).IsSameReferenceAs(visual);
    }

    /// <summary>Empty drawing descendants retain the canonical empty union.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyDrawingDescendantsReturnEmptyBounds()
    {
        var host = new DrawingVisualHost(new DrawingVisual());
        await Assert.That(VisualTreeHelper.GetDescendantBounds(host).IsEmpty).IsTrue();
    }

    /// <summary>Whitespace-only retained text has neither ink bounds nor a point-hit region.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhitespaceTextPublishesNoInk()
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawText("   ", Brushes.Black, TextSize, new());
        }

        await Assert.That(visual.ContentBounds.IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.HitTest(visual, new())).IsNull();
    }

    /// <summary>The current WPF pixels-per-DIP constructor is available and validates its scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattedTextAcceptsCurrentPixelsPerDipConstructor()
    {
        var text = new FormattedText(
            RetainedText,
            System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new("Segoe UI"),
            TextSize,
            Brushes.Black,
            UnitDisplayScale);
        var rejected = false;
        try
        {
            _ = new FormattedText(
                RetainedText,
                System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new("Segoe UI"),
                TextSize,
                Brushes.Black,
                InvalidDisplayScale);
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }

        await Assert.That(text.Text).IsEqualTo(RetainedText);
        await Assert.That(rejected).IsTrue();
    }

    /// <summary>Returns a constant rectangle through the animation extension point.</summary>
    private sealed class ConstantRectAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(Rect);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) =>
            ReplacementRectangle;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ConstantRectAnimation();
    }

    /// <summary>Hosts one retained child while publishing no own ink.</summary>
    private sealed class DrawingVisualHost : DrawingVisual
    {
        /// <summary>The single child.</summary>
        private readonly DrawingVisual _child;

        /// <summary>Initializes a new instance of the <see cref="DrawingVisualHost"/> class.</summary>
        /// <param name="child">The empty retained child.</param>
        internal DrawingVisualHost(DrawingVisual child)
        {
            _child = child;
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override int VisualChildrenCount => 1;

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => index == 0 ? _child : throw new ArgumentOutOfRangeException(nameof(index));
    }
}
