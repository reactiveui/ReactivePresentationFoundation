// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme style of <see cref="GroupBox"/> from the Aero2 theme dictionary: the template tree, the values, the layout and the gap mask.</summary>
public sealed class Aero2GroupBoxThemeTests
{
    /// <summary>The width of the header of the probes.</summary>
    private const double HeaderWidth = 20;

    /// <summary>The height of the header of the probes.</summary>
    private const double HeaderHeight = 10;

    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The width of the outer columns and the height of the last row.</summary>
    private const double Edge = 6;

    /// <summary>The padding of the header horizontally, on both sides.</summary>
    private const double HeaderPaddingWidth = 6;

    /// <summary>The padding of the header vertically, above.</summary>
    private const double HeaderPaddingHeight = 1;

    /// <summary>The border of a group box.</summary>
    private const string BorderColor = "#FFD5DFE5";

    /// <summary>The name of the header border.</summary>
    private const string HeaderName = "Header";

    /// <summary>The number of children of the root grid.</summary>
    private const int RootChildCount = 4;

    /// <summary>The corner radius of the outer borders.</summary>
    private const double OuterRadius = 4;

    /// <summary>The tolerance of the layout comparisons.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The row of the borders and the second row or column of the grid.</summary>
    private const int Second = 1;

    /// <summary>The row the content is in, the number of rows the header spans and the number of columns the content spans.</summary>
    private const int Third = 2;

    /// <summary>The number of rows the borders span.</summary>
    private const int BorderRows = 3;

    /// <summary>The corner radius of the middle border.</summary>
    private const double MiddleRadius = 3;

    /// <summary>The corner radius of the inner border.</summary>
    private const double InnerRadius = 2;

    /// <summary>The padding of the header borders on the left and right.</summary>
    private const double HeaderSidePadding = 3;

    /// <summary>The left padding of the content of the probe.</summary>
    private const double PaddingLeft = 2;

    /// <summary>The top padding of the content of the probe.</summary>
    private const double PaddingTop = 3;

    /// <summary>The right padding of the content of the probe.</summary>
    private const double PaddingRight = 4;

    /// <summary>The bottom padding of the content of the probe.</summary>
    private const double PaddingBottom = 5;

    /// <summary>The thickness of the border.</summary>
    private static readonly Thickness One = new(1);

    /// <summary>A group box has the grid with the borders, the header border with its presenter and the content presenter of the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheGridTheBordersAndThePresenters()
    {
        var header = CreateHeader();
        var content = CreateContent();
        var box = Aero2ButtonThemeTests.Host(new GroupBox { Header = header, Content = content });
        await Assert.That(DependencyPropertyHelper.GetValueSource(box, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var grid = (Grid)VisualTreeHelper.GetChild(box, 0);
        await Assert.That(grid.SnapsToDevicePixels).IsTrue();
        await Assert.That(grid.Children.Count).IsEqualTo(RootChildCount);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(RootChildCount);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(RootChildCount);
        await Assert.That((grid.ColumnDefinitions[0].Width, grid.ColumnDefinitions[1].Width, grid.ColumnDefinitions[2].Width, grid.ColumnDefinitions[3].Width))
            .IsEqualTo((new GridLength(Edge), GridLength.Auto, new(1, GridUnitType.Star), new GridLength(Edge)));
        await Assert.That((grid.RowDefinitions[0].Height, grid.RowDefinitions[1].Height, grid.RowDefinitions[2].Height, grid.RowDefinitions[3].Height))
            .IsEqualTo((GridLength.Auto, GridLength.Auto, new(1, GridUnitType.Star), new GridLength(Edge)));
        var background = (Border)grid.Children[0];
        await Assert.That(background.CornerRadius).IsEqualTo(new(OuterRadius));
        await Assert.That((Grid.GetRow(background), Grid.GetRowSpan(background), Grid.GetColumn(background), Grid.GetColumnSpan(background))).IsEqualTo((Second, BorderRows, 0, RootChildCount));
        await Assert.That(background.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(background.BorderThickness).IsEqualTo(One);
        var outline = (Border)grid.Children[1];
        await Assert.That(outline.BorderBrush).IsSameReferenceAs(Brushes.White);
        await Assert.That((Grid.GetRow(outline), Grid.GetRowSpan(outline), Grid.GetColumnSpan(outline))).IsEqualTo((Second, BorderRows, RootChildCount));
        var middle = (Border)outline.Child;
        await Assert.That(middle.CornerRadius).IsEqualTo(new(MiddleRadius));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(middle.BorderBrush)).IsEqualTo(BorderColor);
        var inner = (Border)middle.Child;
        await Assert.That(inner.CornerRadius).IsEqualTo(new(InnerRadius));
        await Assert.That(inner.BorderBrush).IsSameReferenceAs(Brushes.White);
        var headerBorder = (Border)grid.Children[2];
        await Assert.That(headerBorder.Name).IsEqualTo(HeaderName);
        await Assert.That(headerBorder.Padding).IsEqualTo(new(HeaderSidePadding, 1, HeaderSidePadding, 0));
        await Assert.That((Grid.GetRow(headerBorder), Grid.GetRowSpan(headerBorder), Grid.GetColumn(headerBorder))).IsEqualTo((0, Third, Second));
        var headerPresenter = (ContentPresenter)headerBorder.Child;
        await Assert.That(headerPresenter.ContentSource).IsEqualTo("Header");
        await Assert.That(headerPresenter.Content).IsSameReferenceAs(header);
        await Assert.That(headerPresenter.RecognizesAccessKey).IsTrue();
        var contentPresenter = (ContentPresenter)grid.Children[3];
        await Assert.That(contentPresenter.Content).IsSameReferenceAs(content);
        await Assert.That((Grid.GetRow(contentPresenter), Grid.GetColumn(contentPresenter), Grid.GetColumnSpan(contentPresenter))).IsEqualTo((Third, Second, Third));
        await Assert.That(box.Template!.FindName(HeaderName, box)).IsSameReferenceAs(headerBorder);
    }

    /// <summary>The style gives the group box its border color and thickness, and the content presenter takes the padding as its margin.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheThemeValues()
    {
        var box = Aero2ButtonThemeTests.Host(new GroupBox { Header = CreateHeader(), Content = CreateContent(), Padding = new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom) });
        var grid = (Grid)VisualTreeHelper.GetChild(box, 0);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(box.BorderThickness).IsEqualTo(One);
        await Assert.That(box.Focusable).IsFalse();
        await Assert.That(((ContentPresenter)grid.Children[3]).Margin).IsEqualTo(new(PaddingLeft, PaddingTop, PaddingRight, PaddingBottom));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(((Border)grid.Children[0]).Background)).IsNull();
    }

