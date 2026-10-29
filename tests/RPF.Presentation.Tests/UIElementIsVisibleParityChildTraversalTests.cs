// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF visibility walk over declared virtual visual children.</summary>
public sealed class UIElementIsVisibleParityChildTraversalTests
{
    /// <summary>Each child is retrieved immediately before its visibility notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisibilityWalkInterleavesGettersAndNotifications()
    {
        var root = new DeclaredRoot();
        var first = new Border();
        var second = new Border();
        root.Add(first);
        root.Add(second);
        var events = new List<string>();
        root.IsVisibleChanged += (_, _) =>
        {
            if (!root.IsVisible)
            {
                return;
            }

            events.Add("parent");
            root.Trace = events;
        };
        first.IsVisibleChanged += (_, _) => events.Add("first");
        second.IsVisibleChanged += (_, _) =>
        {
            events.Add("second");
            root.Trace = null;
        };

        SetConnected(root, true);
        var firstVisible = first.IsVisible;
        var secondVisible = second.IsVisible;
        var trace = string.Join(",", events);
        SetConnected(root, false);

        await Assert.That(firstVisible).IsTrue();
        await Assert.That(secondVisible).IsTrue();
        await Assert.That(trace).IsEqualTo("parent,get:0,first,get:1,second");
    }

    /// <summary>A later getter failure follows the earlier child notification and stops the walk.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetterFailureStopsAfterEarlierChildNotification()
    {
        var root = new DeclaredRoot();
        var first = new Border();
        var second = new Border();
        root.Add(first);
        root.Add(second);
        SetConnected(root, true);
        var events = new List<string>();
        var expected = new InvalidOperationException("second visual getter");
        root.IsVisibleChanged += (_, _) =>
        {
            if (root.IsVisible)
            {
                return;
            }

            events.Add("parent");
            root.Trace = events;
            root.GetterFailure = expected;
        };
        first.IsVisibleChanged += (_, _) => events.Add("first");
        second.IsVisibleChanged += (_, _) => events.Add("second");

        var failure = CaptureFailure(() => root.Visibility = Visibility.Hidden);
        root.Trace = null;
        root.GetterFailure = null;
        var firstVisible = first.IsVisible;
        var secondVisible = second.IsVisible;
        SetConnected(root, false);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(firstVisible).IsFalse();
        await Assert.That(secondVisible).IsTrue();
        await Assert.That(string.Join(",", events)).IsEqualTo("parent,get:0,first,get:1");
    }

    /// <summary>Sets the existing internal presentation connection without a native window.</summary>
    /// <param name="root">The test root.</param>
    /// <param name="connected">The connection state.</param>
    private static void SetConnected(FrameworkElement root, bool connected)
    {
        var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation connection seam is missing.");
        _ = method.Invoke(root, [connected]);
    }

    /// <summary>Captures the exact exception from a synchronous operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception, or null if the operation completed.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Owns and explicitly declares the visual children as a WPF custom visual must.</summary>
    private sealed class DeclaredRoot : FrameworkElement
    {
        /// <summary>The owner-declared visual children.</summary>
        private readonly List<Visual> _children = [];

        /// <summary>Gets or sets an active getter trace.</summary>
        internal List<string>? Trace { get; set; }

        /// <summary>Gets or sets a failure for the second getter.</summary>
        internal Exception? GetterFailure { get; set; }

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a child and exposes it through the virtual hooks.</summary>
        /// <param name="child">The visual to attach.</param>
        internal void Add(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index)
        {
            Trace?.Add($"get:{index}");
            if (index == 1 && GetterFailure is { } failure)
            {
                throw failure;
            }

            return _children[index];
        }
    }
}
