// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the restore bounds, the position while the window is not normal and the order of the state change, as WPF does in WmSizeChanged and WmMoveChanged.</summary>
[NotInParallel]
public sealed class WindowRestoreBoundsTests
{
    /// <summary>The left edge a test window asks for.</summary>
    private const double AskedLeft = 10;

    /// <summary>The top edge a test window asks for.</summary>
    private const double AskedTop = 20;

    /// <summary>The width a test window asks for.</summary>
    private const double AskedWidth = 300;

    /// <summary>The height a test window asks for.</summary>
    private const double AskedHeight = 200;

    /// <summary>The side of the screen the fake operating system maximizes to.</summary>
    private const double ScreenWidth = 1000;

    /// <summary>The height of the screen the fake operating system maximizes to.</summary>
    private const double ScreenHeight = 800;

    /// <summary>The left edge a test sets while the window is maximized.</summary>
    private const double LaterLeft = 70;

    /// <summary>The width a test sets while the window is maximized.</summary>
    private const double LaterWidth = 250;

    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The bounds of the window in its normal state.</summary>
    private static readonly Rect NormalBounds = new(AskedLeft, AskedTop, AskedWidth, AskedHeight);

    /// <summary>What a test host reports as the bounds of its native window.</summary>
    private enum BoundsMode
    {
        /// <summary>Nothing, as a host that cannot position windows does.</summary>
        None,

        /// <summary>The bounds of the normal state, as Windows and macOS do.</summary>
        Normal,

        /// <summary>The bounds the native window has now, whatever its state.</summary>
        Current,
    }

    /// <summary>The state change event is raised after the host changed the state of the native window.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StateChangedIsRaisedAfterTheHostChangedState()
    {
        var seen = await OnUiThread(static host =>
        {
            var window = CreateWindow();
            window.Show();
            var states = new List<WindowState>();
            window.StateChanged += (_, _) => states.Add(host.NativeWindowState);
            window.WindowState = WindowState.Maximized;
            window.WindowState = WindowState.Normal;
            return states.ToArray();
        });

        await Assert.That(string.Join(",", seen)).IsEqualTo("Maximized,Normal");
    }

    /// <summary>A state set before the window is shown raises no event, and the native window takes it when it is shown.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StateSetBeforeShowRaisesNoEvent()
    {
        var result = await OnUiThread(static host =>
        {
            var window = CreateWindow();
            var events = 0;
            window.StateChanged += (_, _) => events++;
            window.WindowState = WindowState.Maximized;
            window.Show();
            return (events, host.NativeWindowState);
        });

        await Assert.That(result).IsEqualTo((0, WindowState.Maximized));
    }

    /// <summary>The restore bounds are empty before the window is shown and after it was closed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RestoreBoundsAreEmptyBeforeShowAndAfterClose()
    {
        var result = await OnUiThread(static _ =>
        {
            var window = CreateWindow();
            var before = window.RestoreBounds.IsEmpty;
            window.Show();
            var shown = window.RestoreBounds.IsEmpty;
            window.Close();
            return (before, shown, after: window.RestoreBounds.IsEmpty);
        });

        await Assert.That(result).IsEqualTo((true, false, true));
    }

    /// <summary>While the window is maximized, the restore bounds stay the normal bounds even when the native window reports its size.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RestoreBoundsKeepTheNormalBoundsWhileMaximized()
    {
        var result = await OnUiThread(static host =>
        {
            host.Mode = BoundsMode.None;
            var window = CreateWindow();
            window.Show();
            var normal = window.RestoreBounds;
            window.WindowState = WindowState.Maximized;
            window.SetClientSize(new(ScreenWidth, ScreenHeight));
            Pump(window);
            return (normal, maximized: window.RestoreBounds);
        });

        await Assert.That(result.normal).IsEqualTo(NormalBounds);
        await Assert.That(result.maximized).IsEqualTo(NormalBounds);
    }

    /// <summary>A host that reports the bounds of the normal state supplies the restore bounds.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RestoreBoundsComeFromAHostThatReportsThem()
    {
        var bounds = await OnUiThread(static host =>
        {
            var window = CreateWindow();
            window.Show();
            window.WindowState = WindowState.Maximized;
            return window.RestoreBounds;
        });

        await Assert.That(bounds).IsEqualTo(PlacementStateHost.InitialBounds);
    }

