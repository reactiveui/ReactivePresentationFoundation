// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the keys of the tree view that WPF handles in <c>TreeViewItem.OnKeyDown</c> and <c>TreeView.OnKeyDown</c>: numeric pad keys, page keys, scrolling and the mirrored arrows.</summary>
[NotInParallel]
public sealed class TreeViewKeyboardTests
{
    /// <summary>The header of the item that has children.</summary>
    private const string BranchHeader = "branch";

    /// <summary>The number two, for the second last item and for half of the items.</summary>
    private const int Two = 2;

    /// <summary>The height of the header of an item.</summary>
    private const double HeaderHeight = 20;

    /// <summary>The height of a tree view that shows a handful of items.</summary>
    private const double ViewportHeight = 100;

    /// <summary>The number of items of the long trees.</summary>
    private const int LongCount = 100;

    /// <summary>Stores the text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for the items.</summary>
    [Before(Test)]
    public void BeforeTest() => _previousMeasurer = TextServices.Measurer;

    /// <summary>Restores the preceding text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Add expands an item that has items and Subtract collapses it, and a leaf does not handle either key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddAndSubtractExpandAndCollapseAnItemWithItems()
    {
        var branch = new KeyItem { Header = BranchHeader };
        _ = branch.Items.Add(new TreeViewItem { Header = "leaf" });
        var leaf = new KeyItem { Header = "leaf" };

        var added = branch.Press(Key.Add);
        var expanded = branch.IsExpanded;
        var addedAgain = branch.Press(Key.Add);
        var subtracted = branch.Press(Key.Subtract);
        var collapsed = !branch.IsExpanded;

        await Assert.That((added.Handled, expanded, addedAgain.Handled, subtracted.Handled, collapsed)).IsEqualTo((true, true, false, true, true));
        await Assert.That(leaf.Press(Key.Add).Handled).IsFalse();
        await Assert.That(leaf.Press(Key.Subtract).Handled).IsFalse();
    }

    /// <summary>A disabled item does not expand on Add.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddDoesNotExpandADisabledItem()
    {
        var branch = new KeyItem { Header = BranchHeader, IsEnabled = false };
        _ = branch.Items.Add(new TreeViewItem { Header = "leaf" });

        var args = branch.Press(Key.Add);

        await Assert.That((args.Handled, branch.IsExpanded)).IsEqualTo((false, false));
    }

    /// <summary>Multiply expands the whole subtree of the selected item and handles the key; nothing happens without a selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiplyExpandsTheSubtreeOfTheSelectedItem()
    {
        var tree = new KeyboardTree();
        var branch = new TreeViewItem { Header = BranchHeader };
        var middle = new TreeViewItem { Header = "middle" };
        var leaf = new TreeViewItem { Header = "leaf" };
        _ = middle.Items.Add(leaf);
        _ = branch.Items.Add(middle);
        _ = tree.Items.Add(branch);
        ItemsLayout.Run(tree);

        var without = tree.Press(Key.Multiply);
        branch.IsSelected = true;
        var with = tree.Press(Key.Multiply);

        await Assert.That((without.Handled, with.Handled)).IsEqualTo((false, true));
        await Assert.That((branch.IsExpanded, middle.IsExpanded)).IsEqualTo((true, true));
    }

    /// <summary>Multiply asks the overridable ExpandSubtree, so a derived tree view can disable it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiplyUsesTheOverridableExpandSubtree()
    {
        var tree = new RefusingTree();
        var branch = new TreeViewItem { Header = BranchHeader };
        _ = branch.Items.Add(new TreeViewItem { Header = "leaf" });
        _ = tree.Items.Add(branch);
        ItemsLayout.Run(tree);
        branch.IsSelected = true;

        var args = tree.Press(Key.Multiply);

        await Assert.That((args.Handled, branch.IsExpanded, tree.Asked)).IsEqualTo((false, false, true));
    }

    /// <summary>In a right-to-left tree the arrows swap: Left expands and Right collapses.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RightToLeftSwapsTheExpandingArrows()
    {
        var tree = new KeyboardTree { FlowDirection = FlowDirection.RightToLeft };
        var branch = new TreeViewItem { Header = BranchHeader };
        _ = branch.Items.Add(new TreeViewItem { Header = "leaf" });
        _ = tree.Items.Add(branch);
        ItemsLayout.Run(tree);
        branch.IsSelected = true;

        _ = tree.Press(Key.Right);
        var afterRight = branch.IsExpanded;
        _ = tree.Press(Key.Left);
        var afterLeft = branch.IsExpanded;
        _ = tree.Press(Key.Left);
        var afterSecondLeft = branch.IsExpanded;

        await Assert.That((afterRight, afterLeft, afterSecondLeft)).IsEqualTo((false, true, true));
    }

