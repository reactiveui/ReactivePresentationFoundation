// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies failed item container updates preserve committed visuals.</summary>
public sealed class ItemContainerFailureTests
{
    /// <summary>The available measure size.</summary>
    private const double AvailableSize = 100;

    /// <summary>The number of visuals committed by each successful scenario.</summary>
    private const int SingleVisualCount = 1;

    /// <summary>The number of visually distinct data items in the equality scenario.</summary>
    private const int DistinctVisualCount = 2;

    /// <summary>The common value used by equal data item instances.</summary>
    private const string EqualItemValue = "equal item";

    /// <summary>The marker that selects a throwing template factory path.</summary>
    private const string ThrowingItemValue = "throw";

    /// <summary>Verifies a duplicate own container fails while the committed visual remains attached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateDuplicateOwnContainerPreservesCommittedVisual()
    {
        var items = new ItemsControl { OverridesDefaultStyle = true };
        var container = new Border();
        _ = items.Items.Add(container);
        items.Measure(new(AvailableSize, AvailableSize));
        var host = items.VisualChildren[0];

        await Assert.That(() => items.Items.Add(container)).Throws<InvalidOperationException>();
        items.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(container.VisualParent).IsSameReferenceAs(host);
        await Assert.That(host.VisualChildren.Count).IsEqualTo(SingleVisualCount);
        await Assert.That(host.VisualChildren[0]).IsSameReferenceAs(container);
    }

    /// <summary>Verifies a parented incoming item leaves the prior host intact and can be removed before retry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateParentedIncomingContainerPreservesCommittedVisualAndCanRetry()
    {
        var items = new ItemsControl { OverridesDefaultStyle = true };
        var committedContainer = new Border();
        _ = items.Items.Add(committedContainer);
        items.Measure(new(AvailableSize, AvailableSize));
        var host = items.VisualChildren[0];
        var externalHost = new StackPanel();
        var incomingContainer = new Border();
        _ = externalHost.Children.Add(incomingContainer);

        await Assert.That(() => items.Items.Add(incomingContainer)).Throws<InvalidOperationException>();
        items.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(committedContainer.VisualParent).IsSameReferenceAs(host);
        await Assert.That(host.VisualChildren.Count).IsEqualTo(SingleVisualCount);
        await Assert.That(host.VisualChildren[0]).IsSameReferenceAs(committedContainer);
        await Assert.That(incomingContainer.VisualParent).IsSameReferenceAs(externalHost);

        externalHost.Children.Remove(incomingContainer);
        _ = items.Items.Add(incomingContainer);
        items.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(host.VisualChildren.Count).IsEqualTo(DistinctVisualCount);
        await Assert.That(host.VisualChildren[0]).IsSameReferenceAs(committedContainer);
        await Assert.That(host.VisualChildren[1]).IsSameReferenceAs(incomingContainer);
        await Assert.That(incomingContainer.Parent).IsSameReferenceAs(items);
    }

    /// <summary>Verifies a throwing item factory preserves the old visual and a later update succeeds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateThrowingTemplateFactoryPreservesCommittedVisualAndCanRetry()
    {
        var items = new ItemsControl
        {
            OverridesDefaultStyle = true,
            ItemTemplate = new DataTemplate
            {
                Factory = static item => item is string value && value == ThrowingItemValue
                    ? throw new InvalidOperationException("The selected item cannot be presented.")
                    : new Border()
            }
        };
        var validItem = new object();
        _ = items.Items.Add(validItem);
        items.Measure(new(AvailableSize, AvailableSize));
        var host = items.VisualChildren[0];
        var committedContainer = host.VisualChildren[0];

        _ = items.Items.Add(ThrowingItemValue);

        await Assert.That(() => items.Measure(new(AvailableSize, AvailableSize))).Throws<InvalidOperationException>();
        await Assert.That(host.VisualChildren.Count).IsEqualTo(SingleVisualCount);
        await Assert.That(host.VisualChildren[0]).IsSameReferenceAs(committedContainer);

        items.Items.Remove(ThrowingItemValue);
        items.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(host.VisualChildren.Count).IsEqualTo(SingleVisualCount);
        await Assert.That(host.VisualChildren[0]).IsSameReferenceAs(committedContainer);
    }

    /// <summary>Verifies equal but distinct data objects retain separate item containers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateEqualDistinctItemsCreatesSeparateRetainedContainers()
    {
        var items = new ItemsControl
        {
            OverridesDefaultStyle = true,
            ItemTemplate = new DataTemplate { Factory = static _ => new Border() }
        };
        var firstItem = new EqualItem(EqualItemValue);
        var secondItem = new EqualItem(EqualItemValue);
        _ = items.Items.Add(firstItem);
        _ = items.Items.Add(secondItem);

        items.Measure(new(AvailableSize, AvailableSize));

        var host = items.VisualChildren[0];
        var firstContainer = (ContentPresenter)host.VisualChildren[0];
        var secondContainer = (ContentPresenter)host.VisualChildren[1];
        await Assert.That(host.VisualChildren.Count).IsEqualTo(DistinctVisualCount);
        await Assert.That(firstContainer).IsNotSameReferenceAs(secondContainer);
        await Assert.That(firstContainer.DataContext).IsSameReferenceAs(firstItem);
        await Assert.That(secondContainer.DataContext).IsSameReferenceAs(secondItem);
    }

    /// <summary>Represents data items whose value equality does not imply item identity.</summary>
    /// <param name="Value">The shared value of equal item instances.</param>
    private sealed record EqualItem(string Value);
}
