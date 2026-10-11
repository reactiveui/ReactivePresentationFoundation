// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public item container generator of an items control.</summary>
[NotInParallel]
public sealed class ItemContainerGeneratorTests
{
    /// <summary>The number of items used.</summary>
    private const int ItemCount = 3;

    /// <summary>The dimensions of the available layout area.</summary>
    private const double LayoutExtent = 400;

    /// <summary>The number of nested replacement notifications.</summary>
    private const int NestedReplacementCount = 2;

    /// <summary>Stores the text measurement service active before each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text measurement for the item and tab hosts.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The generator maps realized containers to items and indices both ways.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapsContainersToItemsAndIndices()
    {
        var owner = new ItemsControl();
        _ = owner.Items.Add("a");
        _ = owner.Items.Add("b");
        var generator = owner.ItemContainerGenerator;

        var container = generator.ContainerFromIndex(1);
        await Assert.That(container).IsNotNull();
        await Assert.That(generator.IndexFromContainer(container!)).IsEqualTo(1);
        await Assert.That(generator.ItemFromContainer(container!)).IsEqualTo("b");
        await Assert.That(ReferenceEquals(generator.ContainerFromItem("b"), container)).IsTrue();
        await Assert.That(generator.ItemFromContainer(new Border())).IsEqualTo(DependencyProperty.UnsetValue);
        await Assert.That(generator.IndexFromContainer(new Border())).IsEqualTo(-1);
        await Assert.That(generator.Status).IsEqualTo(GeneratorStatus.ContainersGenerated);
    }

    /// <summary>Generation walks forward from a position and then ends with null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratesContainersForward()
    {
        var owner = new ItemsControl();
        _ = owner.Items.Add("a");
        _ = owner.Items.Add("b");
        _ = owner.Items.Add("c");
        IItemContainerGenerator generator = owner.ItemContainerGenerator;

        var start = generator.GeneratorPositionFromIndex(1);
        var seen = 0;
        using (generator.StartAt(start, GeneratorDirection.Forward, true))
        {
            while (generator.GenerateNext() is not null)
            {
                seen++;
            }
        }

        await Assert.That(seen).IsEqualTo(ItemCount - 1);
        await Assert.That(generator.IndexFromGeneratorPosition(start)).IsEqualTo(1);
        await Assert.That(generator.GeneratorPositionFromIndex(ItemCount).Index).IsEqualTo(-1);
    }

