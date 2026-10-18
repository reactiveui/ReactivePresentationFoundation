// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the writing completion data contract without a writing backend.</summary>
public sealed class WritingCompletedEventArgsTests
{
    /// <summary>All status combinations preserve the BCL completion payload without validation.</summary>
    /// <param name="cancelled">The cancellation flag.</param>
    /// <param name="hasError">Whether an error is supplied.</param>
    /// <param name="hasState">Whether user state is supplied.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task PreservesCompletionPayload(bool cancelled, bool hasError, bool hasState)
    {
        Exception? error = hasError ? new InvalidOperationException("writing failed") : null;
        object? state = hasState ? new object() : null;
        AsyncCompletedEventArgs value = new WritingCompletedEventArgs(cancelled, state!, error!);

        await Assert.That(value.Cancelled).IsEqualTo(cancelled);
        await Assert.That(ReferenceEquals(value.Error, error)).IsTrue();
        await Assert.That(ReferenceEquals(value.UserState, state)).IsTrue();
    }

    /// <summary>A typed handler preserves sender and completion payload identity, including null sender.</summary>
    /// <param name="nullSender">Whether sender is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypedHandlerPreservesIdentity(bool nullSender)
    {
        object? sender = nullSender ? null : new object();
        var args = new WritingCompletedEventArgs(false, null!, null!);
        object? observedSender = new();
        WritingCompletedEventArgs? observedArgs = null;
        var calls = 0;
        WritingCompletedEventHandler handler = ObserveCompletion;
        handler(sender!, args);

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(observedSender, sender)).IsTrue();
        await Assert.That(ReferenceEquals(observedArgs, args)).IsTrue();

        void ObserveCompletion(object? source, WritingCompletedEventArgs? completion)
        {
            observedSender = source;
            observedArgs = completion;
            calls++;
        }
    }
}