    /// <summary>In a virtualizing tree Down and Up reach containers that are not realized, and End and Home go to the ends of the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LineNavigationRealizesContainersOfAVirtualizingTree()
    {
        var tree = CreateTree(true);
        var first = (TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0)!;
        first.IsSelected = true;
        var realizedLast = tree.ItemContainerGenerator.ContainerFromIndex(LongCount - 1);

        _ = tree.Press(Key.End);
        var atEnd = (int)tree.SelectedItem!;
        _ = tree.Press(Key.Up);
        var beforeEnd = (int)tree.SelectedItem!;
        _ = tree.Press(Key.Down);
        _ = tree.Press(Key.Home);
        var atHome = (int)tree.SelectedItem!;
        _ = tree.Press(Key.Down);
        var second = (int)tree.SelectedItem!;

        await Assert.That(realizedLast).IsNull();
        await Assert.That(atEnd).IsEqualTo(LongCount - 1);
        await Assert.That(beforeEnd).IsEqualTo(LongCount - Two);
        await Assert.That(atHome).IsEqualTo(0);
        await Assert.That(second).IsEqualTo(1);
    }

    /// <summary>PageDown selects the last item that fits the viewport and a second PageDown scrolls a page and selects the last item of the new page; PageUp goes back.</summary>
    /// <param name="virtualizing">Whether the tree virtualizes its items.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PageKeysMoveByViewportPages(bool virtualizing)
    {
        var tree = CreateTree(virtualizing);
        ((TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0)!).IsSelected = true;

        _ = tree.Press(Key.PageDown);
        var firstPage = (int)tree.SelectedItem!;
        _ = tree.Press(Key.PageDown);
        var secondPage = (int)tree.SelectedItem!;
        _ = tree.Press(Key.PageUp);
        var back = (int)tree.SelectedItem!;

        await Assert.That(firstPage).IsGreaterThan(0).And.IsLessThan(LongCount / Two);
        await Assert.That(secondPage).IsGreaterThan(firstPage);
        await Assert.That(back).IsLessThan(secondPage);
    }

    /// <summary>PageDown without a selection selects the first item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageDownWithoutSelectionSelectsTheFirstItem()
    {
        var tree = CreateTree(false);

        var args = tree.Press(Key.PageDown);

        await Assert.That((args.Handled, (int)tree.SelectedItem!)).IsEqualTo((true, 0));
    }

    /// <summary>With Control held the arrow and page keys scroll the viewer and leave the selection alone.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ControlWithNavigationKeysScrollsWithoutSelecting()
    {
        var tree = CreateTree(false);
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(tree)!;
        ((TreeViewItem)tree.ItemContainerGenerator.ContainerFromIndex(0)!).IsSelected = true;

        var down = tree.Press(Key.Down, ModifierKeys.Control);
        viewer.UpdateLayout();
        var afterLine = viewer.VerticalOffset;
        var page = tree.Press(Key.PageDown, ModifierKeys.Control);
        viewer.UpdateLayout();
        var afterPage = viewer.VerticalOffset;

        await Assert.That((down.Handled, page.Handled, (int)tree.SelectedItem!)).IsEqualTo((true, true, 0));
        await Assert.That(afterLine).IsGreaterThan(0);
        await Assert.That(afterPage).IsGreaterThan(afterLine);
    }

    /// <summary>Builds a themed tree view with many items, each with a header of a fixed height, laid out in a short viewport.</summary>
    /// <param name="virtualizing">Whether the tree virtualizes.</param>
    /// <returns>The tree view.</returns>
    private static KeyboardTree CreateTree(bool virtualizing)
    {
        TextServices.Measurer ??= new BrowserTestTextMeasurer();
        var tree = new KeyboardTree { Height = ViewportHeight, Width = ViewportHeight };
        VirtualizingPanel.SetIsVirtualizing(tree, virtualizing);
        for (var index = 0; index < LongCount; index++)
        {
            _ = tree.Items.Add(index);
        }

        tree.ItemTemplate = new() { VisualTree = CreateHeader() };
        _ = new StackPanel().Children.Add(tree);
        ItemsLayout.Run(tree);
        return tree;
    }

    /// <summary>Creates the visual tree of the template of the items: a border of the header height.</summary>
    /// <returns>The factory.</returns>
    private static FrameworkElementFactory CreateHeader()
    {
        var factory = new FrameworkElementFactory(typeof(Border));
        factory.SetValue(FrameworkElement.HeightProperty, HeaderHeight);
        return factory;
    }

    /// <summary>A tree view that exposes the key handler.</summary>
    private class KeyboardTree : TreeView
    {
        /// <summary>Sends a key to the tree view.</summary>
        /// <param name="key">The key.</param>
        /// <param name="modifiers">The held modifiers.</param>
        /// <returns>The arguments after the handler ran.</returns>
        public KeyEventArgs Press(Key key, ModifierKeys modifiers = ModifierKeys.None)
        {
            var args = new KeyEventArgs(key, modifiers);
            OnKeyDown(args);
            return args;
        }
    }

    /// <summary>A tree view whose subtree expansion refuses.</summary>
    private sealed class RefusingTree : KeyboardTree
    {
        /// <summary>Gets a value indicating whether the tree was asked to expand a subtree.</summary>
        public bool Asked { get; private set; }

        /// <inheritdoc/>
        protected override bool ExpandSubtree(TreeViewItem item)
        {
            Asked = true;
            return false;
        }
    }

    /// <summary>A tree view item that exposes the key handler.</summary>
    private sealed class KeyItem : TreeViewItem
    {
        /// <summary>Sends a key to the item.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The arguments after the handler ran.</returns>
        public KeyEventArgs Press(Key key)
        {
            var args = new KeyEventArgs(key);
            OnKeyDown(args);
            return args;
        }
    }
}
#endif
