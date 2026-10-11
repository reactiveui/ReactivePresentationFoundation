// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the caption and the resize borders of a window with chrome against the hit test of WPF.</summary>
[NotInParallel]
public sealed class WindowChromeHitTesterTests
{
    /// <summary>The width of the test window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the test window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The height of the caption.</summary>
    private const double CaptionHeight = 30;

    /// <summary>The thickness of the resize border.</summary>
    private const double BorderThickness = 5;

    /// <summary>The extent of the test elements.</summary>
    private const double ElementExtent = 100;

    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>A point on the top border, in the middle of the window.</summary>
    private static readonly Point TopBorder = new(200, 2);

    /// <summary>A point on the caption, in the middle of the window.</summary>
    private static readonly Point Caption = new(200, 20);

    /// <summary>A point on the left border, below the caption.</summary>
    private static readonly Point LeftBorder = new(2, 150);

    /// <summary>A point in the top left corner.</summary>
    private static readonly Point TopLeftCorner = new(2, 2);

    /// <summary>A point in the bottom right corner.</summary>
    private static readonly Point BottomRightCorner = new(397, 297);

    /// <summary>A point to the left of the caption, below the top border.</summary>
    private static readonly Point BesideCaption = new(2, 20);

    /// <summary>A point in the content.</summary>
    private static readonly Point Content = new(200, 150);

    /// <summary>A point on the element that opts in to the client area, which lies on the caption.</summary>
    private static readonly Point ButtonInCaption = new(150, 10);

    /// <summary>A point on the element that resizes from the bottom right corner, which lies in the content.</summary>
    private static readonly Point GripInContent = new(350, 250);

    /// <summary>Verifies the regions of the window frame follow the caption height and the resize border.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameRegionsFollowCaptionAndBorder()
    {
        var result = await OnUiThread(static () =>
        {
            var window = ChromeWindow(null);
            return (
                top: Test(window, TopBorder),
                caption: Test(window, Caption),
                left: Test(window, LeftBorder),
                corner: Test(window, TopLeftCorner),
                bottomRight: Test(window, BottomRightCorner),
                beside: Test(window, BesideCaption),
                content: Test(window, Content));
        });
        await Assert.That(result.top).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.Top));
        await Assert.That(result.caption).IsEqualTo((WindowChromeRegion.Caption, ResizeGripDirection.None));
        await Assert.That(result.left).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.Left));
        await Assert.That(result.corner).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.TopLeft));
        await Assert.That(result.bottomRight).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.BottomRight));
        await Assert.That(result.beside).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.Left));
        await Assert.That(result.content).IsEqualTo((WindowChromeRegion.Client, ResizeGripDirection.None));
    }

    /// <summary>Verifies an element that opts in to the client area keeps the caption below it from taking its clicks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementInChromeIsClientArea()
    {
        var region = await OnUiThread(static () =>
        {
            var button = new Border
            {
                Width = ElementExtent,
                Height = CaptionHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new(ElementExtent, 0, 0, 0),
                Background = Brushes.Red,
            };
            WindowChrome.SetIsHitTestVisibleInChrome(button, true);
            return Test(ChromeWindow(button), ButtonInCaption).Region;
        });
        await Assert.That(region).IsEqualTo(WindowChromeRegion.Client);
    }

    /// <summary>Verifies an element with a resize direction starts that resize wherever it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementWithResizeDirectionResizes()
    {
        var result = await OnUiThread(static () =>
        {
            var grip = new Border
            {
                Width = ElementExtent,
                Height = ElementExtent,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = Brushes.Blue,
            };
            WindowChrome.SetResizeGripDirection(grip, ResizeGripDirection.BottomRight);
            return Test(ChromeWindow(grip), GripInContent);
        });
        await Assert.That(result).IsEqualTo((WindowChromeRegion.ResizeBorder, ResizeGripDirection.BottomRight));
    }

    /// <summary>Verifies a window without chrome has only a client area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutChromeIsClientArea()
    {
        var region = await OnUiThread(static () =>
        {
            var window = new Window { Width = WindowWidth, Height = WindowHeight };
            window.Show();
            return Test(window, Caption).Region;
        });
        await Assert.That(region).IsEqualTo(WindowChromeRegion.Client);
    }

    /// <summary>Creates and shows a window with a chrome and an element.</summary>
    /// <param name="element">The content of the window, or null.</param>
    /// <returns>The window.</returns>
    private static Window ChromeWindow(UIElement? element)
    {
        var window = new Window { Width = WindowWidth, Height = WindowHeight, Content = element };
        WindowChrome.SetWindowChrome(window, new WindowChrome { CaptionHeight = CaptionHeight, ResizeBorderThickness = new(BorderThickness) });
        window.Show();
        return window;
    }

    /// <summary>Hit tests a point of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="position">The point.</param>
    /// <returns>The region and the resize direction.</returns>
    private static (WindowChromeRegion Region, ResizeGripDirection Direction) Test(Window window, Point position)
    {
        var region = WindowChromeHitTester.HitTest(window, position, out var direction);
        return (region, direction);
    }

    /// <summary>Runs a scenario on an isolated dispatcher with an inert host.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> scenario)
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
                using var host = new InertHost();
                PresentationRuntime.HostFactory = new InertHostFactory(host);
                completion.SetResult(scenario());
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
    private sealed class InertHostFactory(InertHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>A host that shows nothing.</summary>
    private sealed class InertHost : IWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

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
