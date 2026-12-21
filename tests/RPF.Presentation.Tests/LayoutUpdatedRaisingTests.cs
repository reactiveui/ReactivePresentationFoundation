// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that LayoutUpdated is raised, as in WPF, after layout that measured or arranged an element, and not by an update of a settled tree.</summary>
[NotInParallel]
public sealed class LayoutUpdatedRaisingTests
{
    /// <summary>The edge of the laid out element.</summary>
    private const double Size = 50;

    /// <summary>The changed width of the laid out element.</summary>
    private const double ChangedWidth = 30;

    /// <summary>The number of LayoutUpdated events after two trees were laid out.</summary>
    private const int TwoLayouts = 2;

    /// <summary>The number of updates of the settled tree.</summary>
    private const int SettledUpdates = 5;

    /// <summary>Updating the layout of a settled tree raises no LayoutUpdated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdatingASettledTreeRaisesNoLayoutUpdated()
    {
        var root = new Border { Child = new Border() };
        var raised = 0;
        root.LayoutUpdated += (_, _) => raised++;
        LayOut(root);
        var afterFirstLayout = raised;
        for (var index = 0; index < SettledUpdates; index++)
        {
            root.UpdateLayout();
        }

        await Assert.That(afterFirstLayout).IsEqualTo(1);
        await Assert.That(raised).IsEqualTo(afterFirstLayout);
    }

    /// <summary>Layout that measures and arranges again after an invalidation raises LayoutUpdated once more.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutAfterAnInvalidationRaisesLayoutUpdated()
    {
        var child = new Border { Width = Size };
        var root = new Border { Child = child };
        var raised = 0;
        root.LayoutUpdated += (_, _) => raised++;
        LayOut(root);
        root.UpdateLayout();
        var settled = raised;
        child.Width = ChangedWidth;
        root.UpdateLayout();
        var afterChange = raised;
        child.InvalidateArrange();
        root.UpdateLayout();
        await Assert.That(settled).IsEqualTo(1);
        await Assert.That(afterChange).IsEqualTo(settled + 1);
        await Assert.That(raised).IsEqualTo(afterChange + 1);
    }

    /// <summary>An element that subscribes to LayoutUpdated hears layout of any element of its dispatcher, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutOfAnotherTreeRaisesLayoutUpdated()
    {
        var listener = new Border();
        var other = new Border();
        var raised = 0;
        listener.LayoutUpdated += (_, _) => raised++;
        LayOut(listener);
        LayOut(other);
        var afterOther = raised;
        other.InvalidateMeasure();
        other.UpdateLayout();
        await Assert.That(afterOther).IsEqualTo(TwoLayouts);
        await Assert.That(raised).IsEqualTo(afterOther + 1);
    }

    /// <summary>Measures, arranges and updates the layout of a root.</summary>
    /// <param name="root">The root.</param>
    private static void LayOut(UIElement root)
    {
        root.Measure(new(Size, Size));
        root.Arrange(new(0, 0, Size, Size));
        root.UpdateLayout();
    }
}
