// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies JavaScript delivery and rendering against the actual Servo engine.</summary>
[NotInParallel]
public sealed class ServoScriptingEngineTests
{
    /// <summary>The required real engine path variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The physical viewport side length.</summary>
    private const int ViewportSize = 64;

    /// <summary>The bounded engine transition timeout.</summary>
    private const int TimeoutMilliseconds = 30_000;

    /// <summary>The test-only event loop polling interval.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The sampled physical pixel coordinate.</summary>
    private const int SampleCoordinate = 32;

    /// <summary>The number of channels per RGBA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The blue channel offset.</summary>
    private const int BlueOffset = 2;

    /// <summary>The alpha channel offset.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The expected Unicode string including an embedded NUL.</summary>
    private const string UnicodeResult = "héllo\0世界😀";

    /// <summary>The expected numeric script result.</summary>
    private const double ExpectedNumber = 42.25;

    /// <summary>The result of the request after cancellation.</summary>
    private const int FollowingNumber = 456;

    /// <summary>Verifies primitive kinds and lossless Unicode result delivery.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task PrimitiveScriptsPreserveKindsAndPayloads()
    {
        var tasks = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, _) =>
        {
            Task<ServoScriptValue>[] results =
            [
                session.EvaluateJavaScriptAsync("undefined"),
                session.EvaluateJavaScriptAsync("null"),
                session.EvaluateJavaScriptAsync("true"),
                session.EvaluateJavaScriptAsync("false"),
                session.EvaluateJavaScriptAsync("42.25"),
                session.EvaluateJavaScriptAsync("'héllo\\u0000世界😀'")
            ];
            PumpUntil(session, () => Array.TrueForAll(results, static task => task.IsCompleted));
            return results;
        }));
        var values = await Task.WhenAll(tasks);
        await Assert.That(values[0].Kind).IsEqualTo(ServoScriptValueKind.Undefined);
        await Assert.That(values[1].Kind).IsEqualTo(ServoScriptValueKind.Null);
        await Assert.That(values[2].Kind).IsEqualTo(ServoScriptValueKind.Boolean);
        await Assert.That(values[2].Boolean).IsTrue();
        await Assert.That(values[3].Kind).IsEqualTo(ServoScriptValueKind.Boolean);
        await Assert.That(values[3].Boolean).IsFalse();
        await Assert.That(values[4].Kind).IsEqualTo(ServoScriptValueKind.Number);
        await Assert.That(values[4].Number).IsEqualTo(ExpectedNumber);
        await Assert.That(values[5].Kind).IsEqualTo(ServoScriptValueKind.Text);
        await Assert.That(values[5].Text).IsEqualTo(UnicodeResult);
        await Assert.That(values[5].Text.Length).IsEqualTo(UnicodeResult.Length);
    }

    /// <summary>Verifies real exception, syntax error and composite result failures.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task ScriptErrorsAndCompositeResultsFaultExplicitly()
    {
        var tasks = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, _) =>
        {
            Task<ServoScriptValue>[] results =
            [
                session.EvaluateJavaScriptAsync("throw new Error('real-script-failure')"),
                session.EvaluateJavaScriptAsync("const = ;"),
                session.EvaluateJavaScriptAsync("[1, 2]"),
                session.EvaluateJavaScriptAsync("({ answer: 42 })")
            ];
            PumpUntil(session, () => Array.TrueForAll(results, static task => task.IsCompleted));
            return results;
        }));
        await Assert.That(async () => await tasks[0]).Throws<InvalidOperationException>();
        await Assert.That(async () => await tasks[1]).Throws<InvalidOperationException>();
        await Assert.That(async () => await tasks[2]).Throws<NotSupportedException>();
        await Assert.That(async () => await tasks[3]).Throws<NotSupportedException>();
    }

    /// <summary>Verifies that DOM mutation produces a fresh real green RGBA frame.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task ScriptDomMutationProducesNewFrame()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, _) =>
        {
            var red = session.LastFrame ?? throw new InvalidOperationException("The loaded fixture has no frame.");
            var result = session.EvaluateJavaScriptAsync("document.body.style.background = '#00ff00'; document.documentElement.style.background = '#00ff00'; true");
            PumpUntil(session, () => result.IsCompleted && session.LastFrame is { } frame && frame.Sequence > red.Sequence && ReadPixel(frame) == SKColors.Lime);
            return (Result: result, Red: red, Green: session.LastFrame ?? throw new InvalidOperationException("The mutation produced no frame."));
        }));
        var value = await snapshot.Result;
        await Assert.That(value.Boolean).IsTrue();
        await Assert.That(ReadPixel(snapshot.Red)).IsEqualTo(SKColors.Red);
        await Assert.That(ReadPixel(snapshot.Green)).IsEqualTo(SKColors.Lime);
        await Assert.That(snapshot.Green.Sequence).IsGreaterThan(snapshot.Red.Sequence);
    }

    /// <summary>Verifies cancellation before pumping and subsequent mailbox use.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task CancellationBeforePumpPrunesAndContinues()
    {
        var snapshot = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, _) =>
        {
            using var cancellation = new CancellationTokenSource();
            var canceled = session.EvaluateJavaScriptAsync("123", cancellation.Token);
            cancellation.Cancel();
            var canceledBeforePump = canceled.IsCanceled;
            session.Pump();
            var next = session.EvaluateJavaScriptAsync("456");
            PumpUntil(session, () => next.IsCompleted);
            return (Canceled: canceled, CanceledBeforePump: canceledBeforePump, Next: next);
        }));
        await Assert.That(snapshot.CanceledBeforePump).IsTrue();
        await Assert.That(async () => await snapshot.Canceled).Throws<TaskCanceledException>();
        await Assert.That((await snapshot.Next).Number).IsEqualTo(FollowingNumber);
    }

    /// <summary>Verifies accepted navigation invalidates a request before result delivery.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task AcceptedNavigationFaultsPendingScript()
    {
        var task = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, second) =>
        {
            var pending = session.EvaluateJavaScriptAsync("123");
            session.Load(second);
            PumpUntil(session, () => pending.IsCompleted);
            return pending;
        }));
        await Assert.That(async () => await task).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies disposal faults a request before result delivery.</summary>
    /// <returns>The asynchronous test assertions.</returns>
    [Test]
    public async Task DisposalFaultsPendingScript()
    {
        var task = await ServoEngineThread.InvokeAsync(static () => WithFixture(static (session, _) =>
        {
            var pending = session.EvaluateJavaScriptAsync("123");
            session.Dispose();
            return pending;
        }));
        await Assert.That(task.IsCompleted).IsTrue();
        await Assert.That(async () => await task).Throws<ObjectDisposedException>();
    }

    /// <summary>Loads an isolated real HTML fixture before executing owner-thread operations.</summary>
    /// <typeparam name="T">The immutable scenario result.</typeparam>
    /// <param name="operation">The native operations to execute after load.</param>
    /// <returns>The scenario result.</returns>
    private static T WithFixture<T>(Func<ServoBrowserSession, Uri, T> operation)
    {
        var engine = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(engine) || !Path.IsPathFullyQualified(engine))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the real extension-enabled Servo engine library.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-servo-scripting-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var first = Path.Combine(directory, "first.html");
        var second = Path.Combine(directory, "second.html");
        try
        {
            const string page = "<!doctype html><html><head><meta charset=\"utf-8\"><style>html,body{margin:0;width:100%;height:100%;background:#ff0000}</style></head><body></body></html>";
            File.WriteAllText(first, page);
            File.WriteAllText(second, page);
            using var session = new ServoBrowserSession(engine, ViewportSize, ViewportSize);
            var uri = new Uri(first);
            session.Load(uri);
            PumpUntil(session, () => session.CurrentUri == uri && session.LastFrame is { } frame && ReadPixel(frame) == SKColors.Red);
            return operation(session, new(second));
        }
        finally
        {
            File.Delete(first);
            File.Delete(second);
            Directory.Delete(directory);
        }
    }

    /// <summary>Pumps real engine work until a bounded completion condition succeeds.</summary>
    /// <param name="session">The owner-thread session.</param>
    /// <param name="completed">The synchronous completion condition.</param>
    private static void PumpUntil(ServoBrowserSession session, Func<bool> completed)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            session.Pump();
            if (completed())
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException("The real Servo scripting transition did not complete within 30 seconds.");
    }

    /// <summary>Reads the sampled pixel from an independently owned frame.</summary>
    /// <param name="frame">The real RGBA frame.</param>
    /// <returns>The sampled RGBA color.</returns>
    private static SKColor ReadPixel(ServoFrame frame)
    {
        var pixels = new byte[frame.ByteLength];
        frame.CopyPixels(pixels);
        var index = checked(((SampleCoordinate * frame.Width) + SampleCoordinate) * BytesPerPixel);
        return new(pixels[index], pixels[index + 1], pixels[index + BlueOffset], pixels[index + AlphaOffset]);
    }
}
