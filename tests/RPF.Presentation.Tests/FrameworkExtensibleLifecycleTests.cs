// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Exercises derived equality and deterministic drawing cleanup through real callers.</summary>
public sealed class FrameworkExtensibleLifecycleTests
{
    /// <summary>The typed, object and generic callers exercised by equality and repeated cleanup.</summary>
    private const int ThreeCallers = 3;

    /// <summary>The initial cleanup attempt followed by one explicit retry.</summary>
    private const int TwoCleanupCalls = 2;

    /// <summary>Typed and generic equality preserve a derived font family's object override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontFamilyTypedObjectAndDefaultComparerHonorDerivedEquality()
    {
        var left = new CustomFontFamily("First font");
        var right = new CustomFontFamily("Different font");
        FontFamily typed = left;
        object boxed = left;
        var typedEqual = typed.Equals(right);
        var objectEqual = boxed.Equals(right);
        var comparerEqual = EqualityComparer<FontFamily>.Default.Equals(left, right);
        var hash = EqualityComparer<FontFamily>.Default.GetHashCode(left);
        var ordinary = new FontFamily("Ordinary");
        var ordinaryEqual = ordinary.Equals(new FontFamily("ORDINARY"));
        var ordinaryUnequal = ordinary.Equals(new FontFamily("Different"));
        await Assert.That(typedEqual && objectEqual && comparerEqual).IsTrue();
        await Assert.That(left.EqualityCalls).IsEqualTo(ThreeCallers);
        await Assert.That(hash).IsEqualTo(CustomFontFamily.SharedHash);
        await Assert.That(left.HashCalls).IsEqualTo(1);
        await Assert.That(ordinaryEqual).IsTrue();
        await Assert.That(ordinaryUnequal).IsFalse();
    }

    /// <summary>A canonical derived base call must not bind an extension that redispatches recursively.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedFontFamilyBaseEqualityDoesNotReenterItsOverride()
    {
        var left = new BaseCallingFontFamily("Family");
        var right = new BaseCallingFontFamily("FAMILY");
        FontFamily typed = left;
        object boxed = left;
        var typedEqual = typed.Equals(right);
        var objectEqual = boxed.Equals(right);
        var comparerEqual = EqualityComparer<FontFamily>.Default.Equals(left, right);
        var expectedHash = right.GetHashCode();
        var actualHash = EqualityComparer<FontFamily>.Default.GetHashCode(left);
        await Assert.That(typedEqual && objectEqual && comparerEqual).IsTrue();
        await Assert.That(left.EqualityCalls).IsEqualTo(ThreeCallers);
        await Assert.That(actualHash).IsEqualTo(expectedHash);
    }

    /// <summary>Close and interface disposal dispatch the derived cleanup while the base closes once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseAndInterfaceDisposeReachDerivedCleanupAndCloseTheBase()
    {
        var context = new CustomContext();
        context.DrawRectangle(null, null, default);
        context.Close();
        ((IDisposable)context).Dispose();
        context.Dispose();
        var calls = context.Calls.ToArray();
        var retainedCount = context.Commands.Count;
        var rejected = CaptureClosedDrawing(context);
        await Assert.That(calls.Length).IsEqualTo(ThreeCallers);
        await Assert.That(calls[0] && calls[1] && calls[2]).IsTrue();
        await Assert.That(retainedCount).IsEqualTo(1);
        await Assert.That(rejected).IsTrue();
    }

    /// <summary>A direct false cleanup path closes drawing without synthesizing a true cleanup call.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FalseCleanupDispatchesTheActualFlagAndRetainsBaseIdempotence()
    {
        var context = new CustomContext();
        context.ReleaseWithoutManagedCleanup();
        var rejected = CaptureClosedDrawing(context);
        context.Dispose();
        var calls = context.Calls.ToArray();
        await Assert.That(calls.Length).IsEqualTo(TwoCleanupCalls);
        await Assert.That(calls[0]).IsFalse();
        await Assert.That(calls[1]).IsTrue();
        await Assert.That(rejected).IsTrue();
    }

    /// <summary>A derived cleanup failure remains visible and does not prevent an explicit later retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedCleanupFailurePreservesIdentityAndLaterBaseCleanupWorks()
    {
        var failure = new InvalidOperationException("Derived cleanup failed before base.");
        var context = new CustomContext { PendingFailure = failure };
        Exception? actual = null;
        try
        {
            context.Close();
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }

        context.DrawRectangle(null, null, default);
        context.Dispose();
        var rejected = CaptureClosedDrawing(context);
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        await Assert.That(context.Calls.Count).IsEqualTo(TwoCleanupCalls);
        await Assert.That(context.Commands.Count).IsEqualTo(1);
        await Assert.That(rejected).IsTrue();
    }

