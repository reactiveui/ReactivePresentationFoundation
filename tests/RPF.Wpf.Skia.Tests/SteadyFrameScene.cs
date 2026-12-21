// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using SkiaSharp;
using Path = System.Windows.Shapes.Path;

namespace RPF.Wpf.Skia.Tests;

/// <summary>
/// A window-like scene of common controls for the steady-state frame measurements: a two-column grid of a text block, buttons, a check box,
/// a radio button, an unfocused and a focused text box, a virtualizing and a non-virtualizing list box of 50 strings, a closed combo box,
/// a slider, a determinate progress bar, an image of a writeable bitmap, shapes, labels and a templated items control.
/// </summary>
internal sealed class SteadyFrameScene : IDisposable
{
    /// <summary>The width of the scene and its surface.</summary>
    internal const int Width = 480;

    /// <summary>The height of the scene and its surface.</summary>
    internal const int Height = 720;

    /// <summary>The number of string items of each list box.</summary>
    private const int ListItems = 50;

    /// <summary>The number of columns of the grid.</summary>
    private const int Columns = 2;

    /// <summary>The maximum of the ranges of the slider and the progress bar.</summary>
    private const double RangeMaximum = 100;

    /// <summary>The height of the progress bar.</summary>
    private const double BarHeight = 12;

    /// <summary>The space around each cell.</summary>
    private const double Spacing = 2;

    /// <summary>The resolution of the writeable bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The number of bytes of a Bgra32 pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The shift that varies the green channel of the bitmap.</summary>
    private const int GreenShift = 2;

    /// <summary>The offset of the red channel in a Bgra32 pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The angle of the gradient.</summary>
    private const double GradientAngle = 45;

    /// <summary>The corner radius of the gradient rectangle.</summary>
    private const double CornerRadius = 4;

    /// <summary>The thickness of the path stroke.</summary>
    private const double PathStroke = 2;

    /// <summary>The height of the list boxes.</summary>
    private const double ListHeight = 120;

    /// <summary>The size of the shapes.</summary>
    private const double ShapeSize = 40;

    /// <summary>The size of the writeable bitmap.</summary>
    private const int BitmapSize = 16;

    /// <summary>The number of labels of the stack panel.</summary>
    private const int Labels = 3;

    /// <summary>The number of objects of the templated items control.</summary>
    private const int DataItems = 4;

    /// <summary>The value of the progress bar and the slider.</summary>
    private const double Progress = 40;

    /// <summary>The divisor that finds the centre of an element.</summary>
    private const double Half = 2;

    /// <summary>The margin of each cell.</summary>
    private static readonly Thickness CellMargin = new(Spacing);

    /// <summary>The surface the frames draw into, as the bitmap a native window presents.</summary>
    private readonly SKBitmap _bitmap = new(Width, Height, SKColorType.Bgra8888, SKAlphaType.Opaque);

    /// <summary>The canvas of the surface, reused for every frame.</summary>
    private readonly SKCanvas _canvas;

    /// <summary>The renderer reused for every frame.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The dispatcher of the scene.</summary>
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>Whether the pointer is over the second button.</summary>
    private bool _overSecond;

