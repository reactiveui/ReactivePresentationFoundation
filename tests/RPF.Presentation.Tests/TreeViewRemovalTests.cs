// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks native tree selection when a selected subtree is removed.</summary>
[NotInParallel]
public sealed class TreeViewRemovalTests
{
    /// <summary>Stores the measurement service restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for generated headers.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies selection moves to the remaining parent or first root.</summary>
    /// <param name="level">The removed hierarchy level.</param>
    /// <param name="data">Whether the leaf is a data item.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(2, true)]
    [Arguments(3, false)]
    [Arguments(3, true)]
    [Arguments(4, false)]
    [Arguments(4, true)]
    public async Task RemovedSelectionFallsBack(int level, bool data)
    {
        const int RootRemoval = 2;
        const int ClearChildren = 3;
        const int Width = 300;
        const int Height = 400;
        var tree = new TreeView();
        var root = new TreeViewItem { Header = "root", IsExpanded = true };
        var branch = new TreeViewItem { Header = "branch", IsExpanded = true };
        object leaf = data ? "leaf" : new TreeViewItem { Header = "leaf" };
        _ = root.Items.Add(branch);
        _ = branch.Items.Add(leaf);
        _ = tree.Items.Add(root);
        _ = tree.Items.Add(new TreeViewItem { Header = "sibling" });
        tree.Measure(new(Width, Height));
        tree.Arrange(new(0, 0, Width, Height));
        tree.UpdateLayout();
        var selected = data ? (TreeViewItem)branch.ItemContainerGenerator.ContainerFromItem(leaf)! : (TreeViewItem)leaf;
        selected.IsSelected = true;
        var changes = 0;
        tree.SelectedItemChanged += (_, _) => changes++;
        RemoveItem(level, tree, root, branch, leaf);

        object? expected = level switch { 0 or ClearChildren => branch, 1 => root, RootRemoval => tree.Items[0], _ => null };
        await Assert.That(tree.SelectedItem).IsEqualTo(expected);
        await Assert.That(selected.IsSelected).IsFalse();
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That((expected as TreeViewItem)?.IsSelected ?? true).IsTrue();
    }

    /// <summary>Checks explicit items can be selected before layout realizes containers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitChildSelectsBeforeLayout()
    {
        var tree = new TreeView();
        var root = new TreeViewItem();
        var leaf = new TreeViewItem();
        _ = root.Items.Add(leaf);
        _ = tree.Items.Add(root);
        leaf.IsSelected = true;
        await Assert.That(tree.SelectedItem).IsEqualTo(leaf);
        root.Items.Remove(leaf);
        await Assert.That(tree.SelectedItem).IsEqualTo(root);
    }

    /// <summary>Checks removal callbacks preserve newer selection and collection changes.</summary>
    /// <param name="realize">Whether layout realizes the hierarchy first.</param>
    /// <param name="removeParent">Whether the callback removes the newly selected parent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RemovalPreservesReentrantSelection(bool realize, bool removeParent)
    {
        const int Width = 300;
        const int Height = 400;
        var tree = new TreeView();
        var root = new TreeViewItem();
        var leaf = new TreeViewItem();
        var sibling = new TreeViewItem();
        _ = root.Items.Add(leaf);
        _ = tree.Items.Add(root);
        _ = tree.Items.Add(sibling);
        if (realize)
        {
            tree.Measure(new(Width, Height));
        }

        leaf.IsSelected = true;
        tree.SelectedItemChanged += (_, e) =>
        {
            if (!ReferenceEquals(e.NewValue, root))
            {
                return;
            }

            if (removeParent)
            {
                tree.Items.Remove(root);
            }
            else
            {
                sibling.IsSelected = true;
            }
        };
        object? expected = removeParent && !realize ? null : sibling;
        root.Items.Remove(leaf);
        await Assert.That(tree.SelectedItem).IsEqualTo(expected);
        await Assert.That(sibling.IsSelected).IsEqualTo(expected is not null);
        await Assert.That(root.IsSelected).IsFalse();
        await Assert.That(leaf.IsSelected).IsFalse();
        _ = sibling.Items.Add(leaf);
        await Assert.That(leaf.IsSelected).IsFalse();
        await Assert.That(tree.SelectedItem).IsEqualTo(expected);
    }

    /// <summary>Removes the requested subtree or item collection.</summary>
    /// <param name="level">The removal operation.</param>
    /// <param name="tree">The root tree.</param>
    /// <param name="root">The first root container.</param>
    /// <param name="branch">The nested branch container.</param>
    /// <param name="leaf">The selected leaf item.</param>
    private static void RemoveItem(int level, TreeView tree, TreeViewItem root, TreeViewItem branch, object leaf)
    {
        const int RootRemoval = 2;
        const int ClearChildren = 3;
        if (level == 0)
        {
            branch.Items.Remove(leaf);
        }
        else if (level == 1)
        {
            root.Items.Remove(branch);
        }
        else if (level == RootRemoval)
        {
            tree.Items.Remove(root);
        }
        else if (level == ClearChildren)
        {
            branch.Items.Clear();
        }
        else
        {
            tree.Items.Clear();
        }
    }
}
