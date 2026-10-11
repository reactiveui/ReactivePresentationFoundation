// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies collection positions agree with visual traversal without reconnecting retained children.</summary>
public sealed class PanelVisualOrderTests
{
    /// <summary>The first child position.</summary>
    private const int FirstIndex = 0;

    /// <summary>The second child position.</summary>
    private const int SecondIndex = 1;

    /// <summary>The third child position.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The callback count after one attachment.</summary>
    private const int AttachedTransitions = 1;

    /// <summary>The callback count after an attachment and removal.</summary>
    private const int RemovedTransitions = 2;

    /// <summary>The callback count after an attachment, removal, and reinsertion.</summary>
    private const int ReinsertedTransitions = 3;

    /// <summary>Verifies append, head insertion, and middle insertion have the same collection and visual order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InsertionsPreserveVisualOrderAndRetainedParents()
    {
        var panel = new StackPanel();
        var first = new LifecycleElement();
        var second = new LifecycleElement();
        var last = new LifecycleElement();
        var head = new LifecycleElement();
        var middle = new LifecycleElement();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(last);
        panel.Children.Insert(FirstIndex, head);
        panel.Children.Insert(ThirdIndex, middle);

        await AssertPanelOrder(panel, [head, first, middle, second, last]);
        foreach (var child in panel.Children)
        {
            await Assert.That(((LifecycleElement)child).ParentChangeCount).IsEqualTo(AttachedTransitions);
        }
    }

    /// <summary>Native occupied-slot replacement rejects, while explicit remove/insert preserves adjacent visuals.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReplacementPreservesVisualOrderAndSiblingLifecycle()
    {
        var panel = new StackPanel();
        var first = new LifecycleElement();
        var previous = new LifecycleElement();
        var last = new LifecycleElement();
        var replacement = new LifecycleElement();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(previous);
        _ = panel.Children.Add(last);

        await Assert.That(() => panel.Children[SecondIndex] = replacement).ThrowsExactly<ArgumentException>();
        await Assert.That(previous.VisualParent).IsSameReferenceAs(panel);
        panel.Children.RemoveAt(SecondIndex);
        panel.Children.Insert(SecondIndex, replacement);
        await Assert.That(panel.Children[SecondIndex]).IsSameReferenceAs(replacement);
        panel.Children[SecondIndex] = replacement;

        await AssertPanelOrder(panel, [first, replacement, last]);
        await Assert.That(previous.VisualParent).IsNull();
        await Assert.That(previous.ParentChangeCount).IsEqualTo(RemovedTransitions);
        await Assert.That(replacement.ParentChangeCount).IsEqualTo(AttachedTransitions);
        await Assert.That(first.ParentChangeCount).IsEqualTo(AttachedTransitions);
        await Assert.That(last.ParentChangeCount).IsEqualTo(AttachedTransitions);
    }

    /// <summary>Verifies invalid replacement preserves the old child and the incoming child's existing owner.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FailedReplacementPreservesCollectionAndVisualOwnership()
    {
        var panel = new StackPanel();
        var first = new LifecycleElement();
        var previous = new LifecycleElement();
        var owner = new StackPanel();
        var foreign = new LifecycleElement();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(previous);
        _ = owner.Children.Add(foreign);

        await Assert.That(() => panel.Children[SecondIndex] = foreign).ThrowsExactly<ArgumentException>();
        await Assert.That(() => panel.Children[SecondIndex] = panel).ThrowsExactly<ArgumentException>();

        await AssertPanelOrder(panel, [first, previous]);
        await AssertPanelOrder(owner, [foreign]);
        await Assert.That(previous.ParentChangeCount).IsEqualTo(AttachedTransitions);
        await Assert.That(foreign.ParentChangeCount).IsEqualTo(AttachedTransitions);
    }

