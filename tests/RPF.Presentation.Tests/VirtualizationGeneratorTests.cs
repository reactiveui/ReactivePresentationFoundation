// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the item container generator contract for a virtualizing panel that realizes its containers itself.</summary>
public sealed class VirtualizationGeneratorTests
{
    /// <summary>The number of items.</summary>
    private const int ItemCount = 10;

    /// <summary>The first realized item of the scenarios.</summary>
    private const int FirstRealized = 2;

    /// <summary>The second realized item, next to the first.</summary>
    private const int SecondRealized = 3;

    /// <summary>The third realized item, after a gap.</summary>
    private const int ThirdRealized = 7;

    /// <summary>An unrealized item between the realized ones.</summary>
    private const int Unrealized = 5;

    /// <summary>The offset of the unrealized item from the last realized item before it.</summary>
    private const int UnrealizedOffset = 2;

    /// <summary>The available layout size.</summary>
    private const double LayoutSize = 100;

    /// <summary>The items of the first two realized containers.</summary>
    private static readonly object[] FirstTwo = [FirstRealized, SecondRealized];

    /// <summary>The item of the first realized container.</summary>
    private static readonly object[] FirstOnly = [FirstRealized];

    /// <summary>Verifies nothing is realized until the panel generates, and positions count the realized items as in WPF.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PositionsCountTheRealizedItems()
    {
        var (_, panel, generator) = Create();
        var before = generator.GeneratorPositionFromIndex(Unrealized);
        Realize(panel, generator, FirstRealized, SecondRealized, ThirdRealized);

        await Assert.That(panel.Children.Count).IsEqualTo(SecondRealized);
        await Assert.That(before).IsEqualTo(new(-1, Unrealized + 1));
        await Assert.That(generator.GeneratorPositionFromIndex(FirstRealized)).IsEqualTo(new(0, 0));
        await Assert.That(generator.GeneratorPositionFromIndex(ThirdRealized)).IsEqualTo(new(FirstRealized, 0));
        await Assert.That(generator.GeneratorPositionFromIndex(Unrealized)).IsEqualTo(new(1, UnrealizedOffset));
        await Assert.That(generator.GeneratorPositionFromIndex(0)).IsEqualTo(new(-1, 1));
        await Assert.That(generator.IndexFromGeneratorPosition(new(1, UnrealizedOffset))).IsEqualTo(Unrealized);
        await Assert.That(generator.IndexFromGeneratorPosition(new(-1, 1))).IsEqualTo(0);
        await Assert.That(generator.IndexFromGeneratorPosition(new(-1, -1))).IsEqualTo(ItemCount - 1);
    }

    /// <summary>Verifies unrealized items have no container and realized ones map both ways.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task UnrealizedItemsHaveNoContainer()
    {
        var (control, panel, generator) = Create();
        Realize(panel, generator, FirstRealized);
        var container = control.ItemContainerGenerator.ContainerFromIndex(FirstRealized);

        await Assert.That(control.ItemContainerGenerator.ContainerFromIndex(Unrealized)).IsNull();
        await Assert.That(control.ItemContainerGenerator.ContainerFromItem(Unrealized)).IsNull();
        await Assert.That(container).IsNotNull();
        await Assert.That(control.ItemContainerGenerator.IndexFromContainer(container!)).IsEqualTo(FirstRealized);
        await Assert.That(control.ItemContainerGenerator.ItemFromContainer(container!)).IsEqualTo(FirstRealized);
    }

