// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks default tree chrome, indentation, and independent expansion targets.</summary>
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

    /// <summary>The collapsed triangle's tip probe coordinate.</summary>
    private const int GlyphTipX = 11;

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
        var expander = FindExpander(root);
        await Assert.That(expander).IsNotNull();
        using var collapsedGlyph = new DrawingRecorder();
        expander!.RenderDrawing(collapsedGlyph);
        var collapsedShape = await Assert.That(collapsedGlyph.Commands[0]).IsTypeOf<GeometryDrawCommand>();
        var glyphTip = new Point(GlyphTipX, HeaderPointerY);
        await Assert.That(collapsedShape!.Geometry.FillContains(glyphTip)).IsTrue();
        expander!.DispatchPointerPressed(new(ExpanderPointerX, HeaderPointerY));
        expander.DispatchPointerReleased(new(ExpanderPointerX, HeaderPointerY));
        Layout(tree);
        await Assert.That(root.IsExpanded).IsTrue();
        await Assert.That(tree.SelectedItem).IsNull();
        await Assert.That(root.IsSelected).IsFalse();
        using var expandedGlyph = new DrawingRecorder();
        expander.RenderDrawing(expandedGlyph);
        var expandedShape = await Assert.That(expandedGlyph.Commands[0]).IsTypeOf<GeometryDrawCommand>();
        await Assert.That(expandedShape!.Geometry.FillContains(glyphTip)).IsFalse();
        await Assert.That(VisualTreeHelper.GetOffset(leaf.VisualParent!).X).IsEqualTo(IndentWidth);
        leaf.DispatchPointerPressed(new(HeaderPointerX, HeaderPointerY));
        await Assert.That(tree.SelectedItem).IsEqualTo(leaf);
        await Assert.That(root.IsSelected).IsFalse();
        expander.DispatchPointerPressed(new(ExpanderPointerX, HeaderPointerY));
        expander.DispatchPointerReleased(new(ExpanderPointerX, HeaderPointerY));
        await Assert.That(root.IsExpanded).IsFalse();
    }

    /// <summary>Explicit null brushes suppress default chrome while preserving border layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultSurfaceHonorsNullBrushesAndAsymmetricBorder()
    {
        var tree = new TreeView { Background = null, BorderBrush = null, BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom), Padding = new(1) };
        var root = new TreeViewItem();
        _ = tree.Items.Add(root);
        Layout(tree);
        await Assert.That(VisualTreeHelper.GetOffset(root.VisualParent!)).IsEqualTo(new(BorderTop, BorderRight));
        await Assert.That(VisualTreeHelper.GetContentBounds(tree).IsEmpty).IsTrue();
    }

    /// <summary>Default chrome and selected header ink are retained and invalidated on deselection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionChangesHeaderInkAndDefaultTreeHasBoundary()
    {
        var tree = new TreeView();
        var root = new TreeViewItem();
        _ = tree.Items.Add(root);
        Layout(tree);
        await Assert.That(VisualTreeHelper.GetContentBounds(tree)).IsEqualTo(new(0, 0, TestWidth, TestHeight));
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsTrue();
        root.IsSelected = true;
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsFalse();
        root.IsSelected = false;
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsTrue();
    }

    /// <summary>Explicit templates own all chrome and removing them restores expansion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplatesReplaceDefaultChromeAndRestoreExpansion()
    {
        var tree = new TreeView();
        var root = new TreeViewItem { IsSelected = true };
        _ = root.Items.Add(new TreeViewItem());
        _ = tree.Items.Add(root);
        Layout(tree);
        var expander = FindExpander(root)!;
        root.Template = new(typeof(TreeViewItem)) { VisualTree = new(typeof(Border)) };
        tree.Template = new(typeof(TreeView)) { VisualTree = new(typeof(Border)) };
        Layout(tree);
        await Assert.That(expander.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsTrue();
        await Assert.That(VisualTreeHelper.GetContentBounds(tree).IsEmpty).IsTrue();
        tree.Template = null;
        root.Template = null;
        Layout(tree);
        await Assert.That(expander.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(VisualTreeHelper.GetContentBounds(root).IsEmpty).IsFalse();
    }

    /// <summary>Finds the independent glyph in the default visual composition.</summary>
    /// <param name="item">The branch to inspect.</param>
    /// <returns>The glyph target.</returns>
    private static FrameworkElement? FindExpander(TreeViewItem item)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(item); index++)
        {
            if (VisualTreeHelper.GetChild(item, index) is FrameworkElement child && child.GetType().Name == "TreeViewExpander")
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Runs both layout passes at a fixed viewport.</summary>
    /// <param name="tree">The tree to lay out.</param>
    private static void Layout(TreeView tree)
    {
        tree.Measure(new(TestWidth, TestHeight));
        tree.Arrange(new(0, 0, TestWidth, TestHeight));
    }
}
