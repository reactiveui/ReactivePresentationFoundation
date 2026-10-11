// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the offset of the template root of a window whose <see cref="WindowChrome"/> keeps edges of the system frame, as <c>_FixupTemplateIssues</c> of WPF does.</summary>
[NotInParallel]
public sealed class WindowChromeTemplateFixupTests
{
    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The thickness of the frame the host keeps.</summary>
    private const double FrameBorder = 6;

    /// <summary>The left border of the mixed border of the checks.</summary>
    private const double LeftBorder = 1;

    /// <summary>The top border of the mixed border of the checks.</summary>
    private const double TopBorder = 2;

    /// <summary>The right border of the mixed border of the checks.</summary>
    private const double RightBorder = 3;

    /// <summary>The name of the method that computes the margin.</summary>
    private const string MarginMethod = "Margin";

    /// <summary>The flagged edges become a negative margin of the frame thickness, and the other edges stay zero.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlaggedEdgesBecomeNegativeMargins()
    {
        Thickness border = new(LeftBorder, TopBorder, RightBorder, FrameBorder);

        var all = MarginOf(NonClientFrameEdges.Left | NonClientFrameEdges.Top | NonClientFrameEdges.Right | NonClientFrameEdges.Bottom, border);
        var some = MarginOf(NonClientFrameEdges.Top | NonClientFrameEdges.Right, border);
        var none = MarginOf(NonClientFrameEdges.None, border);

        using (Assert.Multiple())
        {
            await Assert.That(all).IsEqualTo(new(-LeftBorder, -TopBorder, -RightBorder, -FrameBorder));
            await Assert.That(some).IsEqualTo(new(0, -TopBorder, -RightBorder, 0));
            await Assert.That(none).IsEqualTo(default(Thickness));
        }
    }

    /// <summary>The root of the template is moved over the frame the host keeps, and moved back when the chrome no longer asks for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootFollowsTheFlaggedEdges()
    {
        var margins = await OnUiThread(static () =>
        {
            var window = new Window { Template = new ControlTemplate { Factory = static _ => new Border() } };
            var chrome = new WindowChrome { NonClientFrameEdges = NonClientFrameEdges.Left | NonClientFrameEdges.Bottom };
            WindowChrome.SetWindowChrome(window, chrome);
            window.Show();
            var flagged = RootMargin(window);
            chrome.NonClientFrameEdges = NonClientFrameEdges.None;
            var cleared = RootMargin(window);
            window.Close();
            return (flagged, cleared);
        });

        using (Assert.Multiple())
        {
            await Assert.That(margins.flagged).IsEqualTo(new(-FrameBorder, 0, 0, -FrameBorder));
            await Assert.That(margins.cleared).IsEqualTo(default(Thickness));
        }
    }

    /// <summary>A window without a chrome keeps the margin of its template root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutChromeKeepsTheRootMargin()
    {
        var margin = await OnUiThread(static () =>
        {
            var window = new Window { Template = new ControlTemplate { Factory = static _ => new Border { Margin = new(1) } } };
            window.Show();
            var result = RootMargin(window);
            window.Close();
            return result;
        });

        await Assert.That(margin).IsEqualTo(new(1));
    }

    /// <summary>Computes the margin through the internal helper.</summary>
    /// <param name="edges">The flagged edges.</param>
    /// <param name="border">The frame thickness.</param>
    /// <returns>The margin.</returns>
    private static Thickness MarginOf(NonClientFrameEdges edges, Thickness border)
    {
        var type = typeof(WindowChrome).Assembly.GetType("System.Windows.Shell.WindowChromeTemplateFixup", throwOnError: true)!;
        return (Thickness)type.GetMethod(MarginMethod, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [edges, border])!;
    }

    /// <summary>Gets the margin of the root of the template of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The margin.</returns>
    private static Thickness RootMargin(Window window) => VisualTreeHelper.GetChild(window, 0) is FrameworkElement root ? root.Margin : default;

    /// <summary>Runs a scenario on a thread of its own with a host that keeps a frame border.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous scenario.</param>
    /// <returns>The result.</returns>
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
                using var host = new FrameHost();
                PresentationRuntime.HostFactory = new FrameHostFactory(host);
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
    private sealed class FrameHostFactory(FrameHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>A host that keeps a frame border on the flagged edges and applies the chrome when the window asks.</summary>
    private sealed class FrameHost : IWindowHost, IWindowChromeHost, IWindowChromeFrameHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public Thickness GetNonClientFrameBorder() => new(FrameBorder);

        /// <inheritdoc />
        public void UpdateNativeChrome()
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
