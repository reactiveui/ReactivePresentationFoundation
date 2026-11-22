// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Builds laid-out list views with a grid view and finds their header and row parts, for the grid view header tests.</summary>
internal static class GridViewTestHost
{
    /// <summary>The width of the columns of the probes.</summary>
    internal const double ColumnWidth = 80;

    /// <summary>The middle of a length.</summary>
    private const double Half = 0.5;

    /// <summary>The size of the probes.</summary>
    private const double Extent = 400;

    /// <summary>The number of items of the probes.</summary>
    private const int ItemCount = 3;

    /// <summary>The name of the thumb that resizes the column.</summary>
    private const string GripperName = "PART_HeaderGripper";

    /// <summary>Creates a list view with a grid view of two columns and three items, laid out.</summary>
    /// <param name="width">The requested width of both columns, or <see cref="double.NaN"/> for automatic width.</param>
    /// <param name="extraItem">An item that is added after the others, or null.</param>
    /// <returns>The list view; the first column shows the length of the item, the second the item.</returns>
    internal static ListView Create(double width = ColumnWidth, string? extraItem = null)
    {
        var listView = Build(width, extraItem);
        var host = new StackPanel();
        _ = host.Children.Add(listView);
        _ = listView.ApplyTemplate();
        Layout(listView);
        return listView;
    }

    /// <summary>Creates a list view like <see cref="Create"/> in a window that is shown, so that its elements are visible.</summary>
    /// <param name="width">The requested width of both columns, or <see cref="double.NaN"/> for automatic width.</param>
    /// <param name="extraItem">An item that is added after the others, or null.</param>
    /// <param name="window">The window, which the caller closes.</param>
    /// <returns>The list view.</returns>
    internal static ListView CreateShown(double width, string? extraItem, out Window window)
    {
        var listView = Build(width, extraItem);
        window = new Window { Content = listView };
        window.Show();
        Layout(listView);
        return listView;
    }

    /// <summary>Lays a list view out again.</summary>
    /// <param name="listView">The list view.</param>
    internal static void Layout(ListView listView)
    {
        listView.Measure(new(Extent, Extent));
        listView.Arrange(new(0, 0, Extent, Extent));
        listView.UpdateLayout();
    }

    /// <summary>Gets the header row presenter of a list view.</summary>
    /// <param name="listView">The list view.</param>
    /// <returns>The presenter.</returns>
    internal static GridViewHeaderRowPresenter Presenter(ListView listView) => First<GridViewHeaderRowPresenter>(listView)!;

    /// <summary>Gets the headers that show the columns, in the order of the columns.</summary>
    /// <param name="listView">The list view.</param>
    /// <returns>The headers.</returns>
    internal static List<GridViewColumnHeader> Headers(ListView listView)
    {
        var headers = new List<GridViewColumnHeader>();
        foreach (var column in ((GridView)listView.View!).Columns)
        {
            headers.Add(HeaderOf(listView, column));
        }

        return headers;
    }

    /// <summary>Gets the header of a column.</summary>
    /// <param name="listView">The list view.</param>
    /// <param name="column">The column.</param>
    /// <returns>The header whose role is normal.</returns>
    internal static GridViewColumnHeader HeaderOf(ListView listView, GridViewColumn column)
    {
        var presenter = Presenter(listView);
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(presenter); index++)
        {
            if (VisualTreeHelper.GetChild(presenter, index) is GridViewColumnHeader { Role: GridViewColumnHeaderRole.Normal } header && ReferenceEquals(header.Column, column))
            {
                return header;
            }
        }

