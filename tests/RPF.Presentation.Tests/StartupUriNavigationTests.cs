// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that <see cref="Application.StartupUri"/> accepts any compiled root: a window is shown, a page is hosted in a navigation window.</summary>
[NotInParallel]
public sealed class StartupUriNavigationTests
{
    /// <summary>The assembly name the roots are registered under.</summary>
    private const string TestAssembly = "StartupUriTestAssembly";

    /// <summary>The resource path of the startup page.</summary>
    private const string HomePath = "Startup/Home.xaml";

    /// <summary>The resource path of the startup window.</summary>
    private const string MainPath = "Startup/Main.xaml";

    /// <summary>The bounded deadline for an isolated UI-thread scenario.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Registers the compiled roots of the tests once.</summary>
    static StartupUriNavigationTests()
    {
        CompiledRoots.Register(TestAssembly, HomePath, static () => new HomePage(), static _ => { });
        CompiledRoots.Register(TestAssembly, MainPath, static () => new MainWindow(), static _ => { });
    }

    /// <summary>A startup page is shown in a navigation window whose source is the startup URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartupPageIsHostedInNavigationWindow()
    {
        var result = await OnUiThread(static () =>
        {
            var app = new Application { StartupUri = new(HomePath, UriKind.Relative) };
            PresentationRuntime.HostFactory = new TestHostFactory();
            using var session = PresentationRuntime.StartExternalApplication(app);
            _ = session.Pump();
            var window = app.MainWindow as NavigationWindow;
            var observed = (Window: window is not null, Content: window?.Content, Source: window?.Source?.OriginalString, Visible: window?.IsVisible);
            session.Shutdown(0);
            session.Dispose();
            return observed;
        });

        await Assert.That(result.Window).IsTrue();
        await Assert.That(result.Content).IsTypeOf<HomePage>();
        await Assert.That(result.Source).IsEqualTo(HomePath);
        await Assert.That(result.Visible).IsTrue();
    }

    /// <summary>A startup window that is only registered with the compiled root registry is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartupWindowComesFromTheRegistry()
    {
        var result = await OnUiThread(static () =>
        {
            var app = new Application { StartupUri = new(MainPath, UriKind.Relative) };
            PresentationRuntime.HostFactory = new TestHostFactory();
            using var session = PresentationRuntime.StartExternalApplication(app);
            _ = session.Pump();
            var window = app.MainWindow;
            session.Shutdown(0);
            session.Dispose();
            return window;
        });

        await Assert.That(result).IsTypeOf<MainWindow>();
    }

    /// <summary>Executes a scenario on a fresh dispatcher while restoring shared runtime state.</summary>
    /// <typeparam name="T">The scenario result.</typeparam>
    /// <param name="action">The synchronous UI-thread scenario.</param>
    /// <returns>The scenario result after the UI thread completes.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> action)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Application publication field is missing.");
        var previousApplication = currentField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }
    }

    /// <summary>The startup page.</summary>
    private sealed class HomePage : Page;

    /// <summary>The startup window.</summary>
    private sealed class MainWindow : Window;

    /// <summary>Creates a deterministic in-memory host.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Creates the host of a window.</summary>
        /// <param name="window">The window to host.</param>
        /// <returns>The in-memory host.</returns>
        public IWindowHost Create(Window window) => new TestHost();
    }

    /// <summary>Records frame execution without native resources.</summary>
    private sealed class TestHost : IWindowHost
    {
        /// <summary>Gets whether this host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the recorded topmost flag.</summary>
        public bool Topmost { get; set; }

        /// <summary>Opens the host.</summary>
        public void Show() => IsOpen = true;

        /// <summary>Processes a frame.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts invalidation.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;
    }
}
