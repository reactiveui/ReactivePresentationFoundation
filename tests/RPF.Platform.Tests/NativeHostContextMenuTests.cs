// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wpf.Skia;

namespace RPF.Platform.Tests;

/// <summary>Checks that the context menu of an element opens when the right button is released over it.</summary>
[NotInParallel]
public sealed class NativeHostContextMenuTests
{
    /// <summary>The window extent.</summary>
    private const double Extent = 80;

    /// <summary>The position of the pointer inside the window.</summary>
    private const double Position = 12;

    /// <summary>Releasing the right button raises the opening on the element under the mouse and opens its menu; closing raises the closing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RightReleaseOpensTheMenuOfTheElementUnderTheMouse()
    {
        var log = new List<string>();
        var menu = new ContextMenu();
        var openAfterPress = true;
        var openAfterRelease = false;
        var closed = false;
        Run(
            () => new Border { Background = Brushes.White, ContextMenu = menu },
            (input, content) =>
            {
                content.ContextMenuOpening += (_, e) => log.Add($"opening {e.CursorLeft} {e.CursorTop}");
                content.ContextMenuClosing += (_, _) => log.Add("closing");
                input.PointerPressed(new(Position, Position), MouseButton.Right);
                openAfterPress = menu.IsOpen;
                input.PointerReleased(new(Position, Position), MouseButton.Right);
                openAfterRelease = menu.IsOpen;
                menu.IsOpen = false;
                closed = !menu.IsOpen;
            });

        await Assert.That(openAfterPress).IsFalse();
        await Assert.That(openAfterRelease).IsTrue();
        await Assert.That(closed).IsTrue();
        await Assert.That(log).IsEquivalentTo([$"opening {Position} {Position}", "closing"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A left click and a right release that an element handles open no menu.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyAnUnhandledRightReleaseOpensAMenu()
    {
        var openings = 0;
        var menu = new ContextMenu();
        var open = true;
        Run(
            () => new Border { Background = Brushes.White, ContextMenu = menu },
            (input, content) =>
            {
                content.ContextMenuOpening += (_, _) => openings++;
                input.PointerPressed(new(Position, Position), MouseButton.Left);
                input.PointerReleased(new(Position, Position), MouseButton.Left);
                content.PreviewMouseRightButtonUp += static (_, e) => e.Handled = true;
                input.PointerPressed(new(Position, Position), MouseButton.Right);
                input.PointerReleased(new(Position, Position), MouseButton.Right);
                open = menu.IsOpen;
            });

        await Assert.That(openings).IsEqualTo(0);
        await Assert.That(open).IsFalse();
    }

    /// <summary>Shows a window with the content on an in-memory host and runs the scenario against its input dispatcher.</summary>
    /// <param name="create">Creates the content.</param>
    /// <param name="scenario">The scenario.</param>
    private static void Run(Func<Border> create, Action<WindowInputDispatcher, Border> scenario)
    {
        var previous = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        PresentationRuntime.HostFactory = new HostFactory();
        TextServices.Measurer = new SkiaTextMeasurer();
        var content = create();
        _ = content.ContextMenu.Items.Add(new MenuItem { Header = "Item" });
        var window = new Window { Content = content, Width = Extent, Height = Extent };
        try
        {
            window.Show();
            window.UpdateLayout();
            PopupPresentationRuntime.NotifyPointerMoved(window, new(Position, Position));
            scenario(new(window), content);
        }
        finally
        {
            try
            {
                window.Close();
                window.UpdateLayout();
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }

    /// <summary>Creates in-memory hosts.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>Creates an in-memory host.</summary>
        /// <param name="window">The window being hosted.</param>
        /// <returns>The test host.</returns>
        public IWindowHost Create(Window window) => new Host();
    }

    /// <summary>Models native window lifetime for input routing tests.</summary>
    private sealed class Host : IPopupWindowHost
    {
        /// <summary>The deterministic fake desktop extent.</summary>
        private const int WorkAreaExtent = 1000;

        /// <summary>Gets whether the host remains open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the topmost request.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the fake client origin.</summary>
        public Point ClientOrigin => default;

        /// <summary>Gets the fake desktop work area.</summary>
        public Rect WorkArea => new(0, 0, WorkAreaExtent, WorkAreaExtent);

        /// <summary>Accepts popup placement without allocating native resources.</summary>
        /// <param name="bounds">The requested popup bounds.</param>
        /// <param name="activate">Whether activation was requested.</param>
        public void ConfigurePopup(Rect bounds, bool activate)
        {
        }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;

        /// <summary>Accepts invalidation without a native renderer.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Accepts event pumping without native messages.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts the show request.</summary>
        public void Show()
        {
        }
    }
}
