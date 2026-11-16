// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the validation of the border style and the transparency of a window, as WPF does it, and the changes that reach the host.</summary>
[NotInParallel]
public sealed class WindowNativeChromeTests
{
    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The number of chrome properties the test changes.</summary>
    private const int ChangedProperties = 3;

    /// <summary>The message WPF gives when the transparency changes after the window opened.</summary>
    private const string ChangeAfterShow = "Cannot change AllowsTransparency after a Window has been shown or WindowInteropHelper.EnsureHandle has been called.";

    /// <summary>The message WPF gives when a transparent window has a border.</summary>
    private const string MustUseNone = "WindowStyle.None is the only valid value for WindowStyle when AllowsTransparency is true.";

    /// <summary>Verifies the transparency of a window cannot change after the window opened.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparencyCannotChangeAfterShow()
    {
        var message = await OnUiThread(static _ =>
        {
            var window = new Window { WindowStyle = WindowStyle.None };
            window.Show();
            return Failure(() => window.AllowsTransparency = true);
        });
        await Assert.That(message).IsEqualTo(ChangeAfterShow);
    }

    /// <summary>Verifies a transparent window with a border cannot be shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWindowWithBorderCannotBeShown()
    {
        var message = await OnUiThread(static _ =>
        {
            var window = new Window { AllowsTransparency = true };
            return Failure(window.Show);
        });
        await Assert.That(message).IsEqualTo(MustUseNone);
    }

    /// <summary>Verifies a transparent window without a border can be shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWindowWithoutBorderCanBeShown()
    {
        var shown = await OnUiThread(static host =>
        {
            var window = new Window { AllowsTransparency = true, WindowStyle = WindowStyle.None };
            window.Show();
            return host.IsOpen;
        });
        await Assert.That(shown).IsTrue();
    }

    /// <summary>Verifies a shown transparent window cannot get a border.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShownTransparentWindowCannotGetABorder()
    {
        var message = await OnUiThread(static _ =>
        {
            var window = new Window { AllowsTransparency = true, WindowStyle = WindowStyle.None };
            window.Show();
            return Failure(() => window.WindowStyle = WindowStyle.SingleBorderWindow);
        });
        await Assert.That(message).IsEqualTo(MustUseNone);
    }

    /// <summary>Verifies changes of the border style, the resize mode and the taskbar setting reach the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChromePropertyChangesReachTheHost()
    {
        var updates = await OnUiThread(static host =>
        {
            var window = new Window { WindowStyle = WindowStyle.ToolWindow };
            var beforeShow = host.Updates;
            window.Show();
            window.WindowStyle = WindowStyle.None;
            window.ResizeMode = ResizeMode.NoResize;
            window.ShowInTaskbar = false;
            return (beforeShow, afterShow: host.Updates);
        });
        await Assert.That(updates.beforeShow).IsEqualTo(0);
        await Assert.That(updates.afterShow).IsEqualTo(ChangedProperties);
    }

    /// <summary>Runs an action and returns the message of the invalid-operation exception it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The message, or null when nothing was thrown.</returns>
    private static string? Failure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException error)
        {
            return error.Message;
        }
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
