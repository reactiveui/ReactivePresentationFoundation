// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies the window host forwards the cursor of the element under the native pointer to the backend.</summary>
[NotInParallel]
public sealed class NativeCursorHostTests
{
    /// <summary>The window extent.</summary>
    private const double Extent = 100;

    /// <summary>The half of the window extent.</summary>
    private const double Half = 50;

    /// <summary>The horizontal position inside the left half.</summary>
    private const float LeftX = 10;

    /// <summary>The horizontal position inside the right half.</summary>
    private const float RightX = 80;

    /// <summary>Moving over elements with different cursors sends each change once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerMotionSendsEachCursorChangeOnce()
    {
        var backend = new ScriptedWindowBackend();
        await using var scope = Show(backend, out var host, out _);
        backend.Move(LeftX);
        host.Pump();
        backend.Move(LeftX + 1);
        host.Pump();
        backend.Move(RightX);
        host.Pump();

        await Assert.That(string.Join(",", backend.Calls)).IsEqualTo("IBeam,Hand");
    }

    /// <summary>The override cursor is sent at once and replaced by the element cursor when it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverrideCursorReachesTheBackend()
    {
        var backend = new ScriptedWindowBackend();
        await using var scope = Show(backend, out var host, out _);
        backend.Move(LeftX);
        host.Pump();
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            backend.Move(LeftX + 1);
            host.Pump();
            Mouse.OverrideCursor = null!;
        }
        finally
        {
            Mouse.OverrideCursor = null!;
        }

        await Assert.That(string.Join(",", backend.Calls)).IsEqualTo("IBeam,Wait,IBeam");
    }

    /// <summary>A cursor loaded from data is sent with its bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomCursorBytesReachTheBackend()
    {
        var backend = new ScriptedWindowBackend();
        await using var scope = Show(backend, out var host, out var window);
        var bytes = new byte[] { 0, 0, 2, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        using var custom = new Cursor(new MemoryStream(bytes));
        ((Grid)window.Content).Children[0].SetValue(FrameworkElement.CursorProperty, custom);
        backend.Move(LeftX);
        host.Pump();

        await Assert.That(backend.CustomLengths.Count).IsEqualTo(1);
        await Assert.That(backend.CustomLengths[0]).IsEqualTo(bytes.Length);
    }

    /// <summary>Shows a window with an I-beam left half and a hand right half over a recording backend.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="host">The host of the window.</param>
    /// <param name="window">The window.</param>
    /// <returns>The scope that closes the window and restores the runtime.</returns>
    private static Scope Show(ScriptedWindowBackend backend, out PlatformWpfWindow host, out Window window)
    {
        var previous = PresentationRuntime.HostFactory;
        var factory = new HostFactory(backend);
        PresentationRuntime.HostFactory = factory;
        var left = new Border { Background = Brushes.White, Cursor = Cursors.IBeam, Width = Half, HorizontalAlignment = HorizontalAlignment.Left };
        var right = new Border { Background = Brushes.White, Cursor = Cursors.Hand, Width = Half, HorizontalAlignment = HorizontalAlignment.Right };
        var root = new Grid();
        _ = root.Children.Add(left);
        _ = root.Children.Add(right);
        window = new Window { Width = Extent, Height = Extent, Content = root };
        window.Show();
        host = factory.Host!;
        return new(window, previous);
    }

    /// <summary>Restores the host factory and closes the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="previous">The previous factory.</param>
    private sealed class Scope(Window window, IPresentationHostFactory? previous) : IAsyncDisposable
    {
        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Creates the window host over the recording backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class HostFactory(ScriptedWindowBackend backend) : IPresentationHostFactory
    {
        /// <summary>Gets the host that was created.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Host = new(window, backend);
    }
}
