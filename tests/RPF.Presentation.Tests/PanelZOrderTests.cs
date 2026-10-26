// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies stable drawing order independently of layout and parent ownership.</summary>
public sealed class PanelZOrderTests
{
    /// <summary>The arranged test viewport dimension.</summary>
    private const double ViewSize = 100;

    /// <summary>Default indices reuse the original visual list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultIndicesUseSourceOrderWithoutAnOrderAllocation()
    {
        var panel = new Grid();
        var first = new Border();
        var second = new Border();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);

        await Assert.That(Panel.GetZIndex(first)).IsEqualTo(0);
        await Assert.That(ReferenceEquals(panel.DrawingChildren, panel.VisualChildren)).IsTrue();
        await Assert.That(ReferenceEquals(panel.DrawingChildren[0], first)).IsTrue();
        await Assert.That(ReferenceEquals(panel.DrawingChildren[1], second)).IsTrue();
    }

    /// <summary>Sorting supports negative indices and stable ties without changing source order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DrawingOrderPreservesTiesSourceOrderAndParents()
    {
        var panel = new Grid();
        var overlay = new Border();
        var first = new Border();
        var second = new Border();
        Panel.SetZIndex(overlay, int.MaxValue);
        Panel.SetZIndex(first, int.MinValue);
        Panel.SetZIndex(second, int.MinValue);
        _ = panel.Children.Add(overlay);
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);

        var order = panel.DrawingChildren;
        await Assert.That(ReferenceEquals(order[0], first)).IsTrue();
        await Assert.That(ReferenceEquals(order[1], second)).IsTrue();
        await Assert.That(ReferenceEquals(order[2], overlay)).IsTrue();
        await Assert.That(ReferenceEquals(order, panel.DrawingChildren)).IsTrue();
        await Assert.That(ReferenceEquals(panel.Children[0], overlay)).IsTrue();
        await Assert.That(ReferenceEquals(panel.VisualChildren[0], overlay)).IsTrue();
        await Assert.That(ReferenceEquals(overlay.VisualParent, panel)).IsTrue();
        await Assert.That(ReferenceEquals(first.VisualParent, panel)).IsTrue();
    }

    /// <summary>Changing or clearing an index invalidates drawing while keeping layout valid.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexChangesAndClearRefreshOrderWithoutRelayout()
    {
        var panel = new Grid();
        var first = new Border();
        var second = new Border();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        panel.Measure(new(ViewSize, ViewSize));
        panel.Arrange(new(0, 0, ViewSize, ViewSize));
        var invalidations = 0;
        panel.Invalidated += (_, _) => invalidations++;

        Panel.SetZIndex(first, 1);
        var changedOrder = panel.DrawingChildren;
        var measureValid = panel.IsMeasureValid;
        var arrangeValid = panel.IsArrangeValid;
        var childMeasureValid = first.IsMeasureValid;
        first.ClearValue(Panel.ZIndexProperty);

        await Assert.That(ReferenceEquals(changedOrder[1], first)).IsTrue();
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsTrue();
        await Assert.That(childMeasureValid).IsTrue();
        await Assert.That(invalidations > 0).IsTrue();
        await Assert.That(ReferenceEquals(panel.DrawingChildren, panel.VisualChildren)).IsTrue();
        await Assert.That(Panel.GetZIndex(first)).IsEqualTo(0);
    }

    /// <summary>Insertions and replacements use their final collection position for equal indices.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionMutationsInvalidateCachedDrawingOrder()
    {
        var panel = new Grid();
        var overlay = new Border();
        var first = new Border();
        var inserted = new Border();
        var replacement = new Border();
        Panel.SetZIndex(overlay, 1);
        _ = panel.Children.Add(overlay);
        _ = panel.Children.Add(first);
        _ = panel.DrawingChildren;
        panel.Children.Insert(1, inserted);
        var insertedOrder = panel.DrawingChildren;
        await Assert.That(() => panel.Children[1] = replacement).ThrowsExactly<ArgumentException>();
        panel.Children.RemoveAt(1);
        panel.Children.Insert(1, replacement);
        var replacementOrder = panel.DrawingChildren;
        panel.Children.Remove(first);
        var removedOrder = panel.DrawingChildren;
        panel.Children.Clear();

        await Assert.That(ReferenceEquals(insertedOrder[0], inserted)).IsTrue();
        await Assert.That(ReferenceEquals(insertedOrder[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(replacementOrder[0], replacement)).IsTrue();
        await Assert.That(ReferenceEquals(replacementOrder[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(removedOrder[0], replacement)).IsTrue();
        await Assert.That(ReferenceEquals(removedOrder[1], overlay)).IsTrue();
        await Assert.That(inserted.VisualParent).IsNull();
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(replacement.VisualParent).IsNull();
        await Assert.That(panel.DrawingChildren.Count).IsEqualTo(0);
    }

    /// <summary>Parent invalidation observers see the updated visual list during collection callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MutationCallbacksCanReadDrawingOrderBeforeCollectionFinishes()
    {
        var panel = new Grid();
        var overlay = new Border();
        var content = new Border();
        Panel.SetZIndex(overlay, 1);
        _ = panel.Children.Add(overlay);
        IReadOnlyList<Visual>? observed = null;
        panel.Invalidated += (_, _) => observed = panel.DrawingChildren;
        _ = panel.Children.Add(content);

        await Assert.That(observed).IsNotNull();
        await Assert.That(ReferenceEquals(panel.DrawingChildren[0], content)).IsTrue();
        await Assert.That(ReferenceEquals(panel.DrawingChildren[1], overlay)).IsTrue();
    }

    /// <summary>Bindings update the attached property and refresh the parent's cached order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingRefreshesDrawingOrder()
    {
        var panel = new Grid();
        var first = new Border();
        var second = new Border();
        var source = new LayerModel { Layer = 1 };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        using var binding = first.SetBinding(Panel.ZIndexProperty, new Binding(nameof(LayerModel.Layer)) { Source = source });
        var initial = panel.DrawingChildren;
        source.Layer = -1;

        await Assert.That(Panel.GetZIndex(first)).IsEqualTo(-1);
        await Assert.That(ReferenceEquals(initial[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(panel.DrawingChildren[0], first)).IsTrue();
    }

    /// <summary>Attached-property access rejects null elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedAccessorsRejectNull()
    {
        await Assert.That(static () => Panel.GetZIndex(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Panel.SetZIndex(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>A notifying drawing-index source.</summary>
    private sealed class LayerModel : INotifyPropertyChanged
    {
        /// <summary>Raised when the drawing index changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the drawing index.</summary>
        public int Layer
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Layer)));
            }
        }
    }
}
