// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the cursor a query routes to the native window: override cursor, forced cursor, element cursor and default.</summary>
[NotInParallel]
public sealed class CursorRoutingTests
{
    /// <summary>The extent of the test elements.</summary>
    private const double Extent = 40;

    /// <summary>The extent of the test window.</summary>
    private const double WindowExtent = 80;

    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>Verifies an element without any cursor shows the arrow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementWithoutCursorShowsArrow()
    {
        var shown = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent };
            return Move(child, host);
        });
        await Assert.That(shown).IsEqualTo(CursorType.Arrow);
    }

    /// <summary>Verifies the cursor property of the element under the pointer is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementCursorIsShown()
    {
        var shown = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent, Cursor = Cursors.IBeam };
            return Move(child, host);
        });
        await Assert.That(shown).IsEqualTo(CursorType.IBeam);
    }

    /// <summary>Verifies the cursor of a parent applies when the child has none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentCursorAppliesWhenChildHasNone()
    {
        var shown = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent };
            var parent = new Border { Cursor = Cursors.Wait, Child = child };
            return Move(child, host, parent);
        });
        await Assert.That(shown).IsEqualTo(CursorType.Wait);
    }

    /// <summary>Verifies the cursor of the child wins over the cursor of its parent unless the parent forces its cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildCursorWinsUnlessParentForcesItsCursor()
    {
        var result = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent, Cursor = Cursors.IBeam };
            var parent = new Border { Cursor = Cursors.Hand, Child = child };
            var plain = Move(child, host, parent);
            parent.ForceCursor = true;
            child.DispatchPointerMoved(new(1, 1));
            return (plain, forced: host.Last);
        });
        await Assert.That(result.plain).IsEqualTo(CursorType.IBeam);
        await Assert.That(result.forced).IsEqualTo(CursorType.Hand);
    }

    /// <summary>Verifies the override cursor wins over element cursors and gives way when it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverrideCursorWinsOverElementCursors()
    {
        var result = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent, Cursor = Cursors.IBeam, ForceCursor = true };
            _ = Move(child, host);
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                var overridden = host.Last;
                child.DispatchPointerMoved(new(1, 1));
                var afterMove = host.Last;
                Mouse.OverrideCursor = null!;
                return (overridden, afterMove, cleared: host.Last);
            }
            finally
            {
                Mouse.OverrideCursor = null!;
            }
        });
        await Assert.That(result.overridden).IsEqualTo(CursorType.Wait);
        await Assert.That(result.afterMove).IsEqualTo(CursorType.Wait);
        await Assert.That(result.cleared).IsEqualTo(CursorType.IBeam);
    }

    /// <summary>Verifies a cursor change of the element under the pointer is shown at once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorChangeUnderThePointerIsShownAtOnce()
    {
        var result = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent };
            var first = Move(child, host);
            child.Cursor = Cursors.Hand;
            return (first, second: host.Last);
        });
        await Assert.That(result.first).IsEqualTo(CursorType.Arrow);
        await Assert.That(result.second).IsEqualTo(CursorType.Hand);
    }

    /// <summary>Verifies a handler of a child decides the cursor over the cursor property of its parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryCursorHandlerDecidesTheCursor()
    {
        var shown = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent };
            var parent = new Border { Cursor = Cursors.Hand, Child = child };
            child.QueryCursor += static (_, e) =>
            {
                e.Cursor = Cursors.Cross;
                e.Handled = true;
            };
            return Move(child, host, parent);
        });
        await Assert.That(shown).IsEqualTo(CursorType.Cross);
    }

    /// <summary>Verifies requesting no cursor hides the pointer, as the null cursor does in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullCursorHidesThePointer()
    {
        var shown = await OnUiThread(static host =>
        {
            var child = new Border { Width = Extent, Height = Extent };
            _ = Move(child, host);
            _ = Mouse.SetCursor(null!);
            return host.Last;
        });
        await Assert.That(shown).IsEqualTo(CursorType.None);
    }

    /// <summary>Verifies a splitter shows the resize cursor of its axis and a text box shows the text cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplitterAndTextBoxHaveTheirDefaultCursors()
    {
        var result = await OnUiThread(static host =>
        {
            var splitter = new GridSplitter { ResizeDirection = GridResizeDirection.Rows, Width = Extent, Height = Extent };
            var rows = Move(splitter, host);
            splitter.ResizeDirection = GridResizeDirection.Columns;
            var columns = splitter.Cursor;
            return (rows, columns, text: Query(new TextBox()), password: Query(new PasswordBox()));
        });
        await Assert.That(result.rows).IsEqualTo(CursorType.SizeNS);
        await Assert.That(result.columns).IsEqualTo(Cursors.SizeWE);
        await Assert.That(result.text).IsEqualTo(Cursors.IBeam);
        await Assert.That(result.password).IsEqualTo(Cursors.IBeam);
    }

    /// <summary>Asks an element for its cursor without showing a window.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cursor the element answers with.</returns>
    private static Cursor Query(UIElement element)
    {
        var query = new QueryCursorEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.QueryCursorEvent, Cursor = Cursors.Arrow };
        element.RaiseEvent(query);
        return query.Cursor;
    }

    /// <summary>Shows an element in a window and moves the pointer over it.</summary>
    /// <param name="element">The element the pointer moves over.</param>
    /// <param name="host">The host that records the cursor.</param>
    /// <param name="root">The root of the window content, or null to use the element.</param>
    /// <returns>The cursor kind that the window shows.</returns>
    private static CursorType Move(UIElement element, CursorHost host, UIElement? root = null)
    {
        var window = new Window { Width = WindowExtent, Height = WindowExtent, Content = root ?? element };
        window.Show();
        element.DispatchPointerMoved(new(1, 1));
        return host.Last;
    }

    /// <summary>Runs a scenario on an isolated dispatcher with a host that records cursors.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    private static async Task<T> OnUiThread<T>(Func<CursorHost, T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication field is missing.");
        var previousApplication = applicationField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                applicationField.SetValue(null, null);
                using var host = new CursorHost();
                PresentationRuntime.HostFactory = new CursorHostFactory(host);
                completion.SetResult(scenario(host));
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            applicationField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Creates the one host of a scenario.</summary>
    /// <param name="host">The host every window of the scenario uses.</param>
    private sealed class CursorHostFactory(CursorHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Records the cursor that the framework shows over the window.</summary>
    private sealed class CursorHost : IWindowHost, ICursorWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets the kind of the cursor shown last.</summary>
        internal CursorType Last { get; private set; } = CursorType.Arrow;

        /// <inheritdoc />
        public bool SetCursor(CursorType type, byte[]? customCursor)
        {
            Last = type;
            return true;
        }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}
