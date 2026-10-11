// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace RetainedDrawingParitySample;

/// <summary>Owns stable retained visuals and exposes deterministic compatibility observations.</summary>
public sealed class RetainedDrawingSurface : FrameworkElement
{
    /// <summary>The number of stable retained visuals.</summary>
    private const int RetainedVisualCount = 4;

    /// <summary>The shared rectangle stroke width.</summary>
    private const double StrokeWidth = 4;

    /// <summary>The front rectangle corner radius.</summary>
    private const double CornerRadius = 24;

    /// <summary>The rounded retained-label clip radius.</summary>
    private const double LabelClipRadius = 12;

    /// <summary>The label font size.</summary>
    private const double LabelFontSize = 20;

    /// <summary>The scale used by current WPF formatted text.</summary>
    private const double PixelsPerDip = 1;

    /// <summary>The opacity used by the live-paint mutation.</summary>
    private const double MutatedOpacity = 0.72;

    /// <summary>The tolerance used for opacity comparisons.</summary>
    private const double OpacityTolerance = 0.0001;

    /// <summary>The number of radii spanning an ellipse diameter.</summary>
    private const double EllipseDiameterScale = 2;

    /// <summary>The back visual index.</summary>
    private const int BackVisualIndex = 0;

    /// <summary>The front visual index.</summary>
    private const int FrontVisualIndex = 1;

    /// <summary>The label visual index.</summary>
    private const int LabelVisualIndex = 2;

    /// <summary>The geometry visual index.</summary>
    private const int GeometryVisualIndex = 3;

    /// <summary>The horizontal radius of the baseline retained ellipse.</summary>
    private const double BaselineEllipseRadiusX = 70;

    /// <summary>The vertical radius of the baseline retained ellipse.</summary>
    private const double BaselineEllipseRadiusY = 42;

    /// <summary>The horizontal radius after live geometry mutation.</summary>
    private const double MutatedEllipseRadiusX = 82;

    /// <summary>The vertical radius after live geometry mutation.</summary>
    private const double MutatedEllipseRadiusY = 50;

    /// <summary>The intended scene width.</summary>
    private const double SceneWidth = 620;

    /// <summary>The intended scene height.</summary>
    private const double SceneHeight = 360;

    /// <summary>The baseline back shape.</summary>
    private static readonly Rect BackRectangle = new(40, 40, 180, 120);

    /// <summary>The baseline front shape.</summary>
    private static readonly Rect FrontRectangle = new(100, 80, 180, 120);

    /// <summary>The replacement front shape.</summary>
    private static readonly Rect ReplacedFrontRectangle = new(320, 70, 180, 120);

    /// <summary>The baseline back ink bounds.</summary>
    private static readonly Rect ExpectedBackBounds = new(38, 38, 184, 124);

    /// <summary>The baseline front ink bounds.</summary>
    private static readonly Rect ExpectedFrontBounds = new(98, 78, 184, 124);

    /// <summary>The replacement front ink bounds.</summary>
    private static readonly Rect ExpectedReplacedBounds = new(318, 68, 184, 124);

    /// <summary>The formatted-text drawing clip.</summary>
    private static readonly Rect LabelClip = new(40, 238, 330, 44);

    /// <summary>The formatted-text origin.</summary>
    private static readonly Point LabelOrigin = new(46, 246);

    /// <summary>A point inside the label clip bounds but outside its rounded corner.</summary>
    private static readonly Point LabelClipCornerProbe = new(41, 239);

    /// <summary>A point retained by the rounded label clip.</summary>
    private static readonly Point LabelClipInteriorProbe = new(52, 250);

    /// <summary>A point painted by both background and baseline front visuals.</summary>
    private static readonly Point OverlapProbe = new(140, 110);

    /// <summary>A point inside the background and outside the front's rounded corner.</summary>
    private static readonly Point RoundedCornerProbe = new(101, 81);

    /// <summary>The center of the baseline retained ellipse.</summary>
    private static readonly Point BaselineEllipseCenter = new(480, 260);

    /// <summary>The center after live retained geometry mutation.</summary>
    private static readonly Point MutatedEllipseCenter = new(500, 278);

