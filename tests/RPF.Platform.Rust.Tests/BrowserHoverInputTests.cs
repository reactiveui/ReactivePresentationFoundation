// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies independent browser pointer routing without button capture.</summary>
[NotInParallel]
public sealed partial class BrowserHoverInputTests
{
    /// <summary>The width of each adjacent browser viewport.</summary>
    private const double ViewWidth = 100;

    /// <summary>The shared browser height.</summary>
    private const double ViewHeight = 80;

    /// <summary>The horizontal offset within a browser.</summary>
    private const double PointerX = 25;

    /// <summary>The first pointer's vertical offset.</summary>
    private const double FirstPointerY = 30;

    /// <summary>The second pointer's vertical offset.</summary>
    private const double SecondPointerY = 35;

    /// <summary>The expected move and leave packet count.</summary>
    private const int MoveAndLeaveCount = 2;

    /// <summary>Motion reaches the hovered view with local coordinates and leaves the previous view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MotionRoutesIndependentViewsAndLeaveTransitions()
    {
        using var first = new WebBrowser();
        using var second = new WebBrowser();
        var firstBackend = new PointerBackend();
        var secondBackend = new PointerBackend();
        first.AttachBackend(firstBackend);
        second.AttachBackend(secondBackend);
        var root = CreateRoot(first, second);
        var dispatcher = new WindowInputDispatcher(root);
        dispatcher.PointerMoved(new(PointerX, FirstPointerY));
        var firstMotion = firstBackend.Inputs[0];
        dispatcher.PointerMoved(new(ViewWidth + PointerX, SecondPointerY));
        var firstLeave = firstBackend.Inputs[1];
        var secondMotion = secondBackend.Inputs[0];
        dispatcher.Deactivate();
        await Assert.That(firstMotion.Action).IsEqualTo(BrowserPointerAction.Moved);
        await Assert.That(firstMotion.Position).IsEqualTo(new(PointerX, FirstPointerY));
        await Assert.That(firstLeave.Action).IsEqualTo(BrowserPointerAction.Leave);
        await Assert.That(secondMotion.Position).IsEqualTo(new(PointerX, SecondPointerY));
        await Assert.That(secondBackend.Inputs[^1].Action).IsEqualTo(BrowserPointerAction.Leave);
        await Assert.That(firstBackend.Inputs.Count).IsEqualTo(MoveAndLeaveCount);
    }

    /// <summary>Hidden and disposed views receive no new pointer motion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MotionRejectsHiddenAndDisposedViews()
    {
        using var first = new WebBrowser();
        using var second = new WebBrowser();
        var firstBackend = new PointerBackend();
        var secondBackend = new PointerBackend();
        first.AttachBackend(firstBackend);
        second.AttachBackend(secondBackend);
        var root = CreateRoot(first, second);
        var dispatcher = new WindowInputDispatcher(root);
        dispatcher.PointerMoved(new(PointerX, FirstPointerY));
        first.Dispose();
        dispatcher.PointerMoved(new(PointerX, FirstPointerY));
        dispatcher.PointerMoved(new(ViewWidth + PointerX, SecondPointerY));
        second.Visibility = Visibility.Hidden;
        dispatcher.PointerMoved(new(ViewWidth + PointerX, SecondPointerY));
        dispatcher.Deactivate();
        await Assert.That(firstBackend.Inputs.Count).IsEqualTo(1);
        await Assert.That(secondBackend.Inputs.Count).IsEqualTo(MoveAndLeaveCount);
        await Assert.That(secondBackend.Inputs[^1].Action).IsEqualTo(BrowserPointerAction.Leave);
    }

    /// <summary>Availability and dispatcher cleanup cancel a captured browser gesture once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenPressedViewCancelsOnce()
    {
        using var first = new WebBrowser();
        using var second = new WebBrowser();
        var backend = new PointerBackend();
        first.AttachBackend(backend);
        var dispatcher = new WindowInputDispatcher(CreateRoot(first, second));
        dispatcher.PointerPressed(new(PointerX, FirstPointerY));
        first.Visibility = Visibility.Hidden;
        dispatcher.PointerReleased(new(PointerX, FirstPointerY));
        dispatcher.PointerMoved(new(PointerX, FirstPointerY));

        await Assert.That(CountAction(backend.Inputs, BrowserPointerAction.Canceled)).IsEqualTo(1);
        await Assert.That(CountAction(backend.Inputs, BrowserPointerAction.Released)).IsEqualTo(0);
        await Assert.That(backend.Inputs[^1].Action).IsEqualTo(BrowserPointerAction.Leave);
    }

    /// <summary>Releasing the primary button retains cancellation of a held secondary button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChordedButtonsRemainCancelableUntilAllAreReleased()
    {
        using var browser = new WebBrowser();
        var backend = new PointerBackend();
        browser.AttachBackend(backend);
        const int SecondaryButton = 2;
        var position = new Point(PointerX, FirstPointerY);
        _ = browser.TrySendBrowserPointer(new(BrowserPointerAction.Pressed, position, 0));
        _ = browser.TrySendBrowserPointer(new(BrowserPointerAction.Pressed, position, 0, SecondaryButton));
        _ = browser.TrySendBrowserPointer(new(BrowserPointerAction.Released, position, 0));
        browser.DispatchPointerCanceled();
        browser.DispatchPointerCanceled();

        await Assert.That(CountAction(backend.Inputs, BrowserPointerAction.Canceled)).IsEqualTo(1);
        await Assert.That(backend.Inputs[^1].Action).IsEqualTo(BrowserPointerAction.Canceled);
    }

    /// <summary>Counts the recorded transitions of one kind without allocating an enumerator.</summary>
    /// <param name="inputs">The recorded pointer packets.</param>
    /// <param name="action">The expected transition.</param>
    /// <returns>The matching packet count.</returns>
    private static int CountAction(List<BrowserPointerEvent> inputs, BrowserPointerAction action)
    {
        var count = 0;
        foreach (var input in inputs)
        {
            if (input.Action == action)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Places two independent views in adjacent viewports.</summary>
    /// <param name="first">The first view.</param>
    /// <param name="second">The second view.</param>
    /// <returns>The arranged visual root.</returns>
    private static Grid CreateRoot(WebBrowser first, WebBrowser second)
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new() { Width = new(ViewWidth) });
        root.ColumnDefinitions.Add(new() { Width = new(ViewWidth) });
        Grid.SetColumn(second, 1);
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        root.Measure(new(ViewWidth * MoveAndLeaveCount, ViewHeight));
        root.Arrange(new(0, 0, ViewWidth * MoveAndLeaveCount, ViewHeight));
        return root;
    }
}
