// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Shell;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a <see cref="WindowChrome"/> and its changes that need a new frame reach the host of the window, as WPF applies them to the native window.</summary>
[NotInParallel]
public sealed class WindowChromeForwardingTests
{
    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The caption height the checks set.</summary>
    private const double Caption = 10;

    /// <summary>The corner radius the checks set.</summary>
    private const double Corner = 2;

    /// <summary>The resize border the checks set.</summary>
    private const double Border = 3;

    /// <summary>The counts of chrome updates the checks expect for each property in the order the test changes them.</summary>
    private static readonly int[] ExpectedUpdates = [1, 1, 1, 1, 0, 0];

    /// <summary>A chrome that is set on a shown window reaches the host once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingTheChromeReachesTheHost()
    {
        var updates = await OnUiThread(static host =>
        {
            var window = new Window();
            window.Show();
            var before = host.Updates;
            WindowChrome.SetWindowChrome(window, new());
            return host.Updates - before;
        });

        await Assert.That(updates).IsEqualTo(1);
    }

    /// <summary>The properties that change the frame reach the host, and the ones WPF does not repaint for do not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFrameChangesReachTheHost()
    {
        var changes = await OnUiThread(static host =>
        {
            var window = new Window();
            var chrome = new WindowChrome();
            WindowChrome.SetWindowChrome(window, chrome);
            window.Show();
            var counts = new int[6];
            var before = host.Updates;
            chrome.GlassFrameThickness = new(1);
            counts[0] = host.Updates - before;
            before = host.Updates;
            chrome.NonClientFrameEdges = NonClientFrameEdges.Left;
            counts[1] = host.Updates - before;
            before = host.Updates;
            chrome.CaptionHeight = Caption;
            counts[2] = host.Updates - before;
            before = host.Updates;
            chrome.CornerRadius = new(Corner);
            counts[3] = host.Updates - before;
            before = host.Updates;
            chrome.ResizeBorderThickness = new(Border);
            counts[4] = host.Updates - before;
            before = host.Updates;
            chrome.UseAeroCaptionButtons = false;
            counts[5] = host.Updates - before;
            return counts;
        });

        await Assert.That(string.Join(",", changes)).IsEqualTo(string.Join(",", ExpectedUpdates));
    }

    /// <summary>A replaced chrome no longer reaches the host, and removing the chrome reaches it once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacedChromeIsForgotten()
    {
        var result = await OnUiThread(static host =>
        {
            var window = new Window();
            var first = new WindowChrome();
            WindowChrome.SetWindowChrome(window, first);
            window.Show();
            WindowChrome.SetWindowChrome(window, new());
            var before = host.Updates;
            first.GlassFrameThickness = new(1);
            var oldChromeChange = host.Updates - before;
            before = host.Updates;
            WindowChrome.SetWindowChrome(window, null);
            return (oldChromeChange, removal: host.Updates - before);
        });

        await Assert.That(result.oldChromeChange).IsEqualTo(0);
        await Assert.That(result.removal).IsEqualTo(1);
    }

    /// <summary>Runs a scenario on an isolated dispatcher with a host that counts chrome updates.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous UI scenario.</param>
    /// <returns>The completed result.</returns>
    private static async Task<T> OnUiThread<T>(Func<ChromeHost, T> scenario)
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
                using var host = new ChromeHost();
                PresentationRuntime.HostFactory = new ChromeHostFactory(host);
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
    private sealed class ChromeHostFactory(ChromeHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Counts the chrome updates of the framework.</summary>
    private sealed class ChromeHost : IWindowHost, IWindowChromeHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets the number of chrome updates.</summary>
        internal int Updates { get; private set; }

        /// <inheritdoc />
        public void UpdateNativeChrome() => Updates++;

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