    /// <summary>Initializes a new instance of the <see cref="SteadyFrameScene"/> class, laid out and drawn until the frames are steady.</summary>
    /// <param name="warmUpFrames">The number of frames drawn before the scene is returned.</param>
    internal SteadyFrameScene(int warmUpFrames)
    {
        _canvas = new(_bitmap);
        First = new() { Content = "First button", Margin = CellMargin };
        Second = new() { Content = "Second button", Margin = CellMargin };
        UnfocusedBox = new() { Text = "Unfocused text", Margin = CellMargin };
        FocusedBox = new() { Text = "Focused text", Margin = CellMargin };
        UIElement[] cells =
        [
            new TextBlock { Text = "A text block of the steady frame", Margin = CellMargin },
            First,
            new CheckBox { Content = "Check box", IsChecked = true, Margin = CellMargin },
            new RadioButton { Content = "Radio button", IsChecked = true, Margin = CellMargin },
            UnfocusedBox,
            FocusedBox,
            CreateList(virtualizing: true),
            CreateList(virtualizing: false),
            CreateComboBox(),
            new Slider { Minimum = 0, Maximum = RangeMaximum, Value = Progress, Margin = CellMargin },
            new ProgressBar { Minimum = 0, Maximum = RangeMaximum, Value = Progress, Height = BarHeight, Margin = CellMargin },
            new Image { Source = CreateBitmap(), Width = BitmapSize, Height = BitmapSize, Margin = CellMargin },
            new Ellipse { Width = ShapeSize, Height = ShapeSize, Fill = Brushes.SteelBlue, Stroke = Brushes.Black, StrokeThickness = 1 },
            CreateGradientRectangle(),
            CreatePath(),
            CreateLabels(),
            CreateItemsControl(),
            Second,
        ];
        Root = CreateGrid(cells);
        _ = Keyboard.Focus(FocusedBox);
        _ = LayOut();
        for (var frame = 0; frame < warmUpFrames; frame++)
        {
            _ = ToggleHover();
            _ = Render();
        }

        _ = Hover(false);
        for (var frame = 0; frame < warmUpFrames; frame++)
        {
            _ = LayOut();
            _ = Render();
            _ = Frame();
        }
    }

    /// <summary>Gets the root of the scene.</summary>
    internal Grid Root { get; }

    /// <summary>Gets the first button of the hover change.</summary>
    internal Button First { get; }

    /// <summary>Gets the second button of the hover change.</summary>
    internal Button Second { get; }

    /// <summary>Gets the text box without the keyboard focus.</summary>
    internal TextBox UnfocusedBox { get; }

    /// <summary>Gets the text box with the keyboard focus.</summary>
    internal TextBox FocusedBox { get; }

    /// <summary>Gets the surface the frames draw into.</summary>
    internal SKBitmap Bitmap => _bitmap;

    /// <inheritdoc />
    public void Dispose()
    {
        _canvas.Dispose();
        _bitmap.Dispose();
    }

    /// <summary>Runs a layout pass of the scene, which has nothing to do when nothing was invalidated.</summary>
    /// <returns>The width of the root.</returns>
    internal double LayOut()
    {
        Root.Measure(new(Width, Height));
        Root.Arrange(new(0, 0, Width, Height));
        Root.UpdateLayout();
        return Root.ActualWidth;
    }

    /// <summary>Draws the tree as it is into the reused canvas.</summary>
    /// <returns>The width of the root.</returns>
    internal double Render()
    {
        _renderer.Render(Root, _canvas);
        return Root.ActualWidth;
    }

    /// <summary>
    /// Runs one frame as the application loop does: the dispatcher processes its due work, the window lays the tree out and draws it on a
    /// cleared, scaled canvas that it restores afterwards, as the platform window does before it presents the bitmap.
    /// </summary>
    /// <returns>The width of the root.</returns>
    internal double Frame()
    {
        _dispatcher.Pump();
        Root.UpdateLayout();
        var saved = _canvas.Save();
        try
        {
            _canvas.Clear(SKColors.White);
            _canvas.Scale(1);
            _renderer.Render(Root, _canvas);
        }
        finally
        {
            _canvas.RestoreToCount(saved);
        }

        return Root.ActualWidth;
    }

    /// <summary>Moves the pointer onto the first or the second button and runs a frame.</summary>
    /// <param name="second">Whether the pointer moves onto the second button.</param>
    /// <returns>The width of the root.</returns>
    internal double Hover(bool second)
    {
        _overSecond = second;
        var target = second ? Second : First;
        var center = target.TranslatePoint(new(target.ActualWidth / Half, target.ActualHeight / Half), Root);
        Root.DispatchPointerMoved(center);
        return Frame();
    }

    /// <summary>Moves the pointer onto the other button and runs a frame.</summary>
    /// <returns>The width of the root.</returns>
    internal double ToggleHover() => Hover(!_overSecond);

    /// <summary>Creates the grid of two columns that holds the cells, row by row.</summary>
    /// <param name="cells">The elements of the cells.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateGrid(UIElement[] cells)
    {
        var grid = new Grid { Background = Brushes.White };
        for (var column = 0; column < Columns; column++)
        {
            grid.ColumnDefinitions.Add(new());
        }

        for (var row = 0; row < (cells.Length + Columns - 1) / Columns; row++)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        }

