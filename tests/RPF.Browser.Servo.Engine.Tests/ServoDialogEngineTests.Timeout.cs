// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Checks that a dialog response does not consume JavaScript execution time.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The owner-loop execution budget outside presentation.</summary>
    private const int DialogScriptBudgetMilliseconds = 2_000;

    /// <summary>A simulated human response exceeding the script budget.</summary>
    private const int DialogResponseDelayMilliseconds = 2_250;

    /// <summary>The two confirmations evaluated by the scenario.</summary>
    private const int TimedDialogCallCount = 2;

    /// <summary>Verifies repeated user response waits are excluded from synchronous evaluation deadlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogPresentationTimeDoesNotConsumeScriptBudget()
    {
        var result = await ServoEngineThread.InvokeAsync(static () =>
        {
            var clock = new DialogTimeProvider();
            return WithFixture(
                session =>
                {
                    var calls = 0;
                    session.DialogHandler = _ =>
                    {
                        ++calls;
                        clock.Advance(TimeSpan.FromMilliseconds(DialogResponseDelayMilliseconds));
                        return new(true);
                    };
                    var answer = session.EvaluateJavaScript("confirm('first') && confirm('second')", TimeSpan.FromMilliseconds(DialogScriptBudgetMilliseconds));
                    return (Answer: answer.Boolean, Calls: calls);
                },
                clock);
        });
        await Assert.That(result.Answer).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(TimedDialogCallCount);
    }

    /// <summary>Advances response time while retaining real deadlines for native work.</summary>
    private sealed class DialogTimeProvider : TimeProvider
    {
        /// <summary>The additional elapsed owner-thread response time.</summary>
        private long _offset;

        /// <inheritdoc/>
        public override long TimestampFrequency => Stopwatch.Frequency;

        /// <inheritdoc/>
        public override long GetTimestamp() => Stopwatch.GetTimestamp() + _offset;

        /// <summary>Advances only the simulated response duration.</summary>
        /// <param name="duration">The elapsed response time.</param>
        internal void Advance(TimeSpan duration) => _offset += checked((long)(duration.TotalSeconds * TimestampFrequency));
    }
}
