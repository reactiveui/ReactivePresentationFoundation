// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies container cleanup continues when lifecycle callbacks fail.</summary>
public sealed class ItemContainerCleanupTests
{
    /// <summary>The available measure size.</summary>
    private const double AvailableSize = 100;

    /// <summary>The number of generated containers used in reset cleanup.</summary>
    private const int ResetContainerCount = 2;

    /// <summary>The number of generated containers staged before preparation fails.</summary>
    private const int PreparedContainerCount = 3;

    /// <summary>The number of containers realized by the layout that follows the failed update once the failing item is removed.</summary>
    private const int RetriedContainerCount = 2;

    /// <summary>The clear callback call that throws during rollback.</summary>
    private const int FirstClearCall = 1;

    /// <summary>The first item represented by a generated container.</summary>
    private const string FirstItem = "first item";

    /// <summary>The second item represented by a generated container.</summary>
    private const string SecondItem = "second item";

    /// <summary>The item whose template factory throws.</summary>
    private const string FailingTemplateItem = "failing template item";

    /// <summary>The marker used to identify disconnected generated data contexts.</summary>
    private const string DisconnectedItemMarker = "{DisconnectedItem}";

    /// <summary>The error raised by a failing clear hook.</summary>
    private const string ClearFailureMessage = "The clear hook failed.";

    /// <summary>The error raised while generating template content.</summary>
    private const string PreparationFailureMessage = "The item template failed.";

    /// <summary>Verifies removal detaches a container and releases its context when clearing throws.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemovalDetachesContainerAndReleasesContextWhenClearThrows()
    {
        var items = CreateProbe();
        _ = items.Items.Add(FirstItem);
        items.Measure(new(AvailableSize, AvailableSize));
        var host = items.VisualChildren[0];
        var container = (FrameworkElement)host.VisualChildren[0];
        items.ThrowOnEveryClear = true;

        var exception = await Assert.That(() => items.Items.Remove(FirstItem)).Throws<InvalidOperationException>();

        await Assert.That(exception!.Message).IsEqualTo(ClearFailureMessage);
        await Assert.That(container.VisualParent).IsNull();
        await Assert.That(container.DataContext?.ToString()).IsEqualTo(DisconnectedItemMarker);
        await Assert.That(items.Items.Count).IsEqualTo(0);
    }

    /// <summary>Verifies reset detaches and disconnects every removed container after a clear failure.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ResetContinuesCleanupAndPropagatesFirstClearFailure()
    {
        var items = CreateProbe();
        _ = items.Items.Add(FirstItem);
        _ = items.Items.Add(SecondItem);
        items.Measure(new(AvailableSize, AvailableSize));
        var host = items.VisualChildren[0];
        var containers = new List<FrameworkElement>();
        foreach (var visual in host.VisualChildren)
        {
            containers.Add((FrameworkElement)visual);
        }

        items.ThrowOnEveryClear = true;

        var exception = await Assert.That(() => items.Items.Clear()).Throws<InvalidOperationException>();

        await Assert.That(exception!.Message).IsEqualTo(ClearFailureMessage);
        await Assert.That(items.ClearCallCount).IsEqualTo(ResetContainerCount);
        await Assert.That(items.Items.Count).IsEqualTo(0);
        foreach (var container in containers)
        {
            await Assert.That(container.VisualParent).IsNull();
            await Assert.That(container.DataContext?.ToString()).IsEqualTo(DisconnectedItemMarker);
        }
    }

    /// <summary>Verifies rollback cleans all staged contexts and preserves the preparation failure.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PreparationFailureRollsBackAllStagedContainersWhenClearThrows()
    {
        var items = new ItemsControlProbe
        {
            ItemTemplate = new DataTemplate
            {
                Factory = static item => item is string value && value == FailingTemplateItem
                    ? throw new InvalidOperationException(PreparationFailureMessage)
                    : new Border()
            },
            ThrowOnClearCall = FirstClearCall
        };
        _ = items.Items.Add(FirstItem);
        _ = items.Items.Add(SecondItem);
        _ = items.Items.Add(FailingTemplateItem);

        var exception = await Assert.That(() => items.Measure(new(AvailableSize, AvailableSize))).Throws<InvalidOperationException>();

        await Assert.That(exception!.Message).IsEqualTo(PreparationFailureMessage);
        await Assert.That(items.ClearCallCount).IsEqualTo(PreparedContainerCount);
        await Assert.That(items.PreparedContainers.Count).IsEqualTo(PreparedContainerCount);
        await Assert.That(items.VisualChildren[0].VisualChildren).IsEmpty();
        foreach (var preparedContainer in items.PreparedContainers)
        {
            var container = (FrameworkElement)preparedContainer;
            await Assert.That(container.DataContext?.ToString()).IsEqualTo(DisconnectedItemMarker);
        }

        // The layout of the failed update stays queued, as in WPF, and succeeds once the failing item is gone.
        items.Items.Remove(FailingTemplateItem);
        items.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(items.VisualChildren[0].VisualChildren.Count).IsEqualTo(RetriedContainerCount);
    }

    /// <summary>Creates a probe with a template that produces one visual for each data item.</summary>
    /// <returns>The configured control probe.</returns>
    private static ItemsControlProbe CreateProbe() => new()
    {
        ItemTemplate = new DataTemplate { Factory = static _ => new Border() }
    };

    /// <summary>Records generated containers and can fail selected clear callbacks.</summary>
    private sealed class ItemsControlProbe : ItemsControl
    {
        /// <summary>The error raised by a later failing clear hook.</summary>
        private const string LaterClearFailureMessage = "A later clear hook failed.";

        /// <summary>Stores containers observed by preparation callbacks.</summary>
        private readonly List<DependencyObject> _preparedContainers = [];

        /// <summary>Gets the containers observed by preparation callbacks.</summary>
        public List<DependencyObject> PreparedContainers => _preparedContainers;

        /// <summary>Gets or sets whether every clear callback throws before base cleanup.</summary>
        public bool ThrowOnEveryClear { get; set; }

        /// <summary>Gets or sets the clear callback call that throws.</summary>
        public int ThrowOnClearCall { get; set; }

        /// <summary>Gets the number of clear callbacks received.</summary>
        public int ClearCallCount { get; private set; }

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            _preparedContainers.Add(element);
            base.PrepareContainerForItemOverride(element, item);
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            ClearCallCount++;
            if (ThrowOnEveryClear || ClearCallCount == ThrowOnClearCall)
            {
                var message = ClearCallCount == FirstClearCall ? ClearFailureMessage : LaterClearFailureMessage;
                throw new InvalidOperationException(message);
            }

            base.ClearContainerForItemOverride(element, item);
        }
    }
}
