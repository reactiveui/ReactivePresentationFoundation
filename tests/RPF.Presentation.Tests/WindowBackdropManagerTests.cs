// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the backdrop manager of the framework asks the host of a window for support and passes the backdrop and the dark mode to it.</summary>
[NotInParallel]
public sealed class WindowBackdropManagerTests
{
    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The assembly of the framework.</summary>
    private static readonly Assembly Framework = typeof(FrameworkElement).Assembly;

    /// <summary>The manager type.</summary>
    private static readonly Type Manager = Framework.GetType("System.Windows.Appearance.WindowBackdropManager", throwOnError: true)!;

    /// <summary>The backdrop type enumeration.</summary>
    private static readonly Type BackdropType = Framework.GetType("System.Windows.WindowBackdropType", throwOnError: true)!;

    /// <summary>The support of a window is whatever its host says, and no backdrop is always supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportComesFromTheHost()
    {
        var result = await OnUiThread(static host =>
        {
            host.Supported = WindowBackdropKind.MainWindow;
            var window = new Window();
            window.Show();
            return (main: IsSupported(window, "MainWindow"), tabbed: IsSupported(window, "TabbedWindow"), none: IsSupported(window, "None"));
        });

        using (Assert.Multiple())
        {
            await Assert.That(result.main).IsTrue();
            await Assert.That(result.tabbed).IsFalse();
            await Assert.That(result.none).IsTrue();
        }
    }

    /// <summary>A window without a host that supports backdrops does not support one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowWithoutAHostSupportsNoBackdrop()
    {
        var supported = await OnUiThread(static _ => IsSupported(new(), "MainWindow"));

        await Assert.That(supported).IsFalse();
    }

    /// <summary>The dark mode of the title bar reaches the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DarkModeReachesTheHost()
    {
        var modes = await OnUiThread(static host =>
        {
            var window = new Window();
            window.Show();
            var accepted = (bool)Manager.GetMethod("SetImmersiveDarkMode", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [window, true])!;
            return (accepted, host.DarkModes.Count, host.DarkModes.Count > 0 && host.DarkModes[0]);
        });

        using (Assert.Multiple())
        {
            await Assert.That(modes.accepted).IsTrue();
            await Assert.That(modes.Count).IsEqualTo(1);
            await Assert.That(modes.Item3).IsTrue();
        }
    }

    /// <summary>Asks the manager whether a backdrop is supported.</summary>
    /// <param name="window">The window.</param>
    /// <param name="name">The name of the backdrop type.</param>
    /// <returns>Whether it is supported.</returns>
    private static bool IsSupported(Window window, string name) =>
        (bool)Manager.GetMethod(nameof(IsSupported), BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [window, Enum.Parse(BackdropType, name)])!;

    /// <summary>Runs a scenario on a thread of its own with a backdrop host.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The synchronous scenario.</param>
    /// <returns>The result.</returns>
    private static async Task<T> OnUiThread<T>(Func<BackdropHost, T> scenario)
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
                using var host = new BackdropHost();
                PresentationRuntime.HostFactory = new BackdropHostFactory(host);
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
    private sealed class BackdropHostFactory(BackdropHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>A host that supports one backdrop and records the dark mode values.</summary>
    private sealed class BackdropHost : IWindowHost, IWindowBackdropHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the one backdrop the host supports.</summary>
        internal WindowBackdropKind Supported { get; set; }

        /// <summary>Gets the dark mode values the window set.</summary>
        internal List<bool> DarkModes { get; } = [];

        /// <inheritdoc />
        public bool IsBackdropSupported(WindowBackdropKind kind) => kind == Supported;

        /// <inheritdoc />
        public bool SetBackdrop(WindowBackdropKind kind) => IsBackdropSupported(kind);

        /// <inheritdoc />
        public bool SetImmersiveDarkMode(bool useDarkMode)
        {
            DarkModes.Add(useDarkMode);
            return true;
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
