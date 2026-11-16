// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.Tests;

/// <summary>Verifies a press on the caption or a resize border of a window with chrome starts a native move or resize.</summary>
[NotInParallel]
public sealed class WindowChromeGestureTests
{
    /// <summary>The height of the caption.</summary>
    private const double CaptionHeight = 20;

    /// <summary>The thickness of the resize border.</summary>
    private const double BorderThickness = 5;

    /// <summary>The horizontal position of a press in the middle of the window.</summary>
    private const float Middle = 50;

    /// <summary>The vertical position of a press on the top border.</summary>
    private const float OnTopBorder = 2;

    /// <summary>The vertical position of a press on the caption.</summary>
    private const float OnCaption = 10;

    /// <summary>The vertical position of a press in the content.</summary>
    private const float InContent = 60;

    /// <summary>A press on the caption starts a native move.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOnTheCaptionStartsAMove()
    {
        var backend = new PlacementWindowBackend();
        backend.Press(Middle, OnCaption);
        Show(new(), backend);
        await Assert.That(backend.Moves).IsEqualTo(1);
        await Assert.That(backend.Resizes.Count).IsEqualTo(0);
    }

    /// <summary>A press on the top border starts a native resize from the top edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOnTheBorderStartsAResize()
    {
        var backend = new PlacementWindowBackend();
        backend.Press(Middle, OnTopBorder);
        Show(new(), backend);
        await Assert.That(backend.Resizes.Count).IsEqualTo(1);
        await Assert.That(backend.Resizes[0]).IsEqualTo(ResizeGripDirection.Top);
    }

    /// <summary>A press on the border of a window that cannot be resized starts nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOnTheBorderOfAFixedWindowStartsNothing()
    {
        var backend = new PlacementWindowBackend();
        backend.Press(Middle, OnTopBorder);
        Show(new() { ResizeMode = ResizeMode.NoResize }, backend);
        await Assert.That(backend.Resizes.Count).IsEqualTo(0);
    }

    /// <summary>A press in the content starts nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressInTheContentStartsNothing()
    {
        var backend = new PlacementWindowBackend();
        backend.Press(Middle, InContent);
        Show(new(), backend);
        await Assert.That(backend.Moves).IsEqualTo(0);
        await Assert.That(backend.Resizes.Count).IsEqualTo(0);
    }

    /// <summary>Shows a window with chrome over a backend.</summary>
    /// <param name="window">The window.</param>
    /// <param name="backend">The backend.</param>
    private static void Show(Window window, PlacementWindowBackend backend)
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        WindowChrome.SetWindowChrome(window, new WindowChrome { CaptionHeight = CaptionHeight, ResizeBorderThickness = new(BorderThickness) });
        try
        {
            window.Show();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Creates the window host over the backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class Factory(PlacementWindowBackend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }
}