    /// <summary>Verifies a remove and indexed reinsert move only the requested child through parent transitions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollectionReorderingPreservesSiblingParents()
    {
        var panel = new StackPanel();
        var first = new LifecycleElement();
        var second = new LifecycleElement();
        var moved = new LifecycleElement();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(moved);

        panel.Children.RemoveAt(ThirdIndex);
        panel.Children.Insert(FirstIndex, moved);

        await AssertPanelOrder(panel, [moved, first, second]);
        await Assert.That(first.ParentChangeCount).IsEqualTo(AttachedTransitions);
        await Assert.That(second.ParentChangeCount).IsEqualTo(AttachedTransitions);
        await Assert.That(moved.ParentChangeCount).IsEqualTo(ReinsertedTransitions);
    }

    /// <summary>Checks the recycling move keeps the child attached and updates both ordered lists.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RecyclingMoveDoesNotRepublishParentChanges()
    {
        var panel = new StackPanel();
        var first = new LifecycleElement();
        var second = new LifecycleElement();
        var moved = new LifecycleElement();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = panel.Children.Add(moved);
        var move = typeof(UIElementCollection).GetMethod("MoveInternal", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        _ = move.Invoke(panel.Children, [ThirdIndex, FirstIndex]);

        await AssertPanelOrder(panel, [moved, first, second]);
        await Assert.That(moved.ParentChangeCount).IsEqualTo(AttachedTransitions);
    }

    /// <summary>Verifies retained visual reordering changes traversal without publishing parent transitions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VisualReorderingRetainsParentsAndInvalidatesOnce()
    {
        var parent = new VisualProbe();
        var first = new LifecycleElement();
        var second = new LifecycleElement();
        var moved = new LifecycleElement();
        parent.Append(first);
        parent.Append(second);
        parent.Append(moved);
        var invalidations = FirstIndex;
        parent.Invalidated += (_, _) => invalidations++;

        parent.Move(moved, FirstIndex);
        parent.Move(moved, FirstIndex);

        await Assert.That(VisualTreeHelper.GetChild(parent, FirstIndex)).IsSameReferenceAs(moved);
        await Assert.That(VisualTreeHelper.GetChild(parent, SecondIndex)).IsSameReferenceAs(first);
        await Assert.That(VisualTreeHelper.GetChild(parent, ThirdIndex)).IsSameReferenceAs(second);
        await Assert.That(invalidations).IsEqualTo(AttachedTransitions);
        foreach (var child in parent.VisualChildren)
        {
            await Assert.That(child.VisualParent).IsSameReferenceAs(parent);
            await Assert.That(((LifecycleElement)child).ParentChangeCount).IsEqualTo(AttachedTransitions);
        }
    }

    /// <summary>Checks collection order, visual traversal order, and child ownership together.</summary>
    /// <param name="panel">The panel to inspect.</param>
    /// <param name="expected">The expected child order.</param>
    /// <returns>The asynchronous assertion result.</returns>
    private static async Task AssertPanelOrder(Panel panel, UIElement[] expected)
    {
        await Assert.That(panel.Children.Count).IsEqualTo(expected.Length);
        await Assert.That(VisualTreeHelper.GetChildrenCount(panel)).IsEqualTo(expected.Length);
        for (var index = FirstIndex; index < expected.Length; index++)
        {
            await Assert.That(panel.Children[index]).IsSameReferenceAs(expected[index]);
            await Assert.That(VisualTreeHelper.GetChild(panel, index)).IsSameReferenceAs(expected[index]);
            await Assert.That(VisualTreeHelper.GetParent(expected[index])).IsSameReferenceAs(panel);
        }
    }

    /// <summary>Records parent transitions without relying on a native window host.</summary>
    private sealed class LifecycleElement : UIElement
    {
        /// <summary>Gets the number of attachment or detachment callbacks.</summary>
        public int ParentChangeCount { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            base.OnVisualParentChanged();
            ParentChangeCount++;
        }
    }

    /// <summary>Exposes protected visual attachment and reordering for lifecycle assertions.</summary>
    private sealed class VisualProbe : Visual
    {
        /// <summary>Appends an unparented visual.</summary>
        /// <param name="child">The child to attach.</param>
        public void Append(Visual child) => AttachVisual(child);

        /// <summary>Moves a retained visual without detaching it.</summary>
        /// <param name="child">The child to reposition.</param>
        /// <param name="index">The final visual position.</param>
        public void Move(Visual child, int index) => MoveVisualChild(child, index);
    }
}
