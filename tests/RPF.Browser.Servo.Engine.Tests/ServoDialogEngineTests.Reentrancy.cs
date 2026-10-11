// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks dialog callback reentrancy and asynchronous pumping.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The owner operations rejected while a presenter is active.</summary>
    private const int ReentrantDialogOperationCount = 4;

    /// <summary>Verifies dialog callbacks cannot navigate, evaluate, pump, or dispose their session.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogHandlerRejectsReentrantSessionOperations()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
        {
            var rejected = 0;
            session.DialogHandler = request =>
            {
                if (request.Kind != RPF.Presentation.BrowserDialogKind.Confirm)
                {
                    throw new InvalidOperationException("The reentrancy fixture must issue a confirm dialog.");
                }

                Action[] operations =
                [
                    session.Pump,
                    session.Dispose,
                    () => session.Load(new("about:blank")),
                    () => _ = session.EvaluateJavaScript("true", TimeSpan.FromMilliseconds(TimeoutMilliseconds)),
                ];
                foreach (var operation in operations)
                {
                    try
                    {
                        operation();
                    }
                    catch (InvalidOperationException)
                    {
                        ++rejected;
                    }
                }

                return new(true);
            };
            var answer = Evaluate(session, "confirm('guard')").Boolean;
            return (Answer: answer, Rejected: rejected);
        }));
        await Assert.That(result.Answer).IsTrue();
        await Assert.That(result.Rejected).IsEqualTo(ReentrantDialogOperationCount);
    }

    /// <summary>Verifies regular pumping presents dialog requests for asynchronous script evaluation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpPresentsDialogForAsynchronousEvaluation()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
        {
            session.DialogHandler = static _ => new(true, "async answer");
            var pending = session.EvaluateJavaScriptAsync("prompt('async')");
            PumpUntil([session], () => pending.IsCompleted);
            return pending;
        }));
        var value = await result;
        await Assert.That(value.Text).IsEqualTo("async answer");
    }
}
