// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that a native client surface bounds its window's content layout.</summary>
[NotInParallel]
public sealed class NativeWindowClientLayoutTests
{
    /// <summary>An outer-window minimum must not enlarge the content beyond a smaller client area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClientLayoutUsesClientHeightBelowOuterMinimum()
    {
        const double outerMinimum = 600;
        const double clientWidth = 400;
        const double clientHeight = 560;
        const double padding = 20;
        const int verticalSides = 2;
        var child = new Border();
        var container = new Border { Padding = new(padding), Child = child };
        var window = new Window { Visibility = Visibility.Visible, MinHeight = outerMinimum, Content = container };

        window.SetClientSize(new(clientWidth, clientHeight));

        await Assert.That(window.MinHeight).IsEqualTo(outerMinimum);
        await Assert.That(window.RenderSize.Height).IsEqualTo(clientHeight);
        await Assert.That(container.RenderSize.Height).IsEqualTo(clientHeight);
        await Assert.That(child.RenderSize.Height).IsEqualTo(clientHeight - (padding * verticalSides));

        const double largerHeight = 650;
        window.SetClientSize(new(clientWidth, largerHeight));
        await Assert.That(window.RenderSize.Height).IsEqualTo(largerHeight);
        await Assert.That(child.RenderSize.Height).IsEqualTo(largerHeight - (padding * verticalSides));
    }

    /// <summary>A client resize requested from a layout callback is applied after the current pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantClientResizeUsesLatestSize()
    {
        const double width = 400;
        const double firstHeight = 560;
        const double latestHeight = 520;
        const double outerMinimum = 600;
        var window = new Window { Visibility = Visibility.Visible, MinHeight = outerMinimum, Content = new Border() };
        var changed = false;
        window.SizeChanged += (_, _) =>
        {
            if (changed)
            {
                return;
            }

            changed = true;
            window.SetClientSize(new(width, latestHeight));
        };

        window.SetClientSize(new(width, firstHeight));

        await Assert.That(changed).IsTrue();
        await Assert.That(window.RenderSize.Height).IsEqualTo(latestHeight);
        await Assert.That(window.MinHeight).IsEqualTo(outerMinimum);
    }

    /// <summary>An invalid native size is rejected without changing the last client layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidClientSizeDoesNotReplaceAcceptedLayout()
    {
        const double width = 400;
        const double height = 560;
        var window = new Window { Visibility = Visibility.Visible, Content = new Border() };
        window.SetClientSize(new(width, height));
        ArgumentOutOfRangeException? failure = null;
        try
        {
            window.SetClientSize(Size.Empty);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            failure = exception;
        }

        window.UpdateLayout();
        await Assert.That(failure).IsNotNull();
        await Assert.That(window.RenderSize.Height).IsEqualTo(height);
    }

    /// <summary>Automatic dimensions do not discard an already accepted native client size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticDimensionsRetainClientLayoutBounds()
    {
        const double width = 400;
        const double height = 560;
        const double largerSlot = 700;
        var window = new Window { Visibility = Visibility.Visible, Content = new Border() };
        window.SetClientSize(new(width, height));
        window.Width = double.NaN;
        window.Height = double.NaN;
        window.Measure(new(width, largerSlot));
        window.Arrange(new(0, 0, width, largerSlot));

        await Assert.That(window.RenderSize.Height).IsEqualTo(height);
    }

    /// <summary>A resize during the first measure is applied after the initial show layout completes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResizeDuringInitialShowUsesLatestClientSize()
    {
        const double width = 400;
        const double latestHeight = 520;
        const double initialHeight = 560;
        var previous = PresentationRuntime.HostFactory;
        using var host = new LayoutHost();
        PresentationRuntime.HostFactory = new LayoutHostFactory(host);
        var child = new CallbackBorder();
        var window = new Window { Width = width, Height = initialHeight, Content = child };
        child.OnMeasure = () => window.SetClientSize(new(width, latestHeight));
        try
        {
            window.Show();
            await Assert.That(window.RenderSize.Height).IsEqualTo(latestHeight);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Only application dimension changes request a native resize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationResizeIsDistinctFromClientGeometry()
    {
        const double initialWidth = 400;
        const double initialHeight = 600;
        const double clientWidth = 384;
        const double clientHeight = 561;
        const double requestedWidth = 500;
        const int twoRequests = 2;
        var previous = PresentationRuntime.HostFactory;
        using var host = new LayoutHost();
        var factory = new LayoutHostFactory(host);
        PresentationRuntime.HostFactory = factory;
        var window = new Window { Width = initialWidth, Height = initialHeight, Content = new Border() };
        try
        {
            window.Show();
            window.SetClientSize(new(clientWidth, clientHeight));
            await Assert.That(factory.Host.Requests.Count).IsEqualTo(0);

            window.Height = initialWidth;
            await Assert.That(factory.Host.Requests.Count).IsEqualTo(1);
            await Assert.That(double.IsNaN(factory.Host.Requests[0].Width)).IsTrue();
            await Assert.That(factory.Host.Requests[0].Height).IsEqualTo(initialWidth);

            window.Width = requestedWidth;
            await Assert.That(factory.Host.Requests.Count).IsEqualTo(twoRequests);
            await Assert.That(factory.Host.Requests[1].Width).IsEqualTo(requestedWidth);
            await Assert.That(double.IsNaN(factory.Host.Requests[1].Height)).IsTrue();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>A failed client layout is retried when the same native size is sampled again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedClientLayoutCanRetryTheSameSize()
    {
        const double width = 400;
        const double initialHeight = 560;
        const double nextHeight = 520;
        var child = new CallbackBorder();
        var window = new Window { Visibility = Visibility.Visible, Content = child };
        window.SetClientSize(new(width, initialHeight));
        child.OnMeasure = static () => throw new InvalidOperationException("test layout failure");
        Exception? failure = null;
        try
        {
            _ = PlatformWpfWindow.ApplyClientSize(window, new(width, nextHeight));
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var retried = PlatformWpfWindow.ApplyClientSize(window, new(width, nextHeight));
        await Assert.That(failure).IsNotNull();
        await Assert.That(retried).IsTrue();
        await Assert.That(window.RenderSize.Height).IsEqualTo(nextHeight);
    }

    /// <summary>Runs a one-shot action during measurement.</summary>
    private sealed class CallbackBorder : Border
    {
        /// <summary>Gets or sets the next measurement callback.</summary>
        internal Action? OnMeasure { get; set; }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size constraint)
        {
            var callback = OnMeasure;
            OnMeasure = null;
            callback?.Invoke();
            return base.MeasureOverride(constraint);
        }
    }

    /// <summary>Creates a host without a desktop window.</summary>
    /// <param name="host">The externally owned host.</param>
    private sealed class LayoutHostFactory(LayoutHost host) : IPresentationHostFactory
    {
        /// <summary>Gets the host used by this test.</summary>
        internal LayoutHost Host { get; } = host;

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Host;
    }

    /// <summary>Provides the minimal lifetime needed by an initial-show layout test.</summary>
    private sealed class LayoutHost : IWindowHost, IWindowResizeHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets the application size requests sent to the host.</summary>
        internal List<(double Width, double Height)> Requests { get; } = [];

        /// <inheritdoc />
        public void RequestSize(double width, double height) => Requests.Add((width, height));

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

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
    }
}
