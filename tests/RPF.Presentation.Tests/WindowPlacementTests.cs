// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that Left, Top, SizeToContent, the icon and ShowActivated of a window follow the native window.</summary>
[NotInParallel]
public sealed class WindowPlacementTests
{
    /// <summary>The width of the test content.</summary>
    private const double ContentWidth = 200;

    /// <summary>The height of the test content.</summary>
    private const double ContentHeight = 100;

    /// <summary>The left edge the tests move the window to.</summary>
    private const double MovedLeft = 150;

    /// <summary>The top edge the tests move the window to.</summary>
    private const double MovedTop = 80;

    /// <summary>The height of a window whose height does not follow its content.</summary>
    private const double FixedHeight = 333;

    /// <summary>The width a user resizes the window to.</summary>
    private const double UserWidth = 500;

    /// <summary>The height a user resizes the window to.</summary>
    private const double UserHeight = 400;

    /// <summary>The difference between a requested size and the size the native window reports because of rounding.</summary>
    private const double Rounding = 1;

    /// <summary>The number of location events a move of the window raises: one for Left and one for Top.</summary>
    private const int LocationEvents = 2;

    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The size of the test content.</summary>
    private static readonly Size ContentSize = new(ContentWidth, ContentHeight);

    /// <summary>The size of a window whose width follows its content and whose height is fixed.</summary>
    private static readonly Size WidthOnlySize = new(ContentWidth, FixedHeight);

    /// <summary>The bounds the fake operating system reports after the user moved the window.</summary>
    private static readonly Rect MovedBounds = new(300, 200, 400, 300);

    /// <summary>The bounds of a window that opens somewhere else.</summary>
    private static readonly Rect OtherBounds = new(50, 60, 400, 300);

    /// <summary>The pixels of an icon image of one pixel, in red, green, blue and alpha order.</summary>
    private static readonly byte[] IconPixels = [1, 2, 3, 4];