    /// <summary>The header sits in the second column over two rows, and the content below it starts at the left edge column.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderAndContentAreLaidOutByTheGrid()
    {
        var box = Aero2ButtonThemeTests.Host(new GroupBox { Header = CreateHeader(), Content = CreateContent() });
        var grid = (Grid)VisualTreeHelper.GetChild(box, 0);
        var headerBorder = (Border)grid.Children[2];
        var contentPresenter = (ContentPresenter)grid.Children[3];
        var headerOrigin = VisualTreeHelper.GetOffset(headerBorder);
        var contentOrigin = VisualTreeHelper.GetOffset(contentPresenter);
        await Assert.That(headerBorder.ActualWidth).IsEqualTo(HeaderWidth + HeaderPaddingWidth).Within(Tolerance);
        await Assert.That(headerBorder.ActualHeight).IsEqualTo(HeaderHeight + HeaderPaddingHeight).Within(Tolerance);
        await Assert.That(headerOrigin.X).IsEqualTo(Edge).Within(Tolerance);
        await Assert.That(contentOrigin.X).IsEqualTo(Edge).Within(Tolerance);
        await Assert.That(contentOrigin.Y).IsEqualTo(HeaderHeight + HeaderPaddingHeight).Within(Tolerance);
    }

    /// <summary>The opacity mask of the outline is made by the gap mask converter from the width of the header and the size of the border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OutlineHasTheGapMask()
    {
        var box = Aero2ButtonThemeTests.Host(new GroupBox { Header = CreateHeader(), Content = CreateContent() });
        box.UpdateLayout();
        var grid = (Grid)VisualTreeHelper.GetChild(box, 0);
        var outline = (Border)grid.Children[1];
        var mask = outline.OpacityMask as VisualBrush;
        await Assert.That(mask).IsNotNull();
        var expected = new BorderGapMaskConverter().Convert(
            [HeaderWidth + HeaderPaddingWidth, outline.ActualWidth, outline.ActualHeight],
            typeof(Brush),
            "7",
            System.Globalization.CultureInfo.InvariantCulture) as VisualBrush;
        await Assert.That(((Grid)mask!.Visual!).ColumnDefinitions.Count).IsEqualTo(((Grid)expected!.Visual!).ColumnDefinitions.Count);
        await Assert.That(((Grid)mask.Visual).ColumnDefinitions[1].Width).IsEqualTo(((Grid)expected.Visual).ColumnDefinitions[1].Width);
        await Assert.That(((Grid)mask.Visual).ColumnDefinitions[1].Width.Value).IsEqualTo(HeaderWidth + HeaderPaddingWidth).Within(Tolerance);
    }

    /// <summary>The group box has no drawing of its own; its template draws the background in the normal state and the new background after a change.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupBoxRendersTheBordersOfItsTemplate()
    {
        var box = Aero2ButtonThemeTests.Host(new GroupBox { Header = CreateHeader(), Content = CreateContent(), Background = Brushes.Yellow });
        var grid = (Grid)VisualTreeHelper.GetChild(box, 0);
        var background = (Border)grid.Children[0];
        var outline = (Border)grid.Children[1];
        using var own = new DrawingRecorder();
        box.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(background);
        box.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(background);
        using var outlineDrawing = new DrawingRecorder();
        outline.RenderDrawing(outlineDrawing);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That(normal.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Yellow));
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
        await Assert.That(outlineDrawing.Commands.Count).IsGreaterThan(0);
    }

    /// <summary>Creates a sized header that needs no text measurement.</summary>
    /// <returns>The header.</returns>
    private static Border CreateHeader() => new() { Width = HeaderWidth, Height = HeaderHeight };

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };
}
#endif
