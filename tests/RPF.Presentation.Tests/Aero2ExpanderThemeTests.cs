// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme style of <see cref="Expander"/> from the Aero2 theme dictionary: the template tree, the four header styles, the
/// triggers and the behavior of the toggle button of the header.
/// </summary>
[NotInParallel]
public sealed class Aero2ExpanderThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The side of the circle of the header button.</summary>
    private const double CircleSize = 19;

    /// <summary>The name of the header button.</summary>
    private const string HeaderSiteName = "HeaderSite";

    /// <summary>The name of the presenter of the content.</summary>
    private const string ExpandSiteName = "ExpandSite";

    /// <summary>The name of the circle.</summary>
    private const string CircleName = "circle";

    /// <summary>The name of the arrow.</summary>
    private const string ArrowName = "arrow";

    /// <summary>The stroke of the circle.</summary>
    private const string CircleStroke = "#FF333333";

    /// <summary>The fill of the circle.</summary>
    private const string CircleFill = "#FFFFFFFF";

    /// <summary>The padding the probe expander has.</summary>
    private const double ProbePadding = 2;

    /// <summary>The font size the probe expander has.</summary>
    private const double ProbeFontSize = 20;

    /// <summary>The corner radius of the border of the template.</summary>
    private const double CornerRadiusValue = 3;

    /// <summary>The number of children of the dock panel and of definitions of the grid of the header button.</summary>
    private const int PairCount = 2;

    /// <summary>The thickness of the arrow.</summary>
    private const double ArrowThickness = 2;

    /// <summary>The width of the arrow geometry.</summary>
    private const double ArrowWidth = 7;

    /// <summary>The tolerance of the comparison of the geometry.</summary>
    private const double GeometryTolerance = 0.01;

    /// <summary>The width of the left margin of the content of a header button.</summary>
    private const double ContentGap = 4;

    /// <summary>The thickness of the circle of a pressed header button.</summary>
    private const double PressedThickness = 1.5;

    /// <summary>The point of the header button, over its circle.</summary>
    private static readonly Point OverHeader = new(10, 10);

    /// <summary>The margin of the content of a header button of an expander that opens down or up.</summary>
    private static readonly Thickness HorizontalGap = new(ContentGap, 0, 0, 0);

    /// <summary>The margin of the content of a header button of an expander that opens to the left or right.</summary>
    private static readonly Thickness VerticalGap = new(0, ContentGap, 0, 0);

    /// <summary>The thickness one.</summary>
    private static readonly Thickness One = new(1);

    /// <summary>An expander has a border holding a dock panel with the header button and the presenter of the content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheBorderTheHeaderButtonAndTheContent()
    {
        var content = CreateContent();
        var headerContent = CreateContent();
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = headerContent, Content = content });
        await Assert.That(DependencyPropertyHelper.GetValueSource(expander, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(expander, 0);
        await Assert.That(border.CornerRadius).IsEqualTo(new(CornerRadiusValue));
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        var panel = (DockPanel)border.Child;
        await Assert.That(panel.Children.Count).IsEqualTo(PairCount);
        var header = (ToggleButton)panel.Children[0];
        var expandSite = (ContentPresenter)panel.Children[1];
        await Assert.That((header.Name, expandSite.Name)).IsEqualTo((HeaderSiteName, ExpandSiteName));
        await Assert.That(DockPanel.GetDock(header)).IsEqualTo(Dock.Top);
        await Assert.That(DockPanel.GetDock(expandSite)).IsEqualTo(Dock.Bottom);
        await Assert.That(header.Margin).IsEqualTo(One);
        await Assert.That((header.MinWidth, header.MinHeight)).IsEqualTo((0.0, 0.0));
        await Assert.That(header.Content).IsSameReferenceAs(headerContent);
        await Assert.That(expandSite.Content).IsSameReferenceAs(content);
        await Assert.That(expandSite.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(expandSite.Focusable).IsFalse();
        await Assert.That(expander.Template!.FindName(HeaderSiteName, expander)).IsSameReferenceAs(header);
        await Assert.That(expander.IsTabStop).IsFalse();
    }

    /// <summary>The style gives the expander its colors, alignments and border, and the header button takes the text properties of the expander.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent(), Padding = new(ProbePadding), FontSize = ProbeFontSize });
        var header = Header(expander);
        var border = (Border)VisualTreeHelper.GetChild(expander, 0);
        await Assert.That(expander.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(expander.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(expander.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(expander.BorderThickness).IsEqualTo(One);
        await Assert.That(expander.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(expander.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Stretch);
        await Assert.That(border.BorderThickness).IsEqualTo(One);
        await Assert.That(header.Foreground).IsSameReferenceAs(expander.Foreground);
        await Assert.That(header.Padding).IsEqualTo(new(ProbePadding));
        await Assert.That(header.FontSize).IsEqualTo(ProbeFontSize);
        await Assert.That(header.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(header.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Stretch);
        await Assert.That(header.FocusVisualStyle).IsNotNull();
    }

    /// <summary>The header button of an expander that opens down has the circle and the arrow in the first column and the header after them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DownHeaderButtonHasTheCircleTheArrowAndTheHeader()
    {
        var header = Header(Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() }));
        var border = (Border)VisualTreeHelper.GetChild(header, 0);
        var grid = (Grid)border.Child;
        await Assert.That(grid.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(grid.SnapsToDevicePixels).IsFalse();
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(PairCount);
        await Assert.That((grid.ColumnDefinitions[0].Width, grid.ColumnDefinitions[1].Width)).IsEqualTo((new GridLength(CircleSize), new GridLength(1, GridUnitType.Star)));
        var circle = (Ellipse)grid.Children[0];
        var arrow = (ShapePath)grid.Children[1];
        var presenter = (ContentPresenter)grid.Children[2];
        await Assert.That((circle.Name, arrow.Name)).IsEqualTo((CircleName, ArrowName));
        await Assert.That((circle.Width, circle.Height)).IsEqualTo((CircleSize, CircleSize));
        await Assert.That((Aero2ButtonThemeTests.ColorOf(circle.Stroke), Aero2ButtonThemeTests.ColorOf(circle.Fill))).IsEqualTo((CircleStroke, CircleFill));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(arrow.Stroke)).IsEqualTo(CircleStroke);
        await Assert.That(arrow.StrokeThickness).IsEqualTo(ArrowThickness);
        await Assert.That(arrow.SnapsToDevicePixels).IsFalse();
        await Assert.That(arrow.Data!.Bounds.Width).IsEqualTo(ArrowWidth).Within(GeometryTolerance);
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(1);
        await Assert.That(presenter.Margin).IsEqualTo(HorizontalGap);
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((HorizontalAlignment.Left, VerticalAlignment.Center));
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
    }

    /// <summary>The header button of an expander that opens up, left or right turns the circle and the arrow, and the last two have rows instead of columns.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="angle">The angle the circle is turned by.</param>
    /// <param name="vertical">Whether the grid has rows.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(ExpandDirection.Up, 180.0, false)]
    [Arguments(ExpandDirection.Left, 90.0, true)]
    [Arguments(ExpandDirection.Right, -90.0, true)]
    public async Task TurnedHeaderButtonsRotateTheCircle(ExpandDirection direction, double angle, bool vertical)
    {
        var header = Header(Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent(), ExpandDirection = direction }));
        var grid = (Grid)((Border)VisualTreeHelper.GetChild(header, 0)).Child;
        var turned = (Grid)grid.Children[0];
        var transform = (TransformGroup)turned.LayoutTransform;
        await Assert.That(((RotateTransform)transform.Children[0]).Angle).IsEqualTo(angle);
        await Assert.That(turned.Children[0]).IsTypeOf<Ellipse>();
        await Assert.That(turned.Children[1]).IsTypeOf<ShapePath>();
        var presenter = (ContentPresenter)grid.Children[1];
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(vertical ? PairCount : 0);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(vertical ? 0 : PairCount);
        await Assert.That(vertical ? Grid.GetRow(presenter) : Grid.GetColumn(presenter)).IsEqualTo(1);
        await Assert.That(presenter.Margin).IsEqualTo(vertical ? VerticalGap : HorizontalGap);
        await Assert.That(presenter.HorizontalAlignment).IsEqualTo(vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        await Assert.That(presenter.VerticalAlignment).IsEqualTo(vertical ? VerticalAlignment.Top : VerticalAlignment.Center);
    }

    /// <summary>Expanding shows the content; the expand direction docks the header and the content to opposite sides and gives the header button its style.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="header">The dock of the header button.</param>
    /// <param name="content">The dock of the content.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(ExpandDirection.Down, Dock.Top, Dock.Bottom)]
    [Arguments(ExpandDirection.Up, Dock.Bottom, Dock.Top)]
    [Arguments(ExpandDirection.Left, Dock.Right, Dock.Left)]
    [Arguments(ExpandDirection.Right, Dock.Left, Dock.Right)]
    public async Task ExpansionAndDirectionPlaceTheParts(ExpandDirection direction, Dock header, Dock content)
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent(), ExpandDirection = direction });
        var headerSite = Header(expander);
        var expandSite = Aero2ButtonThemeTests.Part<ContentPresenter>(expander, ExpandSiteName);
        var collapsed = expandSite.Visibility;
        expander.IsExpanded = true;
        var expanded = expandSite.Visibility;
        await Assert.That((collapsed, expanded)).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That((DockPanel.GetDock(headerSite), DockPanel.GetDock(expandSite))).IsEqualTo((header, content));
        await Assert.That(headerSite.IsChecked).IsTrue();
        expander.ExpandDirection = ExpandDirection.Down;
        await Assert.That((DockPanel.GetDock(headerSite), DockPanel.GetDock(expandSite))).IsEqualTo((Dock.Top, Dock.Bottom));
    }

    /// <summary>An expander that starts expanded hides its content again when it collapses, and the layout follows both changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CollapsingAnExpandedExpanderHidesAndRemeasuresTheContent()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent(), IsExpanded = true });
        var expandSite = Aero2ButtonThemeTests.Part<ContentPresenter>(expander, ExpandSiteName);
        var expandedVisibility = expandSite.Visibility;
        var expandedHeight = expander.DesiredSize.Height;
        expander.IsExpanded = false;
        expander.UpdateLayout();
        var collapsedHeight = expander.DesiredSize.Height;
        expander.IsExpanded = true;
        expander.UpdateLayout();
        await Assert.That(expandedVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(expandSite.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(collapsedHeight).IsLessThan(expandedHeight);
        await Assert.That(expander.DesiredSize.Height).IsGreaterThan(collapsedHeight);
    }

    /// <summary>Clicking the header button toggles the expanded state, raises the events and changes the arrow; the expander follows its own changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderButtonTogglesTheExpandedState()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() });
        var header = Header(expander);
        var expandedCount = 0;
        var collapsedCount = 0;
        expander.Expanded += (_, _) => expandedCount++;
        expander.Collapsed += (_, _) => collapsedCount++;
        header.DispatchPointerPressed(OverHeader);
        header.DispatchPointerReleased(OverHeader);
        var expanded = (expander.IsExpanded, Aero2ButtonThemeTests.Part<ContentPresenter>(expander, ExpandSiteName).Visibility, expandedCount);
        header.DispatchPointerPressed(OverHeader);
        header.DispatchPointerReleased(OverHeader);
        await Assert.That(expanded).IsEqualTo((true, Visibility.Visible, 1));
        await Assert.That((expander.IsExpanded, header.IsChecked, collapsedCount)).IsEqualTo((false, false, 1));
        await Assert.That(expander.Template!.FindName(HeaderSiteName, expander)).IsSameReferenceAs(header);
    }

    /// <summary>The arrow points up while the header button is checked and down otherwise.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CheckedStateTurnsTheArrow()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() });
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(Header(expander), ArrowName);
        var down = arrow.Data!.ToString(System.Globalization.CultureInfo.InvariantCulture);
        expander.IsExpanded = true;
        var up = arrow.Data!.ToString(System.Globalization.CultureInfo.InvariantCulture);
        expander.IsExpanded = false;
        await Assert.That(up).IsNotEqualTo(down);
        await Assert.That(arrow.Data!.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(down);
    }

    /// <summary>Hovering, pressing and disabling give the circle and the arrow the brushes of the state; leaving restores them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StateTriggersSetTheCircleAndArrowBrushes()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() });
        var header = Header(expander);
        var circle = Aero2ButtonThemeTests.Part<Ellipse>(header, CircleName);
        var arrow = Aero2ButtonThemeTests.Part<ShapePath>(header, ArrowName);
        header.DispatchPointerMoved(OverHeader);
        var hover = Snapshot(circle, arrow);
        header.DispatchPointerPressed(OverHeader);
        var pressed = Snapshot(circle, arrow);
        var pressedThickness = circle.StrokeThickness;
        header.DispatchPointerExited(new(-1, -1));
        header.DispatchPointerReleased(new(-1, -1));
        new StackPanel().DispatchPointerMoved(OverHeader);
        var normal = Snapshot(circle, arrow);
        expander.IsEnabled = false;
        var disabled = Snapshot(circle, arrow);
        await Assert.That(hover).IsEqualTo(("#FF5593FF", "#FFF3F9FF", "#FF000000"));
        await Assert.That(pressed).IsEqualTo(("#FF3C77DD", "#FFD9ECFF", "#FF000000"));
        await Assert.That(pressedThickness).IsEqualTo(PressedThickness);
        await Assert.That(normal).IsEqualTo((CircleStroke, CircleFill, CircleStroke));
        await Assert.That(disabled).IsEqualTo(("#FFBCBCBC", "#FFE6E6E6", "#FF707070"));
        await Assert.That(expander.Foreground).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>An expander draws only what its template draws: the circle in the normal state and under the mouse.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpanderRendersTheCircleOfItsTemplate()
    {
        var expander = Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() });
        var header = Header(expander);
        var circle = Aero2ButtonThemeTests.Part<Ellipse>(header, CircleName);
        using var own = new DrawingRecorder();
        expander.RenderDrawing(own);
        var normal = RecordCircle(circle);
        header.DispatchPointerMoved(OverHeader);
        var hover = RecordCircle(circle);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal).IsEqualTo((CircleFill, CircleStroke));
        await Assert.That(hover).IsEqualTo(("#FFF3F9FF", "#FF5593FF"));
    }

    /// <summary>The focus visual of the header button is a dotted black rectangle in a border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderFocusVisualIsADottedRectangle()
    {
        var header = Header(Aero2ButtonThemeTests.Host(new Expander { Header = CreateContent(), Content = CreateContent() }));
        var host = new Control { Style = header.FocusVisualStyle };
        _ = host.ApplyTemplate();
        var border = (Border)VisualTreeHelper.GetChild(host, 0);
        var rectangle = (Rectangle)border.Child;
        await Assert.That(rectangle.Stroke).IsSameReferenceAs(Brushes.Black);
        await Assert.That(rectangle.StrokeThickness).IsEqualTo(1.0);
        await Assert.That(rectangle.StrokeDashArray!.Count).IsEqualTo(PairCount);
        await Assert.That(rectangle.SnapsToDevicePixels).IsTrue();
    }

    /// <summary>Gets the header button of an expander.</summary>
    /// <param name="expander">The expander.</param>
    /// <returns>The button.</returns>
    private static ToggleButton Header(Expander expander) => Aero2ButtonThemeTests.Part<ToggleButton>(expander, HeaderSiteName);

    /// <summary>Describes the brushes of the circle and the arrow.</summary>
    /// <param name="circle">The circle.</param>
    /// <param name="arrow">The arrow.</param>
    /// <returns>The colors of the stroke and fill of the circle and of the stroke of the arrow.</returns>
    private static (string? Stroke, string? Fill, string? ArrowStroke) Snapshot(Shape circle, Shape arrow) =>
        (Aero2ButtonThemeTests.ColorOf(circle.Stroke), Aero2ButtonThemeTests.ColorOf(circle.Fill), Aero2ButtonThemeTests.ColorOf(arrow.Stroke));

    /// <summary>Records what the circle draws.</summary>
    /// <param name="circle">The circle.</param>
    /// <returns>The colors of its fill and its pen.</returns>
    private static (string? Fill, string? Pen) RecordCircle(Ellipse circle)
    {
        using var drawing = new DrawingRecorder();
        circle.RenderDrawing(drawing);
        var command = (GeometryDrawCommand)drawing.Commands[0];
        return (Aero2ButtonThemeTests.ColorOf(command.Brush), Aero2ButtonThemeTests.ColorOf(command.Pen?.Brush));
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
#endif
