// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace TreeViewRemovalOracle;

/// <summary>Records native default tree chrome and expansion selection behavior.</summary>
[STAThreadExecutor]
[NotInParallel]
public sealed class PresentationTests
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
    private const int TestHeight = 400;

    /// <summary>The fixture dimension or coordinate.</summary>
    private const int BorderBottom = 5;

    /// <summary>Checks the native expansion target toggles without selecting its item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExpansionTargetTogglesWithoutSelecting()
    {
        var tree = new TreeView();
        var root = new TreeViewItem { Header = "root" };
        _ = root.Items.Add(new TreeViewItem { Header = "leaf" });
        _ = tree.Items.Add(root);
        tree.Measure(new(TestWidth, TestHeight));
        tree.Arrange(new(0, 0, TestWidth, TestHeight));
        tree.UpdateLayout();
        var expander = Find<ToggleButton>(root)!;
        await Assert.That(expander).IsNotNull();
        await Assert.That(expander.Focusable).IsFalse();
        _ = typeof(ToggleButton).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(expander, null);
        await Assert.That(root.IsExpanded).IsTrue();
        await Assert.That(root.IsSelected).IsFalse();
        await Assert.That(tree.SelectedItem).IsNull();
        await Assert.That(tree.BorderThickness).IsEqualTo(new(1));
    }

    /// <summary>Checks explicit null values reach the native template's border.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitNullBrushesAndBorderReachTemplate()
    {
        var tree = new TreeView { Background = null, BorderBrush = null, BorderThickness = new(BorderLeft, BorderTop, BorderRight, BorderBottom) };
        _ = tree.Items.Add(new TreeViewItem { Header = "root" });
        _ = tree.ApplyTemplate();
        tree.Measure(new(TestWidth, TestHeight));
        tree.Arrange(new(0, 0, TestWidth, TestHeight));
        tree.UpdateLayout();
        var border = Find<Border>(tree)!;
        await Assert.That(border).IsNotNull();
        await Assert.That(border.Background).IsNull();
        await Assert.That(border.BorderBrush).IsNull();
        await Assert.That(border.BorderThickness).IsEqualTo(tree.BorderThickness);
    }

    /// <summary>Finds the first native visual of the requested type.</summary>
    /// <typeparam name="T">The visual type.</typeparam>
    /// <param name="owner">The root to inspect.</param>
    /// <returns>The matching visual.</returns>
    private static T? Find<T>(DependencyObject owner)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(owner); index++)
        {
            var child = VisualTreeHelper.GetChild(owner, index);
            if (child is T match)
            {
                return match;
            }

            if (Find<T>(child) is { } descendant)
            {
                return descendant;
            }
        }

        return null;
    }
}
