// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies application pumping and final browser ownership.</summary>
[NotInParallel]
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>The maximum dispatcher scenario duration in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>An accepted window close releases only its own browser before its host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCloseDisposesOnlyItsViewBeforeHost()
    {
        var result = await OnUiThread(static () =>
        {
            using var first = new WebBrowser();
            using var second = new WebBrowser();
            var firstBackend = new TestBrowserBackend();
            var secondBackend = new TestBrowserBackend();
            first.AttachBackend(firstBackend);
            second.AttachBackend(secondBackend);
            var firstWindow = new Window { Content = first };
            var secondWindow = new Window { Content = second };
            var app = new Application { MainWindow = firstWindow, ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            secondWindow.Show();
            var disposedBeforeHost = false;
            ((TestHost)firstWindow.NativeHost!).BeforeDispose = () => disposedBeforeHost = firstBackend.DisposeCount == 1;
            firstWindow.Close();
            firstWindow.Close();
            _ = session.Pump();
            return (First: firstBackend.DisposeCount, Second: secondBackend.DisposeCount, disposedBeforeHost, Pumped: secondBackend.PumpCount);
        });
        await Assert.That(result.First).IsEqualTo(1);
        await Assert.That(result.Second).IsEqualTo(0);
        await Assert.That(result.disposedBeforeHost).IsTrue();
        await Assert.That(result.Pumped).IsGreaterThan(0);
    }

    /// <summary>Canceling close retains the browser and keeps it progressing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanceledCloseRetainsBrowser()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var window = new Window { Content = browser };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = window });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            window.Closing += static (_, args) => args.Cancel = true;
            window.Close();
            _ = session.Pump();
            return (backend.DisposeCount, backend.PumpCount, window.IsVisible);
        });
        await Assert.That(result.DisposeCount).IsEqualTo(0);
        await Assert.That(result.PumpCount).IsGreaterThan(0);
        await Assert.That(result.IsVisible).IsTrue();
    }

    /// <summary>Detached tabs keep their views and committed document state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedTabContinuesPumpingAndClosesWithWindow()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var tabs = new TabControl();
            _ = tabs.Items.Add(new TabItem { Content = browser });
            _ = tabs.Items.Add(new TabItem { Content = new Border() });
            var window = new Window { Content = tabs };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = window });
            browser.Navigate("https://example.test/retained");
            _ = session.Pump();
            tabs.SelectedIndex = 1;
            var before = backend.PumpCount;
            _ = session.Pump();
            var detachedPumped = backend.PumpCount > before;
            var alive = backend.DisposeCount == 0;
            tabs.SelectedIndex = 0;
            _ = session.Pump();
            var source = browser.Source;
            tabs.SelectedIndex = 1;
            window.Close();
            return (detachedPumped, alive, source, backend.DisposeCount);
        });
        await Assert.That(result.detachedPumped).IsTrue();
        await Assert.That(result.alive).IsTrue();
        await Assert.That(result.source).IsEqualTo(new("https://example.test/retained"));
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Callbacks can add and remove browsers while the frame snapshot is in use.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PumpCallbacksSafelyAddAndRemoveViews()
    {
        var result = await OnUiThread(static () =>
        {
            using var first = new WebBrowser();
            using var removed = new WebBrowser();
            using var added = new WebBrowser();
            var firstBackend = new TestBrowserBackend();
            var removedBackend = new TestBrowserBackend();
            var addedBackend = new TestBrowserBackend();
            first.AttachBackend(firstBackend);
            removed.AttachBackend(removedBackend);
            firstBackend.OnPump = () =>
            {
                firstBackend.OnPump = null;
                removed.Dispose();
                added.AttachBackend(addedBackend);
                first.Navigate("https://example.test/callback");
            };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = new Window { Content = first } });
            _ = session.Pump();
            var firstFrameAdded = addedBackend.PumpCount;
            _ = session.Pump();
            return (Removed: removedBackend.PumpCount, firstFrameAdded, Added: addedBackend.PumpCount, firstBackend.Source);
        });
        await Assert.That(result.Removed).IsEqualTo(0);
        await Assert.That(result.firstFrameAdded).IsEqualTo(0);
        await Assert.That(result.Added).IsEqualTo(1);
        await Assert.That(result.Source).IsEqualTo(new("https://example.test/callback"));
    }

    /// <summary>Application shutdown releases an initialized unattached browser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownDisposesUnattachedViewWithoutRendering()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = new() });
            _ = session.Pump();
            var pumps = backend.PumpCount;
            session.Shutdown(0);
            return (pumps, backend.DisposeCount);
        });
        await Assert.That(result.pumps).IsEqualTo(1);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>A failed view cleanup cannot abandon another initialized browser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownContinuesAfterViewDisposalFailure()
    {
        var result = await OnUiThread(static () =>
        {
            using var first = new WebBrowser();
            using var second = new WebBrowser();
            var failed = new TestBrowserBackend { ThrowOnDispose = true };
            var successful = new TestBrowserBackend();
            first.AttachBackend(failed);
            second.AttachBackend(successful);
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = new Window { Content = first } });
            var reported = false;
            try
            {
                session.Shutdown(0);
            }
            catch (AggregateException)
            {
                reported = true;
            }

            return (reported, Failed: failed.DisposeCount, Successful: successful.DisposeCount);
        });
        await Assert.That(result.reported).IsTrue();
        await Assert.That(result.Failed).IsEqualTo(1);
        await Assert.That(result.Successful).IsEqualTo(1);
    }

    /// <summary>Executes a scenario on a fresh presentation dispatcher.</summary>
    /// <typeparam name="T">The scenario result.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The captured result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> action)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var previousBrowserFactory = PresentationRuntime.BrowserBackendFactory;
        var previousExitCode = Environment.ExitCode;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Application publication field is missing.");
        var previousApplication = currentField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                PresentationRuntime.HostFactory = new TestHostFactory();
                PresentationRuntime.BrowserBackendFactory = null;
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
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            PresentationRuntime.BrowserBackendFactory = previousBrowserFactory;
            currentField.SetValue(null, previousApplication);
            Environment.ExitCode = previousExitCode;
        }
    }

    /// <summary>Creates frame hosts without native rendering.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new TestHost();
    }

    /// <summary>Records window lifetime without drawing browsers.</summary>
    private sealed class TestHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the host cleanup observer.</summary>
        internal Action? BeforeDispose { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Dispose()
        {
            BeforeDispose?.Invoke();
            IsOpen = false;
        }
    }
}
