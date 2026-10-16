// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks real Servo simple-dialog responses during synchronous evaluation.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The five dialogs issued by the combined synchronous fixture.</summary>
    private const int ExpectedDialogCalls = 5;

    /// <summary>Verifies unhandled alerts finish and confirms and prompts cancel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnhandledDialogsCompleteWithSafeDefaults()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
            Evaluate(session, "alert('unhandled'); !confirm('unhandled') && prompt('unhandled') === null").Boolean));
        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies prompt Unicode, NUL, empty acceptance, and cancellation remain distinct.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SynchronousDialogsPreservePromptAnswers()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
        {
            var calls = 0;
            session.DialogHandler = request =>
            {
                ++calls;
                return request.Message switch
                {
                    "unicode" => new(true, "héllo\0世界😀"),
                    "empty" => new(true, string.Empty),
                    "cancel" => new(false),
                    _ => new(true),
                };
            };
            var text = Evaluate(session, "alert('ack'); confirm('yes') + '|' + prompt('unicode','default') + '|' + (prompt('empty') === '') + '|' + (prompt('cancel') === null)").Text;
            return (Text: text, Calls: calls);
        }));
        await Assert.That(result.Text).IsEqualTo("true|héllo\0世界😀|true|true");
        await Assert.That(result.Calls).IsEqualTo(ExpectedDialogCalls);
    }

    /// <summary>Verifies an adopted view owns its own handler and can outlive its parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdoptedChildDialogsRemainIndependentAfterParentDisposal()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static parent =>
        {
            parent.AllowNewWindows = true;
            parent.DialogHandler = static _ => new(true, "parent");
            _ = Evaluate(parent, "window.open('about:blank'); true");
            using var child = TakePopup(parent);
            WaitForChild(parent, child);
            var before = Evaluate(child, "prompt('default') === null").Boolean;
            child.DialogHandler = static _ => new(true, "child");
            parent.Dispose();
            return (Default: before, Answer: Evaluate(child, "prompt('answer')").Text);
        }));
        await Assert.That(result.Default).IsTrue();
        await Assert.That(result.Answer).IsEqualTo("child");
    }

    /// <summary>Verifies failed dialog presentation releases the responder and the session can evaluate again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowingDialogHandlerCancelsAndReleasesResponder()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
        {
            session.DialogHandler = static _ => throw new InvalidOperationException("presenter failed");
            var failed = false;
            try
            {
                _ = Evaluate(session, "confirm('fail')");
            }
            catch (InvalidOperationException error)when (error.Message == "presenter failed")
            {
                failed = true;
            }

            session.DialogHandler = null;
            return (Failed: failed, Answer: Evaluate(session, "6 * 7").Number);
        }));
        await Assert.That(result.Failed).IsTrue();
        await Assert.That(result.Answer).IsEqualTo(ExpectedAnswer);
    }
}
