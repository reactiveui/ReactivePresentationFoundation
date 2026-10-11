// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies optional shared native runtime ownership.</summary>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>The view and runtime failures expected during isolated cleanup.</summary>
    private const int ExpectedCleanupFailures = 2;

    /// <summary>Closing a window leaves its runtime available until application shutdown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCloseRetainsSharedRuntimeUntilApplicationShutdown()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var runtime = new TestRuntime();
            var backend = new RuntimeBrowserBackend { RuntimeLifetime = runtime };
            browser.AttachBackend(backend);
            var window = new Window { Content = browser };
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = window, ShutdownMode = ShutdownMode.OnExplicitShutdown });
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            window.Close();
            var beforeShutdown = runtime.ShutdownCount;
            session.Shutdown(0);
            session.Dispose();
            return (beforeShutdown, runtime.ShutdownCount, backend.DisposeCount);
        });
        await Assert.That(result.beforeShutdown).IsEqualTo(0);
        await Assert.That(result.ShutdownCount).IsEqualTo(1);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Shared identities are finalized once after every initialized view is released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownDeduplicatesRuntimeIdentityAfterAllViews()
    {
        var result = await OnUiThread(static () =>
        {
            using var first = new WebBrowser();
            using var second = new WebBrowser();
            var identity = new object();
            var runtime = new TestRuntime { Identity = identity };
            var duplicate = new TestRuntime { Identity = identity };
            var firstBackend = new RuntimeBrowserBackend { RuntimeLifetime = runtime };
            var secondBackend = new RuntimeBrowserBackend { RuntimeLifetime = duplicate };
            var releasedBeforeShutdown = false;
            var application = new Application { MainWindow = new() };
            runtime.OnShutdown = () =>
            {
                releasedBeforeShutdown = firstBackend.DisposeCount == 1 && secondBackend.DisposeCount == 1;
                application.Shutdown();
            };
            first.AttachBackend(firstBackend);
            second.AttachBackend(secondBackend);
            using var session = PresentationRuntime.StartExternalApplication(application);
            session.Shutdown(0);
            return (releasedBeforeShutdown, runtime.ShutdownCount, Duplicate: duplicate.ShutdownCount);
        });
        await Assert.That(result.releasedBeforeShutdown).IsTrue();
        await Assert.That(result.ShutdownCount).IsEqualTo(1);
        await Assert.That(result.Duplicate).IsEqualTo(0);
    }

    /// <summary>Failed view disposal blocks only its runtime while other cleanup continues.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedViewBlocksItsRuntimeButContinuesOtherCleanup()
    {
        var result = await OnUiThread(static () =>
        {
            using var first = new WebBrowser();
            using var second = new WebBrowser();
            var blocked = new TestRuntime();
            var released = new TestRuntime { ThrowOnShutdown = true };
            first.AttachBackend(new RuntimeBrowserBackend { RuntimeLifetime = blocked, ThrowOnDispose = true });
            second.AttachBackend(new RuntimeBrowserBackend { RuntimeLifetime = released });
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = new() });
            var errors = 0;
            try
            {
                session.Shutdown(0);
            }
            catch (AggregateException exception)
            {
                errors = exception.Flatten().InnerExceptions.Count;
            }

            return (errors, Blocked: blocked.ShutdownCount, Released: released.ShutdownCount);
        });
        await Assert.That(result.errors).IsEqualTo(ExpectedCleanupFailures);
        await Assert.That(result.Blocked).IsEqualTo(0);
        await Assert.That(result.Released).IsEqualTo(1);
    }

    /// <summary>A configured but unused factory never creates a browser or runtime.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnusedFactoryDoesNotInitializeRuntime()
    {
        var count = await OnUiThread(static () =>
        {
            var factory = new UnusedRuntimeFactory();
            PresentationRuntime.BrowserBackendFactory = factory;
            using var browser = new WebBrowser();
            using var session = PresentationRuntime.StartExternalApplication(new Application { MainWindow = new() });
            session.Shutdown(0);
            return factory.CreateCount;
        });
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Records shared runtime cleanup independently of backend state.</summary>
    private sealed class TestRuntime : IBrowserRuntimeLifetime
    {
        /// <inheritdoc/>
        public object Identity { get; set; } = new();

        /// <summary>Gets the final shutdown count.</summary>
        internal int ShutdownCount { get; private set; }

        /// <summary>Gets or sets the shutdown observer.</summary>
        internal Action? OnShutdown { get; set; }

        /// <summary>Gets or sets whether runtime cleanup fails.</summary>
        internal bool ThrowOnShutdown { get; set; }

        /// <inheritdoc/>
        public void Shutdown()
        {
            ShutdownCount++;
            OnShutdown?.Invoke();
            if (!ThrowOnShutdown)
            {
                return;
            }

            throw new InvalidOperationException("Test runtime cleanup failed.");
        }
    }

    /// <summary>Counts lazy backend initialization without loading an engine.</summary>
    private sealed class UnusedRuntimeFactory : IBrowserBackendFactory
    {
        /// <summary>Gets the initialized backend count.</summary>
        internal int CreateCount { get; private set; }

        /// <inheritdoc/>
        public IBrowserBackend CreateBackend()
        {
            CreateCount++;
            return new RuntimeBrowserBackend();
        }
    }
}
