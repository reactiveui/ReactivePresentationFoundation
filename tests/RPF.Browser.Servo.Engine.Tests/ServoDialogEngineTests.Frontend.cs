// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks public browser dialog hooks through the real Servo backend.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The plain default text for public prompt scenarios.</summary>
    private const string FrontendPromptDefault = "default";

    /// <summary>Verifies public handlers preserve prompt data and clearing them restores cancellation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetBrowserDialogHandlerPreservesPromptDataAndClearsHandler()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithPublicDialogBrowser(static browser =>
        {
            BrowserDialogRequest? captured = null;
            var calls = 0;
            var ownerThread = Environment.CurrentManagedThreadId;
            var handlerOnOwnerThread = false;
            browser.SetBrowserDialogHandler(request =>
            {
                captured = request;
                ++calls;
                handlerOnOwnerThread = Environment.CurrentManagedThreadId == ownerThread;
                return new(true, "héllo\0世界😀");
            });
            var answer = browser.InvokeScript("ask", ["message\0世界", "default\0😀"]);
            browser.SetBrowserDialogHandler(static _ => new(true, string.Empty));
            var empty = browser.InvokeScript("ask", ["empty", FrontendPromptDefault]);
            browser.SetBrowserDialogHandler(null);
            var canceled = browser.InvokeScript("ask", ["cancel", FrontendPromptDefault]);
            return (Request: captured, Calls: calls, OnOwnerThread: handlerOnOwnerThread, Answer: answer, Empty: empty, Canceled: canceled);
        }));
        var request = await Assert.That(result.Request).IsNotNull();
        await Assert.That(request.Kind).IsEqualTo(BrowserDialogKind.Prompt);
        await Assert.That(request.Message).IsEqualTo("message\0世界");
        await Assert.That(request.DefaultValue).IsEqualTo("default\0😀");
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.OnOwnerThread).IsTrue();
        await Assert.That(result.Answer).IsEqualTo("héllo\0世界😀");
        await Assert.That(result.Empty).IsEqualTo(string.Empty);
        await Assert.That(result.Canceled).IsNull();
    }

    /// <summary>Verifies public disposal is rejected during a real dialog and the browser recovers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetBrowserDialogHandlerRejectsDisposalAndReleasesFrontendGuard()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithPublicDialogBrowser(static browser =>
        {
            browser.SetBrowserDialogHandler(_ =>
            {
                browser.Dispose();
                return new(true, "unreachable");
            });
            InvalidOperationException? failure = null;
            try
            {
                _ = browser.InvokeScript("ask", ["dispose", FrontendPromptDefault]);
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }

            browser.SetBrowserDialogHandler(static _ => new(true, "recovered"));
            return (Failure: failure, Answer: browser.InvokeScript("ask", ["after", FrontendPromptDefault]));
        }));
        var failure = await Assert.That(result.Failure).IsNotNull();
        await Assert.That(failure.Message).IsEqualTo("The browser is presenting a script dialog.");
        await Assert.That(result.Answer).IsEqualTo("recovered");
    }

    /// <summary>Owns a public browser and its real backend on the persistent engine thread.</summary>
    /// <typeparam name="T">The type returned by the browser operation.</typeparam>
    /// <param name="operation">The public browser scenario.</param>
    /// <returns>The result captured before the public browser is disposed.</returns>
    private static T WithPublicDialogBrowser<T>(Func<System.Windows.Controls.WebBrowser, T> operation)
    {
        var engine = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute real Servo engine library path.");
        }

        using var backend = new ServoBrowserBackendFactory(engine).CreateBackend();
        using var browser = new System.Windows.Controls.WebBrowser();
        browser.AttachBackend(backend);
        browser.Measure(new(ViewportSize, ViewportSize));
        browser.Arrange(new(0, 0, ViewportSize, ViewportSize));
        var loaded = false;
        browser.LoadCompleted += (_, _) => loaded = true;
        browser.NavigateToString("<!doctype html><meta charset=utf-8><script>function ask(message,initial){return prompt(message,initial)}</script><body>dialogs</body>");
        var started = Stopwatch.GetTimestamp();
        while (!loaded)
        {
            if (Stopwatch.GetElapsedTime(started).TotalMilliseconds >= TimeoutMilliseconds)
            {
                throw new TimeoutException("The public browser dialog fixture did not finish loading.");
            }

            browser.PumpBrowser();
            Thread.Sleep(PumpIntervalMilliseconds);
        }

        return operation(browser);
    }
}
