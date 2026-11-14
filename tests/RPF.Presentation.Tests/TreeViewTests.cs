// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises retained hierarchical containers and tree selection on Linux.</summary>
[NotInParallel]
public class TreeViewTests
{
    /// <summary>The repeated branch header used by tree fixtures.</summary>
    private const string BranchName = "branch";

    /// <summary>The test layout width.</summary>
    private const int TestWidth = 300;

    /// <summary>The test layout height.</summary>
    private const int TestHeight = 400;

    /// <summary>Stores the text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for generated headers.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies generated headers expose the selected data value and clear on removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedContainerSelectsDataAndRemovalClearsSelection()
    {
        var tree = new TreeView { SelectedValuePath = "Length" };
        _ = tree.Items.Add(BranchName);
        tree.Measure(new(TestWidth, TestHeight));
        var container = FindContainer(tree)!;
        object? observed = null;
        tree.SelectedItemChanged += (_, e) => observed = e.NewValue;
        container.IsSelected = true;
        await Assert.That(container.Header).IsEqualTo(BranchName);
        await Assert.That(tree.SelectedItem).IsEqualTo(BranchName);
        await Assert.That(tree.SelectedValue).IsEqualTo(BranchName.Length);
        await Assert.That(observed).IsEqualTo(BranchName);
        tree.Items.Clear();
        await Assert.That(tree.SelectedItem).IsNull();
        await Assert.That(container.IsSelected).IsFalse();
    }

    /// <summary>Verifies selection remains exclusive across nested item owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionIsExclusiveAcrossNestedOwners()
    {
        var tree = new TreeView();
        var branch = new TreeViewItem { Header = BranchName };
        var leaf = new TreeViewItem { Header = "leaf" };
        var sibling = new TreeViewItem { Header = "sibling" };
        _ = branch.Items.Add(leaf);
        _ = tree.Items.Add(branch);
        _ = tree.Items.Add(sibling);
        tree.Measure(new(TestWidth, TestHeight));
        leaf.IsSelected = true;
        await Assert.That(tree.SelectedItem).IsEqualTo(leaf);
        sibling.IsSelected = true;
        await Assert.That(leaf.IsSelected).IsFalse();
        await Assert.That(sibling.IsSelected).IsTrue();
        await Assert.That(tree.SelectedItem).IsEqualTo(sibling);
        leaf.IsSelected = true;
        tree.Items.Remove(branch);
        await Assert.That(tree.SelectedItem).IsEqualTo(sibling);
    }

    /// <summary>Verifies recursive expansion and keyboard traversal respect collapsed descendants.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExpansionAndNavigationUseVisibleHierarchy()
    {
        var tree = new KeyboardTree();
        var branch = new TreeViewItem { Header = BranchName };
        var leaf = new TreeViewItem { Header = "leaf" };
        var sibling = new TreeViewItem { Header = "sibling" };
        _ = branch.Items.Add(leaf);
        _ = tree.Items.Add(branch);
        _ = tree.Items.Add(sibling);
        tree.Measure(new(TestWidth, TestHeight));
        branch.IsSelected = true;
        tree.Press(System.Windows.Input.Key.Down);
        await Assert.That(tree.SelectedItem).IsEqualTo(sibling);
        branch.IsSelected = true;
        branch.ExpandSubtree();
        await Assert.That(branch.IsExpanded).IsTrue();
        await Assert.That(leaf.IsExpanded).IsTrue();
        tree.Press(System.Windows.Input.Key.Down);
        await Assert.That(tree.SelectedItem).IsEqualTo(leaf);
        tree.Press(System.Windows.Input.Key.Left);
        await Assert.That(leaf.IsExpanded).IsFalse();
        tree.Press(System.Windows.Input.Key.Left);
        await Assert.That(tree.SelectedItem).IsEqualTo(branch);
    }

    /// <summary>Finds the first generated tree item through the actual visual tree.</summary>
    /// <param name="parent">The visual owner.</param>
    /// <returns>The first item container, if any.</returns>
    private static TreeViewItem? FindContainer(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is TreeViewItem item)
            {
                return item;
            }

            var descendant = FindContainer(child);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }

    /// <summary>Exposes the supported canonical keyboard callback.</summary>
    private sealed class KeyboardTree : TreeView
    {
        /// <summary>Dispatches one key to the tree.</summary>
        /// <param name="key">The navigation key.</param>
        public void Press(System.Windows.Input.Key key) => OnKeyDown(new(key));
    }
}
