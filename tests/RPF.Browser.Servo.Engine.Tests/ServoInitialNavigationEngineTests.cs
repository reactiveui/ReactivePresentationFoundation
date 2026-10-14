// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Distinguishes native startup from legitimate blank-document navigation.</summary>
[NotInParallel]
public sealed class ServoInitialNavigationEngineTests
{
    /// <summary>The URI shared by startup and explicit blank navigations.</summary>
    private const string BlankAddress = "about:blank";

    /// <summary>The function evaluating read-only document predicates.</summary>
    private const string EvaluationFunction = "eval";

    /// <summary>The marker identifying the startup document.</summary>
    private const string MarkDocument = "globalThis.rpfInitialDocument=true;true";

    /// <summary>The predicate identifying the marked document.</summary>
    private const string IsMarked = "globalThis.rpfInitialDocument===true";

    /// <summary>The predicate identifying the completely loaded fresh blank document.</summary>
    private const string FreshComplete = "document.readyState==='complete'&&globalThis.rpfInitialDocument!==true";

    /// <summary>The bounded native operation duration.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The native completion notification value.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>An explicit blank load never completes on the engine's startup document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitBlankNavigationCompletesOnFreshDocument()
    {
        var result = await ServoEngineThread.InvokeAsync(ReadExplicitBlank);
        await Assert.That(result.Source).IsEqualTo(new(BlankAddress));
        await Assert.That(result.Completed).IsEqualTo(1);
        await Assert.That(result.Navigated).IsEqualTo(1);
        await Assert.That(result.CompletedOnStartup).IsFalse();
    }

    /// <summary>Blank page navigation remains cancelable before and after a host navigation.</summary>
    /// <param name="hostNavigation">Whether a host document was loaded first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PageBlankNavigationRemainsCancelable(bool hostNavigation)
    {
        var result = await ServoEngineThread.InvokeAsync(() => ReadCanceledBlank(hostNavigation));
        await Assert.That(result.Proposed).IsEqualTo(new(BlankAddress));
        await Assert.That(result.Unchanged).IsTrue();
        await Assert.That(result.Marked).IsTrue();
    }

    /// <summary>Observes real document identity during explicit blank completion.</summary>
    /// <returns>The committed document and lifecycle counts.</returns>
    private static (Uri? Source, int Completed, int Navigated, bool CompletedOnStartup) ReadExplicitBlank()
    {
        using var backend = CreateBackend();
        _ = backend.InvokeScript(EvaluationFunction, [MarkDocument]);
        var completed = 0;
        var navigated = 0;
        var completedOnStartup = false;
        backend.Navigated += (_, _) => ++navigated;
        backend.LoadCompleted += (_, _) =>
        {
            ++completed;
            completedOnStartup |= backend.InvokeScript(EvaluationFunction, [IsMarked]) is true;
        };
        backend.Navigate(new(new(BlankAddress), null, null, null));
        PumpUntil(backend, () => completed > 0);
        PumpUntil(backend, () => backend.InvokeScript(EvaluationFunction, [FreshComplete]) is true);
        backend.Pump();
        return (backend.Source, completed, navigated, completedOnStartup);
    }

    /// <summary>Cancels an actual script navigation while retaining the existing document.</summary>
    /// <param name="hostNavigation">Whether the document came from a host request.</param>
    /// <returns>The proposed URI and retained document state.</returns>
    private static (Uri? Proposed, bool Unchanged, bool Marked) ReadCanceledBlank(bool hostNavigation)
    {
        using var backend = CreateBackend();
        if (hostNavigation)
        {
            var completed = false;
            backend.LoadCompleted += (_, _) => completed = true;
            backend.NavigateToString("<!doctype html><script>globalThis.rpfInitialDocument=true</script>");
            PumpUntil(backend, () => completed);
        }
        else
        {
            PumpUntil(backend, () => backend.InvokeScript(EvaluationFunction, ["document.readyState==='complete'"]) is true);
            backend.Pump();
            _ = backend.InvokeScript(EvaluationFunction, [MarkDocument]);
        }

        var original = backend.Source;
        Uri? proposed = null;
        backend.Navigating += (_, args) =>
        {
            proposed = args.Uri;
            args.Cancel = true;
        };
        _ = backend.InvokeScript(EvaluationFunction, [$"location.href='{BlankAddress}';true"]);
        PumpUntil(backend, () => proposed is not null);
        backend.Pump();
        return (proposed, Equals(original, backend.Source), backend.InvokeScript(EvaluationFunction, [IsMarked]) is true);
    }

    /// <summary>Creates the actual native provider selected by the engine fixture environment.</summary>
    /// <returns>The owned provider.</returns>
    private static ServoBrowserBackend CreateBackend()
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        var session = new ServoBrowserSession(engine, 1, 1);
        ServoBrowserBackend? backend = null;
        try
        {
            backend = new(session);
            var started = Stopwatch.GetTimestamp();
            Uri startupUri = new(BlankAddress);
            while (session.NativeLoadStatus != CompletedLoadStatus || session.CurrentUri != startupUri)
            {
                if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(TimeoutSeconds))
                {
                    throw new TimeoutException("The real startup blank document did not finish loading.");
                }

                // Keep startup notices in the backend queue for its navigation drain.
                session.Pump();
                _ = Thread.Yield();
            }

            return backend;
        }
        catch
        {
            if (backend is null)
            {
                session.Dispose();
            }
            else
            {
                backend.Dispose();
            }

            throw;
        }
    }

    /// <summary>Pumps until the bounded real document transition occurs.</summary>
    /// <param name="backend">The actual native provider.</param>
    /// <param name="predicate">The observable completion predicate.</param>
    private static void PumpUntil(ServoBrowserBackend backend, Func<bool> predicate)
    {
        var started = Stopwatch.GetTimestamp();
        while (!predicate())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(TimeoutSeconds))
            {
                throw new TimeoutException("The real blank-document navigation did not finish.");
            }

            backend.Pump();
            _ = Thread.Yield();
        }
    }
}