    /// <summary>A user who maximizes the window does not move Left and Top: the position of the maximized window is not copied into them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NativePositionIsNotCopiedWhileMaximized()
    {
        var result = await OnUiThread(static host =>
        {
            host.Mode = BoundsMode.Current;
            var window = CreateWindow();
            window.Show();
            var before = new Point(window.Left, window.Top);
            host.MaximizeByUser();
            Pump(window);
            Pump(window);
            return (before, state: window.WindowState, after: new Point(window.Left, window.Top));
        });

        await Assert.That(result.state).IsEqualTo(WindowState.Maximized);
        await Assert.That(result.after).IsEqualTo(result.before);
    }

    /// <summary>Position and size set while the window is maximized are kept for the restore: a host that cannot keep them is told when the window is restored.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PlacementSetWhileMaximizedAppliesOnRestore()
    {
        var result = await OnUiThread(static host =>
        {
            host.Mode = BoundsMode.None;
            var window = CreateWindow();
            window.Show();
            window.WindowState = WindowState.Maximized;
            var requestsBefore = host.SizeRequests.Count;
            window.Left = LaterLeft;
            window.Width = LaterWidth;
            var whileMaximized = host.SizeRequests.Count - requestsBefore;
            var restoreBounds = window.RestoreBounds;
            window.WindowState = WindowState.Normal;
            return (whileMaximized, restoreBounds, last: host.SizeRequests[^1], position: host.LastPosition);
        });

        await Assert.That(result.whileMaximized).IsEqualTo(0);
        await Assert.That(result.restoreBounds.X).IsEqualTo(LaterLeft);
        await Assert.That(result.restoreBounds.Width).IsEqualTo(LaterWidth);
        await Assert.That(result.last.Width).IsEqualTo(LaterWidth);
        await Assert.That(result.position.X).IsEqualTo(LaterLeft);
    }

    /// <summary>Creates a window with fixed normal bounds.</summary>
    /// <returns>The window.</returns>
    private static Window CreateWindow() => new()
    {
        Left = AskedLeft,
        Top = AskedTop,
        Width = AskedWidth,
        Height = AskedHeight,
        Content = new Border { Width = 1, Height = 1 },
    };

    /// <summary>Lets the window sample its native window, as the dispatcher does on each pump.</summary>
    /// <param name="window">The window.</param>
    private static void Pump(Window window)
    {
        var pump = typeof(Window).GetMethod("PumpHost", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The pump method is missing.");
        _ = pump.Invoke(window, null);
    }

    /// <summary>Runs a scenario on an isolated dispatcher with a host that reports and changes the state of its native window.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    private static async Task<T> OnUiThread<T>(Func<PlacementStateHost, T> scenario)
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
                using var host = new PlacementStateHost();
                PresentationRuntime.HostFactory = new StateHostFactory(host);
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
    private sealed class StateHostFactory(PlacementStateHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>A host with a native window that has a state, a position and a size, as the operating system keeps them.</summary>
    private sealed class PlacementStateHost : IWindowHost, IWindowStateHost, IWindowPlacementHost, IWindowResizeHost
    {
        /// <summary>The bounds the native window has when it opens.</summary>
        public static readonly Rect InitialBounds = new(AskedLeft, AskedTop, AskedWidth, AskedHeight);

        /// <summary>The bounds the native window has now.</summary>
        private Rect _bounds = InitialBounds;

        /// <summary>The bounds the native window has when it is restored.</summary>
        private Rect _normal = InitialBounds;

        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public WindowState NativeWindowState { get; private set; }

        /// <summary>Gets or sets what the host reports as the bounds of the native window.</summary>
        public BoundsMode Mode { get; set; } = BoundsMode.Normal;

        /// <summary>Gets the sizes the framework asked for.</summary>
        public List<Size> SizeRequests { get; } = [];

        /// <summary>Gets the last position the framework asked for.</summary>
        public Point LastPosition { get; private set; }

        /// <summary>Makes the window maximized as the user does with the button of the title bar: the state and the bounds change without a request.</summary>
        public void MaximizeByUser()
        {
            NativeWindowState = WindowState.Maximized;
            _bounds = new(0, 0, ScreenWidth, ScreenHeight);
        }

        /// <inheritdoc />
        public void SetNativeWindowState(WindowState state) => NativeWindowState = state;

        /// <inheritdoc />
        public bool BeginNativeMove() => false;

        /// <inheritdoc />
        public bool TryGetNativeBounds(out Rect bounds)
        {
            bounds = Mode == BoundsMode.Normal ? _normal : _bounds;
            return Mode != BoundsMode.None;
        }

        /// <inheritdoc />
        public void SetNativePosition(double left, double top)
        {
            LastPosition = new(left, top);
            _normal = new(left, top, _normal.Width, _normal.Height);
            _bounds = NativeWindowState == WindowState.Normal ? _normal : _bounds;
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
        public void RequestSize(double width, double height) => SizeRequests.Add(new(width, height));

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
#endif
