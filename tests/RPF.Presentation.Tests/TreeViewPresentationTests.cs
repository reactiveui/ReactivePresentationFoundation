// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the chrome a tree view and its items take from their theme templates: indentation, borders and independent expansion targets.</summary>
[NotInParallel]
public sealed class TreeViewPresentationTests
{
    /// <summary>The fixture dimension or coordinate.</summary>
    private const int BorderTop = 3;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int BorderLeft = 2;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int TestWidth = 300;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int BorderRight = 4;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int ExpanderPointerX = 9;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int HeaderPointerX = 25;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int HeaderPointerY = 10;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int TestHeight = 400;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int IndentWidth = 19;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int BorderBottom = 5;

    /// <summary>The name of the toggle button of an item.</summary>
    private const string ExpanderName = nameof(Expander);

    /// <summary>The padding of the tree view of the null brush probe.</summary>
    private const int Inset = 1;

    /// <summary>Expanding a branch leaves selection unchanged and indents its descendants.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExpanderTogglesWithoutSelectingAndIndentsChildren()
    {
        var tree = new TreeView();
        var root = new TreeViewItem { Header = new Border { Width = IndentWidth, Height = IndentWidth } };
        var leaf = new TreeViewItem { Header = new Border { Width = IndentWidth, Height = IndentWidth } };
        _ = root.Items.Add(leaf);
        _ = tree.Items.Add(root);
        Layout(tree);
        var expander = Aero2ButtonThemeTests.Part<ToggleButton>(root, ExpanderName);
        await Assert.That(expander.IsChecked).IsFalse();
        expander.DispatchPointerPressed(new(ExpanderPointerX, HeaderPointerY));
        expander.DispatchPointerReleased(new(ExpanderPointerX, HeaderPointerY));
        Layout(tree);
        await Assert.That(root.IsExpanded).IsTrue();
        await Assert.That(expander.IsChecked).IsTrue();
        await Assert.That(tree.SelectedItem).IsNull();
        await Assert.That(root.IsSelected).IsFalse();
        await Assert.That(leaf.TranslatePoint(default, root).X).IsEqualTo(IndentWidth);
        leaf.DispatchPointerPressed(new(HeaderPointerX, HeaderPointerY));
        await Assert.That(tree.SelectedItem).IsEqualTo(leaf);
        await Assert.That(root.IsSelected).IsFalse();
        expander.DispatchPointerPressed(new(ExpanderPointerX, HeaderPointerY));
        expander.DispatchPointerReleased(new(ExpanderPointerX, HeaderPointerY));
        await Assert.That(root.IsExpanded).IsFalse();
    }

    /// <summary>Explicit null brushes suppress the chrome of the theme while its border thickness and padding still place the items.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThemeChromeHonorsNullBrushesAndAsymmetricBorder()
    {
        var tree = new TreeView { Background = null, BorderBrush = null, BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom), Padding = new(Inset) };
        var root = new TreeViewItem();
        _ = tree.Items.Add(root);
        Layout(tree);
        await Assert.That(root.TranslatePoint(default, tree)).IsEqualTo(new(BorderLeft + Inset, BorderTop + Inset));
        await Assert.That(VisualTreeHelper.GetContentBounds(tree).IsEmpty).IsTrue();
    }

    /// <summary>The tree view draws the border of its template, and a selected header draws its selection brush until it is deselected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionChangesHeaderInkAndTreeHasBoundary()
    {
        var tree = new TreeView();
        var root = new TreeViewItem();
        _ = tree.Items.Add(root);
        Layout(tree);
        var header = Aero2ButtonThemeTests.Part<Border>(root, "Bd");
        var box = Aero2ButtonThemeTests.Part<Border>(tree, "Bd");
        await Assert.That(VisualTreeHelper.GetContentBounds(box).IsEmpty).IsFalse();
        await Assert.That(header.Background).IsSameReferenceAs(Brushes.Transparent);
        root.IsSelected = true;
        await Assert.That(header.Background).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        root.IsSelected = false;
        await Assert.That(header.Background).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Explicit templates own all chrome and removing them restores the templates of the theme with their expansion toggles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplatesReplaceThemeChromeAndClearingRestoresIt()
    {
        var tree = new TreeView();
        var root = new TreeViewItem { IsSelected = true };
        _ = root.Items.Add(new TreeViewItem());
        _ = tree.Items.Add(root);
        Layout(tree);
        root.Template = new(typeof(TreeViewItem)) { VisualTree = new(typeof(Border)) };
        tree.Template = new(typeof(TreeView)) { VisualTree = new(typeof(Border)) };
        Layout(tree);
        await Assert.That(ThemeTemplateTree.FindDescendant<ToggleButton>(root)).IsNull();
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.GetContentBounds(tree).IsEmpty).IsTrue();
        tree.ClearValue(Control.TemplateProperty);
        root.ClearValue(Control.TemplateProperty);
        Layout(tree);
        await Assert.That(Aero2ButtonThemeTests.Part<ToggleButton>(root, ExpanderName).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(VisualTreeHelper.GetContentBounds(Aero2ButtonThemeTests.Part<Border>(root, "Bd")).IsEmpty).IsFalse();
    }

    /// <summary>Runs both layout passes at a fixed viewport, with the tree view in a panel so that it takes the template of its theme.</summary>
    /// <param name="tree">The tree to lay out.</param>
    private static void Layout(TreeView tree)
    {
        if (tree.Parent is null)
        {
            _ = new StackPanel().Children.Add(tree);
        }

        tree.Measure(new(TestWidth, TestHeight));
        tree.Arrange(new(0, 0, TestWidth, TestHeight));
        tree.UpdateLayout();
    }
}