    /// <summary>Verifies generation reports newly realized containers once, and a realized item is returned again without being new.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GenerationReportsNewlyRealizedContainers()
    {
        var (_, panel, generator) = Create();
        Realize(panel, generator, FirstRealized);
        bool first;
        bool second;
        DependencyObject? realized;
        DependencyObject? next;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(FirstRealized), GeneratorDirection.Forward, true))
        {
            realized = generator.GenerateNext(out first);
            next = generator.GenerateNext(out second);
        }

        DependencyObject? stopped;
        using (generator.StartAt(new(-1, 0), GeneratorDirection.Forward))
        {
            _ = generator.GenerateNext();
            _ = generator.GenerateNext();
            stopped = generator.GenerateNext();
        }

        await Assert.That(first).IsFalse();
        await Assert.That(realized).IsSameReferenceAs(panel.Children[0]);
        await Assert.That(second).IsTrue();
        await Assert.That(next).IsNotNull();
        await Assert.That(stopped).IsNull();
    }

    /// <summary>Verifies a container is in the panel and linked to its item when it is prepared.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContainersAreAttachedAndLinkedWhenPrepared()
    {
        var (control, panel, generator) = Create();
        Realize(panel, generator, FirstRealized, ThirdRealized);

        await Assert.That(control.Prepared.Count).IsEqualTo(FirstRealized);
        await Assert.That(control.Prepared[0].Item).IsEqualTo(FirstRealized);
        await Assert.That(control.Prepared[0].Index).IsEqualTo(FirstRealized);
        await Assert.That(control.Prepared[0].Parent).IsSameReferenceAs(panel);
        await Assert.That(control.Prepared[1].Index).IsEqualTo(ThirdRealized);
    }

    /// <summary>Verifies removal clears the containers and makes their items unrealized again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoveClearsContainers()
    {
        var (control, panel, generator) = Create();
        Realize(panel, generator, FirstRealized, SecondRealized, ThirdRealized);
        var removed = panel.Children[0];
        generator.Remove(new(0, 0), FirstRealized);

        await Assert.That(control.Cleared).IsEquivalentTo(FirstTwo);
        await Assert.That(control.ItemContainerGenerator.ContainerFromIndex(FirstRealized)).IsNull();
        await Assert.That(control.ItemContainerGenerator.IndexFromContainer(removed)).IsEqualTo(-1);
        await Assert.That(generator.GeneratorPositionFromIndex(ThirdRealized)).IsEqualTo(new(0, 0));
        await Assert.That(() => generator.Remove(new(0, 1), 1)).Throws<ArgumentException>();
        await Assert.That(() => generator.Remove(new(1, 0), 1)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a recycled container is reused for another item and prepared again for it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RecycledContainersAreReused()
    {
        var (control, panel, generator) = Create();
        Realize(panel, generator, FirstRealized);
        var recycled = panel.Children[0];
        ((IRecyclingItemContainerGenerator)generator).Recycle(new(0, 0), 1);
        bool isNew;
        DependencyObject? reused;
        using (generator.StartAt(generator.GeneratorPositionFromIndex(ThirdRealized), GeneratorDirection.Forward, true))
        {
            reused = generator.GenerateNext(out isNew);
        }

        generator.PrepareItemContainer(reused!);

        await Assert.That(reused).IsSameReferenceAs(recycled);
        await Assert.That(isNew).IsFalse();
        await Assert.That(control.Cleared).IsEquivalentTo(FirstOnly);
        await Assert.That(control.Prepared[^1].Item).IsEqualTo(ThirdRealized);
        await Assert.That(control.ItemContainerGenerator.IndexFromContainer(recycled)).IsEqualTo(ThirdRealized);
    }

    /// <summary>Verifies collection changes are reported with generator positions over the realized items.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ItemsChangedReportsGeneratorPositions()
    {
        var (control, panel, generator) = Create();
        Realize(panel, generator, FirstRealized, ThirdRealized);
        var changes = new List<ItemsChangedEventArgs>();
        control.ItemContainerGenerator.ItemsChanged += (_, e) => changes.Add(e);
        var items = (ObservableCollection<int>)control.ItemsSource!;

        items.Insert(0, -1);
        items.RemoveAt(Unrealized + 1);
        items.RemoveAt(SecondRealized);
        items.Move(0, ItemCount - FirstRealized);
        items.Clear();

        await Assert.That(changes.Count).IsEqualTo(Unrealized);
        await Assert.That(changes[0].Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        await Assert.That(changes[0].Position).IsEqualTo(new(-1, 1));
        await Assert.That(changes[1].Position).IsEqualTo(new(0, SecondRealized));
        await Assert.That(changes[1].ItemUICount).IsEqualTo(0);
        await Assert.That(changes[2].Position).IsEqualTo(new(0, 0));
        await Assert.That(changes[2].ItemUICount).IsEqualTo(1);
        await Assert.That(changes[3].Action).IsEqualTo(NotifyCollectionChangedAction.Move);
        await Assert.That(changes[3].OldPosition).IsEqualTo(new(-1, 1));
        await Assert.That(changes[4].Action).IsEqualTo(NotifyCollectionChangedAction.Reset);
        await Assert.That(panel.Children.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a non-virtualizing panel still gets every container from the items control.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NonVirtualizingPanelGetsEveryContainer()
    {
        var control = new RecordingItemsControl { ItemsSource = CreateItems() };
        _ = control.ItemContainerGenerator.ContainerFromIndex(0);
        IItemContainerGenerator generator = control.ItemContainerGenerator;

        await Assert.That(control.Prepared.Count).IsEqualTo(ItemCount);
        await Assert.That(generator.GeneratorPositionFromIndex(Unrealized)).IsEqualTo(new(Unrealized, 0));
    }

    /// <summary>Creates a measured items control whose panel leaves generation to the test.</summary>
    /// <returns>The control, its panel and its generator.</returns>
    private static (RecordingItemsControl Control, ManualPanel Panel, IItemContainerGenerator Generator) Create()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(ManualPanel));
        var control = new RecordingItemsControl { ItemsPanel = new(new(typeof(ManualPanel))), ItemsSource = CreateItems() };
        control.Measure(new(LayoutSize, LayoutSize));
        ManualPanel? panel = null;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(control); index++)
        {
            panel ??= VisualTreeHelper.GetChild(control, index) as ManualPanel;
        }

        return (control, panel!, control.ItemContainerGenerator);
    }

    /// <summary>Creates the items.</summary>
    /// <returns>The items.</returns>
    private static ObservableCollection<int> CreateItems()
    {
        var items = new ObservableCollection<int>();
        for (var index = 0; index < ItemCount; index++)
        {
            items.Add(index);
        }

        return items;
    }

    /// <summary>Realizes items the way a virtualizing panel does: generate, insert, prepare.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="generator">The generator.</param>
    /// <param name="indices">The item indices, in increasing order.</param>
    private static void Realize(ManualPanel panel, IItemContainerGenerator generator, params int[] indices)
    {
        foreach (var index in indices)
        {
            using (generator.StartAt(generator.GeneratorPositionFromIndex(index), GeneratorDirection.Forward, true))
            {
                var child = (UIElement)generator.GenerateNext(out var isNew)!;
                if (isNew)
                {
                    panel.Insert(generator.GeneratorPositionFromIndex(index).Index, child);
                    generator.PrepareItemContainer(child);
                }
            }
        }
    }

    /// <summary>A virtualizing stack panel whose layout leaves generation to the test.</summary>
    public sealed class ManualPanel : VirtualizingStackPanel
    {
        /// <summary>Inserts a generated child.</summary>
        /// <param name="index">The child index.</param>
        /// <param name="child">The child.</param>
        internal void Insert(int index, UIElement child) => InsertInternalChild(index, child);

        /// <summary>Generates nothing.</summary>
        /// <param name="availableSize">The available size.</param>
        /// <returns>An empty size.</returns>
        protected override Size MeasureOverride(Size availableSize) => default;

        /// <summary>Arranges nothing.</summary>
        /// <param name="finalSize">The final size.</param>
        /// <returns>The size used, all of the final size.</returns>
        protected override Size ArrangeOverride(Size finalSize) => finalSize;
    }

    /// <summary>Records container preparation and clearing.</summary>
    private sealed class RecordingItemsControl : ItemsControl
    {
        /// <summary>Gets the state of each container when it was prepared.</summary>
        internal List<PrepareRecord> Prepared { get; } = [];

        /// <summary>Gets the items whose containers were cleared.</summary>
        internal List<object> Cleared { get; } = [];

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            Prepared.Add(new(item, ItemContainerGenerator.IndexFromContainer(element), VisualTreeHelper.GetParent(element)));
            base.PrepareContainerForItemOverride(element, item);
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            Cleared.Add(item);
            base.ClearContainerForItemOverride(element, item);
        }
    }

    /// <summary>The state of a container while it is prepared.</summary>
    /// <param name="Item">The item.</param>
    /// <param name="Index">The index reported by the generator.</param>
    /// <param name="Parent">The visual parent.</param>
    private sealed record PrepareRecord(object Item, int Index, DependencyObject? Parent);
}
