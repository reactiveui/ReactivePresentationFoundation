// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Verifies composed dialog callbacks preserve browser ownership.</content>
public sealed partial class TUnitBrowserLifetimeTests
{
    /// <summary>Nested backend callbacks cannot release the outer presentation guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogCallbackRejectsReentryAndPreservesOuterGuard()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            var nested = false;
            var innerRejected = false;
            var disposalRejected = false;
            browser.SetBrowserDialogHandler(request =>
            {
                if (nested)
                {
                    return new(true);
                }

                nested = true;
                try
                {
                    _ = backend.DialogHandler?.Invoke(request);
                }
                catch (InvalidOperationException)
                {
                    innerRejected = true;
                }

                try
                {
                    browser.Dispose();
                }
                catch (InvalidOperationException)
                {
                    disposalRejected = true;
                }

                return new(true);
            });
            _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
            var before = backend.DisposeCount;
            browser.Dispose();
            return (innerRejected, disposalRejected, before, backend.DisposeCount);
        });
        await Assert.That(result.innerRejected).IsTrue();
        await Assert.That(result.disposalRejected).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Rejects callback disposal before the frontend releases its backend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogCallbackCannotDisposeFrontend()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            browser.SetBrowserDialogHandler(_ =>
            {
                browser.Dispose();
                return new(true);
            });
            var rejected = false;
            try
            {
                _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            var before = backend.DisposeCount;
            browser.Dispose();
            return (Rejected: rejected, Before: before, After: backend.DisposeCount);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Before).IsEqualTo(0);
        await Assert.That(result.After).IsEqualTo(1);
    }

    /// <summary>Rejects reentrant navigation and resets the guard after presentation fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogCallbackCannotNavigateAndGuardResetsAfterFailure()
    {
        var result = await OnUiThread(static () =>
        {
            using var browser = new WebBrowser();
            var backend = new TestBrowserBackend();
            browser.AttachBackend(backend);
            browser.SetBrowserDialogHandler(_ =>
            {
                browser.Navigate("https://example.test/reentrant");
                return new(true);
            });
            var rejected = false;
            try
            {
                _ = backend.DialogHandler?.Invoke(new(BrowserDialogKind.Confirm, "test", string.Empty));
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            var before = backend.PendingRequest;
            browser.SetBrowserDialogHandler(null);
            browser.Navigate("https://example.test/after-dialog");
            return (Rejected: rejected, Before: before, After: backend.PendingRequest?.Uri, Cleared: backend.DialogHandler is null);
        });
        await Assert.That(result.Rejected).IsTrue();
        await Assert.That(result.Before).IsNull();
        await Assert.That(result.After).IsEqualTo(new("https://example.test/after-dialog"));
        await Assert.That(result.Cleared).IsTrue();
    }
}