        throw new InvalidOperationException("The column has no header.");
    }

    /// <summary>Gets the header of a role of the presenter.</summary>
    /// <param name="listView">The list view.</param>
    /// <param name="role">The role.</param>
    /// <returns>The first header with the role.</returns>
    internal static GridViewColumnHeader RoleHeader(ListView listView, GridViewColumnHeaderRole role)
    {
        var presenter = Presenter(listView);
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(presenter); index++)
        {
            if (VisualTreeHelper.GetChild(presenter, index) is GridViewColumnHeader header && header.Role == role)
            {
                return header;
            }
        }

        throw new InvalidOperationException("The presenter has no such header.");
    }

    /// <summary>Gets the resize gripper of a header.</summary>
    /// <param name="header">The header.</param>
    /// <returns>The thumb.</returns>
    internal static Thumb Gripper(GridViewColumnHeader header) => Aero2ButtonThemeTests.Part<Thumb>(header, GripperName);

    /// <summary>Gets the center of an element in the coordinates of an ancestor.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ancestor">The ancestor.</param>
    /// <returns>The point.</returns>
    internal static Point CenterIn(FrameworkElement element, UIElement ancestor) => element.TranslatePoint(new(element.ActualWidth * Half, element.ActualHeight * Half), ancestor);

    /// <summary>Gets the center of an element in its own coordinates.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The point.</returns>
    internal static Point Center(FrameworkElement element) => new(element.ActualWidth * Half, element.ActualHeight * Half);

    /// <summary>Converts a point in the coordinates of the header row presenter to the coordinates of an element below it.</summary>
    /// <param name="target">The element that receives the pointer.</param>
    /// <param name="presenter">The presenter.</param>
    /// <param name="point">The point in the coordinates of the presenter.</param>
    /// <returns>The point in the coordinates of the element.</returns>
    internal static Point Local(UIElement target, UIElement presenter, Point point) => presenter.TranslatePoint(point, target);

    /// <summary>Gets the cell texts of the first row, from left to right.</summary>
    /// <param name="listView">The list view.</param>
    /// <returns>The texts of the cells.</returns>
    internal static List<string> FirstRowTexts(ListView listView)
    {
        var row = First<GridViewRowPresenter>((ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!)!;
        var cells = new List<(double X, string Text)>();
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(row); index++)
        {
            if (VisualTreeHelper.GetChild(row, index) is TextBlock text)
            {
                cells.Add((text.TranslatePoint(default, row).X, text.Text));
            }
        }

        cells.Sort(static (left, right) => left.X.CompareTo(right.X));
        var texts = new List<string>();
        foreach (var cell in cells)
        {
            texts.Add(cell.Text);
        }

        return texts;
    }

    /// <summary>Gets where the cells of the first row start, from left to right, which is where the columns start.</summary>
    /// <param name="listView">The list view.</param>
    /// <returns>The offsets of the cells, without their margins.</returns>
    internal static List<double> FirstRowOffsets(ListView listView)
    {
        var row = First<GridViewRowPresenter>((ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!)!;
        var offsets = new List<double>();
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(row); index++)
        {
            var cell = (FrameworkElement)VisualTreeHelper.GetChild(row, index);
            offsets.Add(cell.TranslatePoint(default, row).X - cell.Margin.Left);
        }

        offsets.Sort();
        return offsets;
    }

    /// <summary>Finds the first element of a type below an element, in the visual tree.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The element to search below.</param>
    /// <returns>The element, or null.</returns>
    internal static T? First<T>(DependencyObject root)
        where T : class
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found)
            {
                return found;
            }

            if (First<T>(child) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }

    /// <summary>Creates a list view with a grid view of two columns and the items.</summary>
    /// <param name="width">The requested width of both columns.</param>
    /// <param name="extraItem">An item that is added after the others, or null.</param>
    /// <returns>The list view.</returns>
    private static ListView Build(double width, string? extraItem)
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "A", Width = width, DisplayMemberBinding = new Binding("Length") });
        view.Columns.Add(new GridViewColumn { Header = "B", Width = width, DisplayMemberBinding = new Binding() });
        var listView = new ListView { View = view, Width = Extent, Height = Extent };
        for (var index = 0; index < ItemCount; index++)
        {
            _ = listView.Items.Add($"item{index}");
        }

        if (extraItem is not null)
        {
            _ = listView.Items.Add(extraItem);
        }

        return listView;
    }
}