    /// <summary>The expected stroked bounds of the baseline ellipse.</summary>
    private static readonly Rect ExpectedBaselineEllipseBounds = new(408, 216, 144, 88);

    /// <summary>The expected stroked bounds after live ellipse mutation.</summary>
    private static readonly Rect ExpectedMutatedEllipseBounds = new(416, 226, 168, 104);

    /// <summary>A baseline bounds corner excluded by the ellipse.</summary>
    private static readonly Point BaselineEllipseCornerProbe = new(410, 218);

    /// <summary>A mutated bounds corner excluded by the ellipse.</summary>
    private static readonly Point MutatedEllipseCornerProbe = new(418, 228);

    /// <summary>The initial front fill.</summary>
    private static readonly Color InitialFrontColor = Color.FromRgb(0xE5, 0x8B, 0x2B);

    /// <summary>The live-mutated front fill.</summary>
    private static readonly Color MutatedFrontColor = Color.FromRgb(0x8E, 0x4E, 0xC6);

    /// <summary>The back fill.</summary>
    private static readonly Color BackColor = Color.FromRgb(0x2B, 0x7C, 0xD3);

    /// <summary>The common stroke.</summary>
    private static readonly Color StrokeColor = Color.FromRgb(0x16, 0x25, 0x36);

    /// <summary>The clipped label fill.</summary>
    private static readonly Color LabelColor = Color.FromRgb(0x12, 0x42, 0x66);

    /// <summary>The rounded label background.</summary>
    private static readonly Color LabelBackgroundColor = Color.FromRgb(0xE2, 0xF4, 0xF7);

    /// <summary>The retained ellipse fill.</summary>
    private static readonly Color EllipseColor = Color.FromRgb(0x14, 0xB8, 0xA6);

    /// <summary>The stable visuals in painter order.</summary>
    private readonly List<DrawingVisual> _visuals = [];

    /// <summary>The back retained visual.</summary>
    private readonly DrawingVisual _back = new();

    /// <summary>The front retained visual.</summary>
    private readonly DrawingVisual _front = new();

    /// <summary>The clipped formatted-text retained visual.</summary>
    private readonly DrawingVisual _label = new();

    /// <summary>The retained primitive geometry visual.</summary>
    private readonly DrawingVisual _geometryDrawing = new();

    /// <summary>The mutable paint retained by the front command list.</summary>
    private SolidColorBrush _frontBrush = null!;

    /// <summary>The live ellipse retained by both drawing and hit-test metadata.</summary>
    private EllipseGeometry _ellipse = null!;

    /// <summary>Initializes a new instance of the <see cref="RetainedDrawingSurface"/> class.</summary>
    public RetainedDrawingSurface()
    {
        ClipToBounds = true;
        Append(_back);
        Append(_front);
        Append(_label);
        Append(_geometryDrawing);
        ResetScene();
    }

    /// <summary>Gets the current front brush color.</summary>
    public Color FrontColor => _frontBrush.Color;

    /// <summary>Gets the current front brush opacity.</summary>
    public double FrontOpacity => _frontBrush.Opacity;

    /// <summary>Gets the number of custom visual children.</summary>
    protected override int VisualChildrenCount => _visuals.Count;

    /// <summary>Restores the initial retained scene.</summary>
    public void ResetScene()
    {
        DrawBack();
        _frontBrush = new(InitialFrontColor);
        DrawFront(FrontRectangle);
        DrawLabel();
        DrawGeometry();
    }

    /// <summary>Changes the retained brush without reopening the front drawing.</summary>
    public void MutateLivePaint()
    {
        _frontBrush.Color = MutatedFrontColor;
        _frontBrush.Opacity = MutatedOpacity;
    }

    /// <summary>Moves and resizes the retained ellipse without reopening its drawing.</summary>
    public void MutateLiveGeometry()
    {
        _ellipse.Center = MutatedEllipseCenter;
        _ellipse.RadiusX = MutatedEllipseRadiusX;
        _ellipse.RadiusY = MutatedEllipseRadiusY;
    }

    /// <summary>Replaces the front visual's command list while retaining its visual identity.</summary>
    public void ReplaceFrontDrawing() => DrawFront(ReplacedFrontRectangle);

    /// <summary>Publishes an empty command list for the front visual.</summary>
    public void ClearFrontDrawing() => _front.RenderOpen().Close();

