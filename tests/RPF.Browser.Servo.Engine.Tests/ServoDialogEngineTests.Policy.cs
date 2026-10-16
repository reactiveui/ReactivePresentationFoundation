// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <content>Verifies owner-thread reactive dialog policy changes.</content>
public sealed partial class ServoPopupEngineTests
{
    /// <summary>The initial, enabled and disabled policy states.</summary>
    private const int ExpectedDialogStateCount = 3;

    /// <summary>Verifies policy observation emits the initial value and distinct changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogHandlingStatesPublishDistinctOwnerThreadChanges()
    {
        var values = await ServoEngineThread.InvokeAsync(static () => WithFixture(static session =>
        {
            var observer = new DialogPolicyObserver();
            using var subscription = session.DialogHandlingStates.Subscribe(observer);
            session.DialogHandler = static _ => new(true);
            session.DialogHandler = static _ => new(false);
            session.DialogHandler = null;
            return observer.Values.ToArray();
        }));
        await Assert.That(values.Length).IsEqualTo(ExpectedDialogStateCount);
        await Assert.That(values[0]).IsFalse();
        await Assert.That(values[1]).IsTrue();
        await Assert.That(values[^1]).IsFalse();
    }

    /// <summary>Records synchronous policy notifications for this scenario.</summary>
    private sealed class DialogPolicyObserver : IObserver<bool>
    {
        /// <summary>Gets the recorded states.</summary>
        internal List<bool> Values { get; } = [];

        /// <inheritdoc/>
        public void OnNext(bool value) => Values.Add(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw new InvalidOperationException("Dialog policy observation failed.", error);

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}