    /// <summary>Verifies setting Left and Top moves the native window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftAndTopMoveTheNativeWindow()
    {
        var moves = await OnUiThread(static host =>
        {
            var window = new Window { Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            window.Left = MovedLeft;
            window.Top = MovedTop;
            return host.Moves.ToArray();
        });
        await Assert.That(string.Join(";", moves)).IsEqualTo("150,40;150,80");
    }

    /// <summary>Verifies a move by the operating system updates Left and Top once, raises the event once and is not sent back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeMoveUpdatesLeftAndTop()
    {
        var result = await OnUiThread(static host =>
        {
            var window = new Window { Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            var events = 0;
            window.Show();
            window.LocationChanged += (_, _) => events++;
            host.Bounds = MovedBounds;
            Pump(window);
            Pump(window);
            return (position: new Point(window.Left, window.Top), events, moves: host.Moves.Count);
        });
        await Assert.That(result.position).IsEqualTo(MovedBounds.TopLeft);
        await Assert.That(result.events).IsEqualTo(LocationEvents);
        await Assert.That(result.moves).IsEqualTo(0);
    }

    /// <summary>Verifies a window that opens takes Left and Top from the position of the native window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShownWindowReportsItsPosition()
    {
        var position = await OnUiThread(static host =>
        {
            host.Bounds = OtherBounds;
            var window = new Window { Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            return new Point(window.Left, window.Top);
        });
        await Assert.That(position).IsEqualTo(OtherBounds.TopLeft);
    }

    /// <summary>Verifies a window sizes itself to its content on both axes and asks the native window for that client size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeToContentWidthAndHeightFollowsTheContent()
    {
        var result = await OnUiThread(static host =>
        {
            var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            return (size: new Size(window.Width, window.Height), requests: host.ClientRequests.ToArray());
        });
        await Assert.That(result.size).IsEqualTo(ContentSize);
        await Assert.That(result.requests.Length).IsGreaterThan(0);
        await Assert.That(result.requests[^1]).IsEqualTo(ContentSize);
    }

    /// <summary>Verifies SizeToContent.Width leaves the height of the window alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeToContentWidthKeepsTheHeight()
    {
        var size = await OnUiThread(static _ =>
        {
            var window = new Window { SizeToContent = SizeToContent.Width, Height = FixedHeight, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            return new Size(window.Width, window.Height);
        });
        await Assert.That(size).IsEqualTo(WidthOnlySize);
    }

    /// <summary>Verifies a resize by the user turns SizeToContent off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserResizeTurnsSizeToContentOff()
    {
        var mode = await OnUiThread(static _ =>
        {
            var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            window.SetClientSize(new(UserWidth, UserHeight));
            return window.SizeToContent;
        });
        await Assert.That(mode).IsEqualTo(SizeToContent.Manual);
    }

    /// <summary>Verifies the first report still recognizes a user resize of a content-sized axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstUserResizeTurnsOneAxisSizeToContentOff()
    {
        var mode = await OnUiThread(static host =>
        {
            var window = new Window { SizeToContent = SizeToContent.Width, Height = FixedHeight, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            host.Bounds = new(0, 0, UserWidth, FixedHeight);
            window.SetClientSize(new(UserWidth, ContentHeight));
            return window.SizeToContent;
        });
        await Assert.That(mode).IsEqualTo(SizeToContent.Manual);
    }

    /// <summary>Verifies the native window reporting the requested size, or its rounding, does not count as a resize by the user.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EchoOfTheRequestedSizeKeepsSizeToContent()
    {
        var mode = await OnUiThread(static _ =>
        {
            var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            window.SetClientSize(new(ContentWidth + Rounding, ContentHeight));
            return window.SizeToContent;
        });
        await Assert.That(mode).IsEqualTo(SizeToContent.WidthAndHeight);
    }

    /// <summary>Verifies maximizing a window turns SizeToContent off, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximizeTurnsSizeToContentOff()
    {
        var mode = await OnUiThread(static _ =>
        {
            var window = new Window { SizeToContent = SizeToContent.Height, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            window.WindowState = WindowState.Maximized;
            return window.SizeToContent;
        });
        await Assert.That(mode).IsEqualTo(SizeToContent.Manual);
    }

    /// <summary>Verifies the icon of the window reaches the host when it is set and when it is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IconReachesTheHost()
    {
        var result = await OnUiThread(static host =>
        {
            var window = new Window { Content = new Border { Width = ContentWidth, Height = ContentHeight } };
            window.Show();
            var icon = new RgbaBitmapSource(1, 1, IconPixels);
            window.Icon = icon;
            var set = ReferenceEquals(host.Icons[^1], icon);
            window.Icon = null!;
            return (set, cleared: host.Icons[^1]);
        });
        await Assert.That(result.set).IsTrue();
        await Assert.That(result.cleared).IsNull();
    }

    /// <summary>Verifies a maximized window that does not take activation cannot be shown, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximizedWindowThatIsNotActivatedCannotBeShown()
    {
        var failure = await OnUiThread(static _ =>
        {
            var window = new Window { ShowActivated = false, WindowState = WindowState.Maximized };
            try
            {
                window.Show();
                return null;
            }
            catch (InvalidOperationException error)
            {
                return error.Message;
            }
        });
        await Assert.That(failure).IsEqualTo("Cannot show Window when ShowActivated is false and WindowState is set to Maximized.");
    }

    /// <summary>Lets the window sample its native window, as the dispatcher does on each pump.</summary>
    /// <param name="window">The window.</param>
    private static void Pump(Window window)
    {
        var pump = typeof(Window).GetMethod("PumpHost", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The pump method is missing.");
        _ = pump.Invoke(window, null);
    }

    /// <summary>Runs a scenario on an isolated dispatcher with a host that records placement requests.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    private static async Task<T> OnUiThread<T>(Func<PlacementHost, T> scenario)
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
                using var host = new PlacementHost();
                PresentationRuntime.HostFactory = new PlacementHostFactory(host);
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
    private sealed class PlacementHostFactory(PlacementHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Records the placement, size and icon requests of the framework and reports a movable native window.</summary>
    private sealed class PlacementHost : IWindowHost, IWindowPlacementHost, IWindowIconHost
    {
        /// <summary>The bounds the fake operating system reports when a window opens.</summary>
        private static readonly Rect InitialBounds = new(120, 40, 400, 300);

        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets the moves the framework asked for, as left and top.</summary>
        internal List<string> Moves { get; } = [];

        /// <summary>Gets the client sizes the framework asked for.</summary>
        internal List<Size> ClientRequests { get; } = [];

        /// <summary>Gets the icons the framework showed.</summary>
        internal List<ImageSource?> Icons { get; } = [];

        /// <summary>Gets or sets the bounds the fake operating system reports.</summary>
        internal Rect Bounds { get; set; } = InitialBounds;

        /// <inheritdoc />
        public bool TryGetNativeBounds(out Rect bounds)
        {
            bounds = Bounds;
            return true;
        }

        /// <inheritdoc />
        public void SetNativePosition(double left, double top)
        {
            Moves.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{left},{top}"));
            Bounds = new(left, top, Bounds.Width, Bounds.Height);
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
        public void RequestNativeClientSize(double width, double height) => ClientRequests.Add(new(width, height));

        /// <inheritdoc />
        public void SetNativeIcon(ImageSource? icon) => Icons.Add(icon);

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
