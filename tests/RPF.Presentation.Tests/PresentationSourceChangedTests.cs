// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the <c>SourceChanged</c> event of the presentation source is raised for the elements under a source that changes.</summary>
[NotInParallel]
public sealed class PresentationSourceChangedTests
{
    /// <summary>The extent of the window.</summary>
    private const double WindowExtent = 200;

    /// <summary>The number of notifications a window that is shown and closed gives.</summary>
    private const int ShownAndClosed = 2;

    /// <summary>Verifies an element under a window gets the event when the window is shown and when it is closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowingAndClosingTheWindowRaisesTheEvent()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var leaf = new Border();
            var root = new Border { Child = leaf };
            var log = new List<(PresentationSource? Old, PresentationSource? New, object? Element)>();
            PresentationSource.AddSourceChangedHandler(leaf, (_, e) => log.Add((e.OldSource, e.NewSource, e.Element)));
            var window = new Window { Content = root, Width = WindowExtent, Height = WindowExtent };
            var before = log.Count;
            window.Show();
            var source = PresentationSource.FromVisual(window);
            var shown = log.ToArray();
            window.Close();
            return (before, shown, source, closed: log.ToArray());
        });

        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.source).IsNotNull();
        await Assert.That(result.shown.Length).IsEqualTo(1);
        await Assert.That(result.shown[0].Old).IsNull();
        await Assert.That(result.shown[0].New).IsSameReferenceAs(result.source);
        await Assert.That(result.closed.Length).IsEqualTo(ShownAndClosed);
        await Assert.That(result.closed[1].Old).IsSameReferenceAs(result.source);
        await Assert.That(result.closed[1].New).IsNull();
    }

    /// <summary>Verifies attaching and detaching a subtree raises the event for the element that holds the handler, with the root of the subtree as the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovingASubtreeRaisesTheEventForItsDescendants()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var host = new Border();
            var window = new Window { Content = host, Width = WindowExtent, Height = WindowExtent };
            window.Show();
            var leaf = new Border();
            var subtree = new Border { Child = leaf };
            var log = new List<(PresentationSource? Old, PresentationSource? New, object? Element, object? OldParent, object? Sender)>();
            PresentationSource.AddSourceChangedHandler(leaf, (s, e) => log.Add((e.OldSource, e.NewSource, e.Element, e.OldParent, s)));
            host.Child = subtree;
            var attached = log.ToArray();
            host.Child = null;
            var detached = log.ToArray();
            var source = PresentationSource.FromVisual(window);
            window.Close();
            return (attached, detached, source, subtree, host, leaf);
        });

        await Assert.That(result.attached.Length).IsEqualTo(1);
        await Assert.That(result.attached[0].Old).IsNull();
        await Assert.That(result.attached[0].New).IsSameReferenceAs(result.source);
        await Assert.That(result.attached[0].Element).IsSameReferenceAs(result.subtree);
        await Assert.That(result.attached[0].Sender).IsSameReferenceAs(result.leaf);
        await Assert.That(result.detached.Length).IsEqualTo(ShownAndClosed);
        await Assert.That(result.detached[1].Old).IsSameReferenceAs(result.source);
        await Assert.That(result.detached[1].New).IsNull();
        await Assert.That(result.detached[1].Element).IsSameReferenceAs(result.subtree);
        await Assert.That(result.detached[1].OldParent).IsSameReferenceAs(result.host);
    }

    /// <summary>Verifies a removed handler is not called and that changes of the tree outside any source raise nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedHandlersAndUnpresentedTreesRaiseNothing()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var leaf = new Border();
            var root = new Border();
            var calls = 0;
            SourceChangedEventHandler handler = (_, _) => calls++;
            PresentationSource.AddSourceChangedHandler(leaf, handler);
            root.Child = leaf;
            root.Child = null;
            var unpresented = calls;
            PresentationSource.RemoveSourceChangedHandler(leaf, handler);
            root.Child = leaf;
            var window = new Window { Content = root, Width = WindowExtent, Height = WindowExtent };
            window.Show();
            window.Close();
            return (unpresented, calls);
        });

        await Assert.That(result.unpresented).IsEqualTo(0);
        await Assert.That(result.calls).IsEqualTo(0);
    }
}