    /// <summary>Verifies exact baseline ancestry, bounds, and painter-order hit winners.</summary>
    /// <returns>Whether all baseline contracts hold.</returns>
    public bool VerifyBaseline() => VerifyTree() &&
        _back.ContentBounds == ExpectedBackBounds &&
        _front.ContentBounds == ExpectedFrontBounds &&
        VerifyLabel() &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, OverlapProbe)?.VisualHit, _front) &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, RoundedCornerProbe)?.VisualHit, _back) &&
        VerifyGeometryBaseline();

    /// <summary>Verifies live paint mutation without command-list replacement.</summary>
    /// <returns>Whether retained geometry and brush state remain correct.</returns>
    public bool VerifyLivePaint() => VerifyTree() &&
        FrontColor == MutatedFrontColor &&
        Math.Abs(FrontOpacity - MutatedOpacity) < OpacityTolerance &&
        _front.ContentBounds == ExpectedFrontBounds &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, OverlapProbe)?.VisualHit, _front);

    /// <summary>Verifies drawing replacement with stable visual identity.</summary>
    /// <returns>Whether replacement bounds and hit order are correct.</returns>
    public bool VerifyReplacement() => VerifyTree() &&
        _front.ContentBounds == ExpectedReplacedBounds &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, OverlapProbe)?.VisualHit, _back);

    /// <summary>Verifies empty retained publication without removing the visual.</summary>
    /// <returns>Whether the cleared visual remains attached but no longer hits.</returns>
    public bool VerifyClear() => VerifyTree() &&
        _front.ContentBounds.IsEmpty &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, OverlapProbe)?.VisualHit, _back);

    /// <summary>Verifies live ellipse mutation, curved hits, and stroke-aware bounds.</summary>
    /// <returns>Whether the retained geometry updated without command-list replacement.</returns>
    public bool VerifyGeometryMutation() => VerifyTree() &&
        _ellipse.Center == MutatedEllipseCenter &&
        Math.Abs(_ellipse.RadiusX - MutatedEllipseRadiusX) < OpacityTolerance &&
        Math.Abs(_ellipse.RadiusY - MutatedEllipseRadiusY) < OpacityTolerance &&
        _geometryDrawing.ContentBounds == ExpectedMutatedEllipseBounds &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, MutatedEllipseCenter)?.VisualHit, _geometryDrawing) &&
        VisualTreeHelper.HitTest(_geometryDrawing, MutatedEllipseCornerProbe) is null;

    /// <summary>Verifies ellipse clone independence and Freezable freezing.</summary>
    /// <returns>Whether a cloned geometry is independent and deeply frozen.</returns>
    public bool VerifyGeometryCloneAndFreeze()
    {
        var clone = _ellipse.Clone();
        clone.Center = BaselineEllipseCenter;
        var independent = _ellipse.Center != clone.Center;
        clone.Freeze();
        return independent && clone.IsFrozen && clone.Bounds == new Rect(
            BaselineEllipseCenter.X - clone.RadiusX,
            BaselineEllipseCenter.Y - clone.RadiusY,
            clone.RadiusX * EllipseDiameterScale,
            clone.RadiusY * EllipseDiameterScale);
    }

    /// <summary>Returns the custom retained visual at an index.</summary>
    /// <param name="index">The painter-order index.</param>
    /// <returns>The retained visual.</returns>
    protected override Visual GetVisualChild(int index) => _visuals[index];

    /// <summary>Returns the deterministic sample size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size availableSize) => new(SceneWidth, SceneHeight);

    /// <summary>Accepts the layout slot without changing retained drawing coordinates.</summary>
    /// <param name="finalSize">The arranged size.</param>
    /// <returns>The accepted layout extent.</returns>
    protected override Size ArrangeOverride(Size finalSize) => finalSize;

    /// <summary>Adds one stable custom visual.</summary>
    /// <param name="visual">The unparented visual.</param>
    private void Append(DrawingVisual visual)
    {
        _visuals.Add(visual);
        AddVisualChild(visual);
    }

    /// <summary>Draws the back retained rectangle.</summary>
    private void DrawBack()
    {
        using var drawing = _back.RenderOpen();
        drawing.DrawRectangle(
            new SolidColorBrush(BackColor),
            new(new SolidColorBrush(StrokeColor), StrokeWidth),
            BackRectangle);
    }

    /// <summary>Draws the rounded front rectangle at the supplied location.</summary>
    /// <param name="rectangle">The retained shape rectangle.</param>
    private void DrawFront(Rect rectangle)
    {
        using var drawing = _front.RenderOpen();
        drawing.DrawRoundedRectangle(
            _frontBrush,
            new(new SolidColorBrush(StrokeColor), StrokeWidth),
            rectangle,
            CornerRadius,
            CornerRadius);
    }

    /// <summary>Draws clipped current-overload formatted text.</summary>
    private void DrawLabel()
    {
        var text = new FormattedText(
            "Retained text remains clipped and measurable",
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new("Segoe UI"),
            LabelFontSize,
            new SolidColorBrush(LabelColor),
            PixelsPerDip);
        using var drawing = _label.RenderOpen();
        drawing.PushClip(new RectangleGeometry(LabelClip, LabelClipRadius, LabelClipRadius));
        drawing.DrawRectangle(new SolidColorBrush(LabelBackgroundColor), null, LabelClip);
        drawing.DrawText(text, LabelOrigin);
        drawing.Pop();
    }

    /// <summary>Retains one live ellipse geometry with fill and stroke.</summary>
    private void DrawGeometry()
    {
        _ellipse = new(BaselineEllipseCenter, BaselineEllipseRadiusX, BaselineEllipseRadiusY);
        using var drawing = _geometryDrawing.RenderOpen();
        drawing.DrawGeometry(
            new SolidColorBrush(EllipseColor),
            new(new SolidColorBrush(StrokeColor), StrokeWidth),
            _ellipse);
    }

    /// <summary>Verifies rounded clip bounds and shape-aware label hits.</summary>
    /// <returns>Whether the retained label contract is intact.</returns>
    private bool VerifyLabel() =>
        !_label.ContentBounds.IsEmpty &&
        LabelClip.Contains(_label.ContentBounds) &&
        VisualTreeHelper.HitTest(_label, LabelClipCornerProbe) is null &&
        ReferenceEquals(VisualTreeHelper.HitTest(_label, LabelClipInteriorProbe)?.VisualHit, _label);

    /// <summary>Verifies the baseline ellipse bounds and curved hit shape.</summary>
    /// <returns>Whether retained primitive geometry matches WPF semantics.</returns>
    private bool VerifyGeometryBaseline() =>
        _ellipse.Center == BaselineEllipseCenter &&
        Math.Abs(_ellipse.RadiusX - BaselineEllipseRadiusX) < OpacityTolerance &&
        Math.Abs(_ellipse.RadiusY - BaselineEllipseRadiusY) < OpacityTolerance &&
        _geometryDrawing.ContentBounds == ExpectedBaselineEllipseBounds &&
        ReferenceEquals(VisualTreeHelper.HitTest(this, BaselineEllipseCenter)?.VisualHit, _geometryDrawing) &&
        VisualTreeHelper.HitTest(_geometryDrawing, BaselineEllipseCornerProbe) is null;

    /// <summary>Verifies child order, identity, and physical ownership.</summary>
    /// <returns>Whether the stable tree is intact.</returns>
    private bool VerifyTree() => VisualTreeHelper.GetChildrenCount(this) == RetainedVisualCount &&
        ReferenceEquals(VisualTreeHelper.GetChild(this, BackVisualIndex), _back) &&
        ReferenceEquals(VisualTreeHelper.GetChild(this, FrontVisualIndex), _front) &&
        ReferenceEquals(VisualTreeHelper.GetChild(this, LabelVisualIndex), _label) &&
        ReferenceEquals(VisualTreeHelper.GetChild(this, GeometryVisualIndex), _geometryDrawing) &&
        ReferenceEquals(VisualTreeHelper.GetParent(_back), this) &&
        ReferenceEquals(VisualTreeHelper.GetParent(_front), this) &&
        ReferenceEquals(VisualTreeHelper.GetParent(_label), this) &&
        ReferenceEquals(VisualTreeHelper.GetParent(_geometryDrawing), this);
}