        for (var index = 0; index < cells.Length; index++)
        {
            Grid.SetRow(cells[index], index / Columns);
            Grid.SetColumn(cells[index], index % Columns);
            _ = grid.Children.Add(cells[index]);
        }

        return grid;
    }

    /// <summary>Creates a list box of string items.</summary>
    /// <param name="virtualizing">Whether the list box virtualizes its items.</param>
    /// <returns>The list box.</returns>
    private static ListBox CreateList(bool virtualizing)
    {
        var list = new ListBox { Height = ListHeight, Margin = CellMargin };
        VirtualizingPanel.SetIsVirtualizing(list, virtualizing);
        for (var index = 0; index < ListItems; index++)
        {
            _ = list.Items.Add(string.Create(CultureInfo.InvariantCulture, $"Item {index}"));
        }

        list.SelectedIndex = 1;
        return list;
    }

    /// <summary>Creates a closed combo box with a selected item.</summary>
    /// <returns>The combo box.</returns>
    private static ComboBox CreateComboBox()
    {
        var combo = new ComboBox { Margin = CellMargin };
        _ = combo.Items.Add("First choice");
        _ = combo.Items.Add("Second choice");
        combo.SelectedIndex = 0;
        return combo;
    }

    /// <summary>Creates a writeable bitmap with a pattern.</summary>
    /// <returns>The bitmap.</returns>
    private static WriteableBitmap CreateBitmap()
    {
        var bitmap = new WriteableBitmap(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null);
        var pixels = new byte[BitmapSize * BitmapSize * PixelBytes];
        for (var index = 0; index < pixels.Length; index += PixelBytes)
        {
            pixels[index] = (byte)index;
            pixels[index + 1] = (byte)(index >> GreenShift);
            pixels[index + RedOffset] = byte.MaxValue;
            pixels[index + PixelBytes - 1] = byte.MaxValue;
        }

        bitmap.WritePixels(new(0, 0, BitmapSize, BitmapSize), pixels, BitmapSize * PixelBytes, 0);
        return bitmap;
    }

    /// <summary>Creates a rectangle filled with a linear gradient.</summary>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateGradientRectangle()
    {
        var brush = new LinearGradientBrush(Colors.Orange, Colors.Purple, GradientAngle);
        brush.Freeze();
        return new() { Width = ShapeSize * Half, Height = ShapeSize, Fill = brush, RadiusX = CornerRadius, RadiusY = CornerRadius };
    }

    /// <summary>Creates a path with a triangle geometry.</summary>
    /// <returns>The path.</returns>
    private static Path CreatePath()
    {
        var figure = new PathFigure { StartPoint = new(0, ShapeSize), IsClosed = true };
        figure.Segments.Add(new LineSegment(new(ShapeSize / Half, 0), true));
        figure.Segments.Add(new LineSegment(new(ShapeSize, ShapeSize), true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return new() { Data = geometry, Fill = Brushes.Gold, Stroke = Brushes.DarkRed, StrokeThickness = PathStroke };
    }

    /// <summary>Creates a stack panel of labels.</summary>
    /// <returns>The stack panel.</returns>
    private static StackPanel CreateLabels()
    {
        var panel = new StackPanel();
        for (var index = 0; index < Labels; index++)
        {
            _ = panel.Children.Add(new Label { Content = string.Create(CultureInfo.InvariantCulture, $"Label {index}") });
        }

        return panel;
    }

    /// <summary>Creates an items control whose data template binds a text block to each object.</summary>
    /// <returns>The items control.</returns>
    private static ItemsControl CreateItemsControl()
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding(nameof(SceneItem.Name)));
        var items = new List<SceneItem>(DataItems);
        for (var index = 0; index < DataItems; index++)
        {
            items.Add(new(string.Create(CultureInfo.InvariantCulture, $"Object {index}")));
        }

        return new() { ItemTemplate = new() { VisualTree = text }, ItemsSource = items };
    }

    /// <summary>An object shown by the templated items control.</summary>
    /// <param name="name">The shown name.</param>
    internal sealed class SceneItem(string name)
    {
        /// <summary>Gets the shown name.</summary>
        public string Name { get; } = name;
    }
}
