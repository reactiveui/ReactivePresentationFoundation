// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Checks native failures survive secondary retirement and optional metadata failures.</summary>
public sealed class ViewportCleanupFailureTests
{
    /// <summary>Defines the failed target retirement and its successful disposal retry.</summary>
    private const int MinimumRetirementAttempts = 2;

    /// <summary>Checks real submitted native readback failures preserve their identity through failed cleanup.</summary>
    /// <param name="unreadableData">Whether the primary exception rejects optional diagnostic access.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task NativeReadbackFailureSurvivesRetirementFailure(bool unreadableData) => CheckFailure(false, unreadableData);

    /// <summary>Checks real native preparation failures preserve their identity through failed cleanup.</summary>
    /// <param name="unreadableData">Whether the primary exception rejects optional diagnostic access.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task NativePreparationFailureSurvivesRetirementFailure(bool unreadableData) => CheckFailure(true, unreadableData);

    /// <summary>Runs a public provider request with genuine injected native primary and cleanup failures.</summary>
    /// <param name="preparation">Whether camera preparation fails before submission instead of native readback.</param>
    /// <param name="unreadableData">Whether optional metadata access itself fails.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckFailure(bool preparation, bool unreadableData)
    {
        InvalidOperationException primary = unreadableData ? new UnannotatableFailure() : new InvalidOperationException("Original native operation failed.");
        var cleanup = new InvalidOperationException("Native target retirement failed.");
        using var native = new TestNativeApi { RetirementFailure = cleanup };
        var readbacks = 0;
        native.ReadbackReady = _ => Interlocked.Increment(ref readbacks) == 1;
        if (preparation)
        {
            native.CameraFailure = primary;
        }
        else
        {
            native.ReadbackFailure = primary;
        }

        await using var provider = new RustViewportProvider(() => native);
        var source = TestViewport.Source(TestViewport.Create());
        Exception? observed = null;
        TestViewport.WaitUntil(() =>
        {
            try
            {
                provider.AcquireFrame(source, 1, 1)?.Dispose();
                return false;
            }
            catch (InvalidOperationException error)
            {
                observed = error;
                return true;
            }
        });

        var attemptedBeforeDisposal = native.RetirementAttempts;
        provider.Dispose();
        TestViewport.WaitUntil(() => provider.ActiveNativeClientThreads == 0);
        await Assert.That(ReferenceEquals(observed, primary)).IsTrue();
        await Assert.That(attemptedBeforeDisposal >= 1).IsTrue();
        await Assert.That(native.RetirementAttempts >= MinimumRetirementAttempts).IsTrue();
        await Assert.That(native.DestroyedContexts).IsEqualTo(1);
        await Assert.That(native.ReleasedFrames).IsEqualTo(native.RenderCalls);
        await Assert.That(preparation ? native.RenderCalls == 0 : native.RenderCalls > 0).IsTrue();
        if (unreadableData)
        {
            return;
        }

        await Assert.That(ReferenceEquals(primary.Data["ViewportRetirementError"], cleanup)).IsTrue();
    }

    /// <summary>Rejects optional metadata without changing the primary native operation failure.</summary>
    private sealed class UnannotatableFailure : InvalidOperationException
    {
        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        public UnannotatableFailure()
            : base("Original native failure has inaccessible optional metadata.")
        {
        }

        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        /// <param name="message">The original failure message.</param>
        public UnannotatableFailure(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="UnannotatableFailure"/> class.</summary>
        /// <param name="message">The original failure message.</param>
        /// <param name="innerException">The causal native failure.</param>
        public UnannotatableFailure(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        /// <inheritdoc/>
        public override System.Collections.IDictionary Data => throw new InvalidOperationException("Optional native failure metadata cannot be read.");
    }
}