    /// <summary>Changing the items raises <see cref="ItemContainerGenerator.ItemsChanged"/>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RaisesItemsChanged()
    {
        var owner = new ItemsControl();
        var count = 0;
        owner.ItemContainerGenerator.ItemsChanged += (_, e) => count += e.ItemCount;
        _ = owner.Items.Add("a");
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Only replacements that exchange a realized container notify the generator's subscribers.</summary>
    /// <param name="oldOwn">Whether the original item supplies its own container.</param>
    /// <param name="newOwn">Whether the replacement item supplies its own container.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RealizedReplacementPublishesNewContainer(bool oldOwn, bool newOwn)
    {
        var owner = new ListBox();
        object old = oldOwn ? new ListBoxItem() : new object();
        object next = newOwn ? new ListBoxItem() : new object();
        _ = owner.Items.Add("prefix");
        _ = owner.Items.Add(old);
        ItemsLayout.Run(owner);
        var generator = owner.ItemContainerGenerator;
        var before = generator.ContainerFromIndex(1);
        ItemsChangedEventArgs? replacement = null;
        var notifications = 0;
        var mapped = false;
        var expectedSender = false;
        var oldContextPreserved = false;
        generator.ItemsChanged += (sender, e) =>
        {
            notifications++;
            replacement = e;
            expectedSender = ReferenceEquals(sender, generator);
            oldContextPreserved = before is ListBoxItem previous && previous.VisualParent is null &&
                ReferenceEquals(previous.DataContext, oldOwn ? null : old);
            var directlyMapped = next is not DependencyObject owned || ReferenceEquals(generator.ItemFromContainer(owned), next);
            var container = generator.ContainerFromIndex(1);
            mapped = directlyMapped && container is ListBoxItem item &&
                !ReferenceEquals(container, before) &&
                ReferenceEquals(generator.ItemFromContainer(container), next) &&
                (newOwn ? ReferenceEquals(container, next) : ReferenceEquals(item.DataContext, next));
        };

        owner.Items[1] = next;

        if (oldOwn || newOwn)
        {
            await Assert.That(notifications).IsEqualTo(1);
            await Assert.That(mapped && expectedSender).IsTrue();
            await Assert.That(oldContextPreserved).IsTrue();
            await AssertReplacement(replacement, 1);
        }
        else
        {
            await Assert.That(notifications).IsEqualTo(0);
            await Assert.That(ReferenceEquals(generator.ContainerFromIndex(1), before)).IsTrue();
        }
    }

    /// <summary>Replacing an own container that has not been realized does not notify the generator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnrealizedReplacementDoesNotRaiseItemsChanged()
    {
        var owner = new ListBox();
        _ = owner.Items.Add(new ListBoxItem());
        var notifications = 0;
        owner.ItemContainerGenerator.ItemsChanged += (_, _) => notifications++;

        owner.Items[0] = new ListBoxItem();

        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>The replacement position skips unrealized occurrences preceding the replaced container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementPositionCountsOnlyRealizedContainers()
    {
        var owner = new ListBox();
        _ = owner.Items.Add("original");
        var generator = owner.ItemContainerGenerator;
        IItemContainerGenerator direct = generator;
        using (direct.StartAt(new(-1, 0), GeneratorDirection.Forward))
        {
            _ = direct.GenerateNext();
        }

        owner.Items.Insert(0, "unrealized");
        ItemsChangedEventArgs? replacement = null;
        generator.ItemsChanged += (_, e) => replacement = e;
        owner.Items[1] = new ListBoxItem();

        await AssertReplacement(replacement, 0);
    }

    /// <summary>The generator reports container transitions from the realized tab header host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RealizedTabReplacementUsesHeaderContainers()
    {
        var owner = new TabControl();
        _ = owner.Items.Add("prefix");
        _ = owner.Items.Add("old");
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var generator = owner.ItemContainerGenerator;
        var next = new TabItem();
        ItemsChangedEventArgs? replacement = null;
        var mapped = false;
        generator.ItemsChanged += (_, e) =>
        {
            replacement = e;
            mapped = ReferenceEquals(generator.ItemFromContainer(next), next) &&
                ReferenceEquals(generator.ContainerFromIndex(1), next);
        };

        owner.Items[1] = "generated";
        await Assert.That(replacement).IsNull();
        owner.Items[1] = next;

        await Assert.That(mapped).IsTrue();
        await AssertReplacement(replacement, 1);
    }

    /// <summary>A nested exchange can find the first replacement in the generator without a layout or index query.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabReplacementHandlerCanExchangeTheCommittedContainerAgain()
    {
        var owner = new TabControl { SelectedIndex = 0 };
        _ = owner.Items.Add("selected");
        _ = owner.Items.Add("old");
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var generator = owner.ItemContainerGenerator;
        var first = new TabItem { Header = "first" };
        var latest = new TabItem { Header = "latest" };
        var notifications = new List<ItemsChangedEventArgs>();
        generator.ItemsChanged += (_, e) =>
        {
            notifications.Add(e);
            if (!ReferenceEquals(owner.Items[1], first))
            {
                return;
            }

            owner.Items[1] = latest;
        };

        owner.Items[1] = first;

        await Assert.That(notifications.Count).IsEqualTo(NestedReplacementCount);
        await AssertReplacement(notifications[0], 1);
        await AssertReplacement(notifications[1], 1);
        await Assert.That(ReferenceEquals(generator.ItemFromContainer(latest), latest)).IsTrue();
        await Assert.That(owner.SelectedIndex).IsEqualTo(0);
        await Assert.That(owner.SelectedItem).IsEqualTo("selected");
    }

    /// <summary>A grouped leaf replacement is not reported as a replacement by the root generator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupedLeafReplacementDoesNotRaiseRootReplace()
    {
        var source = new ObservableCollection<object> { new ListBoxItem { Tag = "original group" } };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(FrameworkElement.Tag)));
        var owner = new ListBox { ItemsSource = view };
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var notifications = 0;
        owner.ItemContainerGenerator.ItemsChanged += (_, e) =>
        {
            if (e.Action != NotifyCollectionChangedAction.Replace)
            {
                return;
            }

            notifications++;
        };

        source[0] = new ListBoxItem { Tag = "replacement group" };

        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Checks the notification payload observed when native WPF changes a realized container.</summary>
    /// <param name="replacement">The observed event.</param>
    /// <param name="position">The expected realized position.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertReplacement(ItemsChangedEventArgs? replacement, int position)
    {
        var change = await Assert.That(replacement).IsNotNull();
        await Assert.That(change.Action).IsEqualTo(NotifyCollectionChangedAction.Replace);
        await Assert.That(change.Position).IsEqualTo(new(position, 0));
        await Assert.That(change.OldPosition).IsEqualTo(new(-1, 0));
        await Assert.That(change.ItemCount).IsEqualTo(1);
        await Assert.That(change.ItemUICount).IsEqualTo(1);
    }
}
