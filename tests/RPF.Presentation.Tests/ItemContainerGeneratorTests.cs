// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public item container generator of an items control.</summary>
public sealed class ItemContainerGeneratorTests
{
    /// <summary>The number of items used.</summary>
    private const int ItemCount = 3;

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
}