    /// <summary>A real retained commit stays published after invalidation throws and cannot commit twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedCommitFailurePreservesDrawingAndDoesNotRepeatPublication()
    {
        var visual = new DrawingVisual();
        var failure = new InvalidOperationException("Published drawing invalidation failed.");
        var signal = new FailureSignal(failure);
        var brush = new SolidColorBrush(Colors.Red);
        var transaction = visual.RenderOpen();
        transaction.DrawRectangle(brush, null, default);
        visual.Invalidated += signal.Throw;
        Exception? actual = null;
        try
        {
            transaction.Close();
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }
        finally
        {
            visual.Invalidated -= signal.Throw;
        }

        var closed = CaptureClosedDrawing(transaction);
        ((IDisposable)transaction).Dispose();
        using var output = new DrawingRecorder();
        visual.RenderDrawing(output);
        var published = output.Commands.Count == 1 && output.Commands[0] is RectangleDrawCommand rectangle &&
            ReferenceEquals(rectangle.Brush, brush);
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        await Assert.That(signal.Calls).IsEqualTo(1);
        await Assert.That(published).IsTrue();
        await Assert.That(closed).IsTrue();
    }

    /// <summary>Attempts a real drawing operation after cleanup.</summary>
    /// <param name="context">The context being checked.</param>
    /// <returns>Whether the closed context rejected drawing.</returns>
    private static bool CaptureClosedDrawing(DrawingContext context)
    {
        try
        {
            context.DrawRectangle(null, null, default);
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    /// <summary>Uses a canonical base equality call with a bounded guard against recursive redispatch.</summary>
    /// <param name="source">The family source name.</param>
    private sealed class BaseCallingFontFamily(string source) : FontFamily(source)
    {
        /// <summary>Stops a bad forwarding overload before stack exhaustion.</summary>
        private const int RecursionLimit = 4;

        /// <summary>Gets the actual equality dispatch count.</summary>
        public int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Usage",
            "SST1485",
            Justification = "This test-only fault guard reports recursive base-call redispatch before stack exhaustion.")]
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            if (EqualityCalls > RecursionLimit)
            {
                throw new InvalidOperationException("A base equality call recursively redispatched.");
            }

            return obj is BaseCallingFontFamily other && base.Equals(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Source);
    }

    /// <summary>Provides an equality policy different from its source name.</summary>
    /// <param name="source">The independently preserved source name.</param>
    private sealed class CustomFontFamily(string source) : FontFamily(source)
    {
        /// <summary>The stable hash shared by this equality domain.</summary>
        public const int SharedHash = 17;

        /// <summary>Gets the actual object equality dispatch count.</summary>
        public int EqualityCalls { get; private set; }

        /// <summary>Gets the actual hash dispatch count.</summary>
        public int HashCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return obj is CustomFontFamily;
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Usage",
            "SST1482",
            Justification = "The test counts actual dispatches; the returned hash is always the same SharedHash constant.")]
        public override int GetHashCode()
        {
            HashCalls++;
            return SharedHash;
        }
    }

    /// <summary>Observes the actual disposal flag and optionally injects one pre-base failure.</summary>
    private sealed class CustomContext : DrawingRecorder
    {
        /// <summary>Gets the flags passed to actual virtual cleanup calls.</summary>
        public List<bool> Calls { get; } = [];

        /// <summary>Gets or sets the failure consumed by the next cleanup call.</summary>
        public Exception? PendingFailure { get; set; }

        /// <summary>Invokes the protected cleanup path without pretending to run a finalizer.</summary>
        public void ReleaseWithoutManagedCleanup() => Dispose(false);

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Calls.Add(disposing);
            var failure = PendingFailure;
            PendingFailure = null;
            if (failure is not null)
            {
                throw failure;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Injects a real callback failure without closure-analysis assumptions.</summary>
    /// <param name="failure">The exact failure reported by invalidation.</param>
    private sealed class FailureSignal(Exception failure)
    {
        /// <summary>Gets the actual callback count.</summary>
        public int Calls { get; private set; }

        /// <summary>Reports the retained transaction's actual invalidation.</summary>
        /// <param name="sender">The drawing owner.</param>
        /// <param name="args">The invalidation arguments.</param>
        public void Throw(object? sender, EventArgs args)
        {
            Calls++;
            throw failure;
        }
    }
}
