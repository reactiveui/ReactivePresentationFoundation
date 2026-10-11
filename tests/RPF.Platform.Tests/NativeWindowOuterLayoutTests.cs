// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks native outer dimensions and client layout independently.</summary>
[NotInParallel]
public sealed class NativeWindowOuterLayoutTests
{
    /// <summary>Publishes outer dimensions while arranging the smaller client area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OuterDimensionsDoNotEnlargeClientLayout()
    {
        const double outerWidth = 400;
        const double outerHeight = 300;
        const double clientWidth = 384;
        const double clientHeight = 261;
        var previous = PresentationRuntime.HostFactory;
        using var host = new LayoutHost { Bounds = new(0, 0, outerWidth, outerHeight) };
        PresentationRuntime.HostFactory = new Factory(host);
        var child = new Border();
        var window = new Window { Content = child };
        try
        {
            window.Show();
            window.SetClientSize(new(clientWidth, clientHeight));
            await Assert.That(window.Width).IsEqualTo(outerWidth);
            await Assert.That(window.Height).IsEqualTo(outerHeight);
            await Assert.That(window.RenderSize).IsEqualTo(new(clientWidth, clientHeight));
            await Assert.That(child.RenderSize).IsEqualTo(new(clientWidth, clientHeight));
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>A nested native resize retains the latest client and outer dimensions together.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantResizeUsesLatestNativePair()
    {
        const double outerWidth = 400;
        const double firstOuterHeight = 300;
        const double nextOuterHeight = 280;
        const double clientWidth = 384;
        const double firstClientHeight = 261;
        const double nextClientHeight = 241;
        var previous = PresentationRuntime.HostFactory;
        using var host = new LayoutHost { Bounds = new(0, 0, outerWidth, firstOuterHeight) };
        PresentationRuntime.HostFactory = new Factory(host);
        var window = new Window { Content = new Border() };
        var changed = false;
        try
        {
            window.Show();
            window.SizeChanged += (_, _) =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                host.Bounds = new(0, 0, outerWidth, nextOuterHeight);
                window.SetClientSize(new(clientWidth, nextClientHeight));
            };

            window.SetClientSize(new(clientWidth, firstClientHeight));
            await Assert.That(changed).IsTrue();
            await Assert.That(window.Height).IsEqualTo(nextOuterHeight);
            await Assert.That(window.RenderSize).IsEqualTo(new(clientWidth, nextClientHeight));
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Creates the host used by the test.</summary>
    /// <param name="host">The host instance.</param>
    private sealed class Factory(LayoutHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Supplies normal outer bounds without creating a native surface.</summary>
    private sealed class LayoutHost : IWindowHost, IWindowPlacementHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the reported outer bounds.</summary>
        internal Rect Bounds { get; set; }

        /// <inheritdoc />
        public bool TryGetNativeBounds(out Rect bounds)
        {
            bounds = Bounds;
            return true;
        }

        /// <inheritdoc />
        public void SetNativePosition(double left, double top)
        {
        }

        /// <inheritdoc />
        public bool TryGetWorkArea(out Rect workArea)
        {
            workArea = Rect.Empty;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetPointerWorkArea(out Rect workArea) => TryGetWorkArea(out workArea);

        /// <inheritdoc />
        public void RequestNativeClientSize(double width, double height)
        {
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
