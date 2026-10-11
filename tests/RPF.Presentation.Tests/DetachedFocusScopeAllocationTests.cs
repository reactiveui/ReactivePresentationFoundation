// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies warmed detach allocation, scope lifetime and copied-token isolation.</summary>
public sealed class DetachedFocusScopeAllocationTests
{
    /// <summary>The warmup needed for visual-list capacity and scope initialization.</summary>
    private const int WarmupIterations = 64;

    /// <summary>The number of real detach operations measured after warmup.</summary>
    private const int MeasuredIterations = 4096;

    /// <summary>The bounded synchronization interval for dedicated owner threads.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>The concrete scope factory exercised through a typed delegate.</summary>
    private static readonly MethodInfo ScopeFactory = typeof(Keyboard).GetMethod("BeginDetachedFocusCancellation", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Plain unfocused attach/detach operations allocate nothing after their lists warm up.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WarmPlainDetachHasNoPerOperationAllocation()
    {
        _ = Keyboard.Focus(null);
        var parent = new PlainHost();
        var child = new UIElement();
        for (var index = 0; index < WarmupIterations; index++)
        {
            parent.AttachChild(child);
            parent.DetachChild(child);
        }

        // No focus, observers, property assignments, routed events or test
        // assertions occur in this interval. Measure the actual detach path.
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < MeasuredIterations; index++)
        {
            parent.AttachChild(child);
            parent.DetachChild(child);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var detached = child.VisualParent is null;
        var unfocused = Keyboard.FocusedElement is null;
        GC.KeepAlive(parent);
        GC.KeepAlive(child);
        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(detached).IsTrue();
        await Assert.That(unfocused).IsTrue();
    }

    /// <summary>Retaining the old parent and the warmed frame stack cannot retain a removed leaf.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedLeafCollectsWhileParentAndFrameCapacityRemainLive()
    {
        _ = Keyboard.Focus(null);
        var state = CreateRemovedLeaf();
        CollectRemovedRoots();
        var alive = state.Leaf.TryGetTarget(out _);
        GC.KeepAlive(state.Parent);
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Disposed frame slots and retained token copies release their root references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedTokenCopyAndFrameSlotDoNotRetainRoot()
    {
        _ = Keyboard.Focus(null);
        var facts = InvokeScopeProbe<(bool RootAlive, bool TokenContainsReferences)>(nameof(EvaluateDisposedCopyRetention));
        await Assert.That(facts.RootAlive).IsFalse();
        await Assert.That(facts.TokenContainsReferences).IsFalse();
    }

    /// <summary>Out-of-order copies cannot pop an inner frame or disable an enclosing frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedScopesIgnoreOutOfOrderCopiedDisposal()
    {
        var facts = InvokeScopeProbe<(bool BothBlocked, bool InnerReleased, bool OuterStillBlocked, bool OuterReleased)>(nameof(EvaluateNestedScopes));
        await Assert.That(facts.BothBlocked).IsTrue();
        await Assert.That(facts.InnerReleased).IsTrue();
        await Assert.That(facts.OuterStillBlocked).IsTrue();
        await Assert.That(facts.OuterReleased).IsTrue();
    }

    /// <summary>Double disposal and a copied old token cannot remove a replacement at the same depth.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopiedTokenCannotDisposeReusedStackPosition()
    {
        var facts = InvokeScopeProbe<(bool ReplacementBlocked, bool DefaultIgnored, bool ReplacementReleased)>(nameof(EvaluateReusedPosition));
        await Assert.That(facts.ReplacementBlocked).IsTrue();
        await Assert.That(facts.DefaultIgnored).IsTrue();
        await Assert.That(facts.ReplacementReleased).IsTrue();
    }

    /// <summary>Matching first stamps and depths on fresh threads cannot authorize foreign disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignCopiedDisposalDoesNotPopEitherThreadsFrame()
    {
        var facts = InvokeScopeProbe<(bool OwnerBlocked, bool OwnerReleased, bool ForeignBlocked, bool ForeignReleased)>(nameof(EvaluateForeignDisposal));
        await Assert.That(facts.OwnerBlocked).IsTrue();
        await Assert.That(facts.OwnerReleased).IsTrue();
        await Assert.That(facts.ForeignBlocked).IsTrue();
        await Assert.That(facts.ForeignReleased).IsTrue();
    }

    /// <summary>Runs a typed generic probe without exposing test-only production APIs.</summary>
    /// <typeparam name="TResult">The value snapshot returned before assertions can switch threads.</typeparam>
    /// <param name="methodName">The generic synchronous probe.</param>
    /// <returns>The probe's captured facts.</returns>
    private static TResult InvokeScopeProbe<TResult>(string methodName)
    {
        var method = typeof(DetachedFocusScopeAllocationTests).GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic)!;
        return (TResult)method.MakeGenericMethod(ScopeFactory.ReturnType).Invoke(null, null)!;
    }

    /// <summary>Checks nested scope behavior through actual public focus eligibility.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <returns>The nested eligibility snapshots.</returns>
    private static (bool BothBlocked, bool InnerReleased, bool OuterStillBlocked, bool OuterReleased) EvaluateNestedScopes<TScope>()
        where TScope : struct, IDisposable
    {
        _ = Keyboard.Focus(null);
        var begin = ScopeFactory.CreateDelegate<Func<UIElement, TScope>>();
        var first = new UIElement { Focusable = true };
        var second = new UIElement { Focusable = true };
        var outer = begin(first);
        var copy = outer;
        var inner = begin(second);
        try
        {
            copy.Dispose();
            var firstBlocked = !first.Focus();
            var secondBlocked = !second.Focus();
            inner.Dispose();
            var innerReleased = second.Focus();
            _ = Keyboard.Focus(null);
            var outerStillBlocked = !first.Focus();
            outer.Dispose();
            return (firstBlocked && secondBlocked, innerReleased, outerStillBlocked, first.Focus());
        }
        finally
        {
            inner.Dispose();
            outer.Dispose();
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>Checks identity guards when a stack position is reused and old copies remain live.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <returns>The replacement eligibility snapshots.</returns>
    private static (bool ReplacementBlocked, bool DefaultIgnored, bool ReplacementReleased) EvaluateReusedPosition<TScope>()
        where TScope : struct, IDisposable
    {
        _ = Keyboard.Focus(null);
        var begin = ScopeFactory.CreateDelegate<Func<UIElement, TScope>>();
        var root = new UIElement { Focusable = true };
        var original = begin(root);
        var oldCopy = original;
        original.Dispose();
        original.Dispose();
        var replacement = begin(root);
        try
        {
            oldCopy.Dispose();
            var blocked = !root.Focus();
            default(TScope).Dispose();
            var defaultIgnored = !root.Focus();
            replacement.Dispose();
            return (blocked, defaultIgnored, root.Focus());
        }
        finally
        {
            replacement.Dispose();
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>Collects a disposed scope root while a token copy still has an observable later use.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <returns>The weak-root lifetime and token GC-layout snapshots.</returns>
    private static (bool RootAlive, bool TokenContainsReferences) EvaluateDisposedCopyRetention<TScope>()
        where TScope : struct, IDisposable
    {
        var begin = ScopeFactory.CreateDelegate<Func<UIElement, TScope>>();
        var state = CreateDisposedRoot(begin);
        CollectRemovedRoots();
        var alive = state.Root.TryGetTarget(out _);
        state.Copy.Dispose();
        return (alive, RuntimeHelpers.IsReferenceOrContainsReferences<TScope>());
    }

    /// <summary>Creates a removed leaf outside the collecting method's local lifetimes.</summary>
    /// <returns>A retained parent and a weak removed child.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (PlainHost Parent, WeakReference<UIElement> Leaf) CreateRemovedLeaf()
    {
        var parent = new PlainHost();
        var child = new UIElement();
        parent.AttachChild(child);
        parent.DetachChild(child);
        return (parent, new(child));
    }

    /// <summary>Creates a disposed root outside the collecting method's local lifetimes.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <param name="begin">The typed factory, prepared outside any measured interval.</param>
    /// <returns>A weak root and retained disposed token copy.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<UIElement> Root, TScope Copy) CreateDisposedRoot<TScope>(Func<UIElement, TScope> begin)
        where TScope : struct, IDisposable
    {
        var root = new UIElement();
        var scope = begin(root);
        var copy = scope;
        scope.Dispose();
        return (new(root), copy);
    }

    /// <summary>Collects roots after their allocation helper returned, with frame capacity still live.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forced collection verifies removed roots are released while thread-static frame capacity and token copies remain live.")]
    private static void CollectRemovedRoots()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Starts fresh owner threads so their first frame has the same depth and stamp.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <returns>The thread-isolation eligibility snapshots.</returns>
    private static (bool OwnerBlocked, bool OwnerReleased, bool ForeignBlocked, bool ForeignReleased) EvaluateForeignDisposal<TScope>()
        where TScope : struct, IDisposable
    {
        using var published = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var state = new ForeignThreadState<TScope>();
        var begin = ScopeFactory.CreateDelegate<Func<UIElement, TScope>>();
        var owner = new Thread(() => ObserveOwner(state, begin, published, finished)) { IsBackground = true };
        var foreign = new Thread(() => ObserveForeign(state, begin, published, finished)) { IsBackground = true };
        owner.Start();
        foreign.Start();
        var ownerFinished = owner.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        var foreignFinished = foreign.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        if (!ownerFinished || !foreignFinished)
        {
            throw new TimeoutException("The copied-token thread scenario did not finish.");
        }

        if (state.OwnerFailure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(state.OwnerFailure).Throw();
        }

        if (state.ForeignFailure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(state.ForeignFailure).Throw();
        }

        return (state.OwnerBlocked, state.OwnerReleased, state.ForeignBlocked, state.ForeignReleased);
    }

    /// <summary>Keeps the originating frame live while a second thread tries its copied token.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <param name="state">The synchronized token and resulting facts.</param>
    /// <param name="begin">The typed concrete scope factory.</param>
    /// <param name="published">The signal publishing the owner token.</param>
    /// <param name="finished">The signal completing the foreign disposal attempt.</param>
    private static void ObserveOwner<TScope>(ForeignThreadState<TScope> state, Func<UIElement, TScope> begin, ManualResetEventSlim published, ManualResetEventSlim finished)
        where TScope : struct, IDisposable
    {
        TScope scope = default;
        try
        {
            var root = new UIElement { Focusable = true };
            scope = begin(root);
            state.OwnerToken = scope;
            published.Set();
            if (!finished.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
            {
                throw new TimeoutException("The foreign token disposal was not observed.");
            }

            state.OwnerBlocked = !root.Focus();
            scope.Dispose();
            state.OwnerReleased = root.Focus();
        }
        catch (Exception exception)
        {
            state.OwnerFailure = exception;
        }
        finally
        {
            scope.Dispose();
            _ = Keyboard.Focus(null);
            published.Set();
        }
    }

    /// <summary>Attempts foreign disposal while an independently stamped frame is active.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    /// <param name="state">The synchronized token and resulting facts.</param>
    /// <param name="begin">The typed concrete scope factory.</param>
    /// <param name="published">The signal publishing the owner token.</param>
    /// <param name="finished">The signal completing this attempt.</param>
    private static void ObserveForeign<TScope>(ForeignThreadState<TScope> state, Func<UIElement, TScope> begin, ManualResetEventSlim published, ManualResetEventSlim finished)
        where TScope : struct, IDisposable
    {
        TScope scope = default;
        try
        {
            if (!published.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
            {
                throw new TimeoutException("The originating token was not published.");
            }

            var root = new UIElement { Focusable = true };
            scope = begin(root);
            state.OwnerToken.Dispose();
            state.ForeignBlocked = !root.Focus();
            scope.Dispose();
            state.ForeignReleased = root.Focus();
        }
        catch (Exception exception)
        {
            state.ForeignFailure = exception;
        }
        finally
        {
            scope.Dispose();
            _ = Keyboard.Focus(null);
            finished.Set();
        }
    }

    /// <summary>Exposes the real plain-visual detach path without dependency-property writes.</summary>
    private sealed class PlainHost : UIElement
    {
        /// <summary>Attaches an unfocused child to this visual parent.</summary>
        /// <param name="child">The child to attach.</param>
        internal void AttachChild(UIElement child) => AttachVisual(child);

        /// <summary>Removes a child through the normal UIElement detach callbacks.</summary>
        /// <param name="child">The child to remove.</param>
        internal void DetachChild(UIElement child) => DetachVisual(child);
    }

    /// <summary>Transfers a numeric-only token and facts across explicitly synchronized threads.</summary>
    /// <typeparam name="TScope">The internal concrete disposable value type.</typeparam>
    private sealed class ForeignThreadState<TScope>
        where TScope : struct, IDisposable
    {
        /// <summary>Gets or sets the copied originating token.</summary>
        internal TScope OwnerToken { get; set; }

        /// <summary>Gets or sets whether the owner remained blocked.</summary>
        internal bool OwnerBlocked { get; set; }

        /// <summary>Gets or sets whether owner disposal restored eligibility.</summary>
        internal bool OwnerReleased { get; set; }

        /// <summary>Gets or sets whether the foreign frame remained blocked.</summary>
        internal bool ForeignBlocked { get; set; }

        /// <summary>Gets or sets whether foreign disposal restored eligibility.</summary>
        internal bool ForeignReleased { get; set; }

        /// <summary>Gets or sets an originating-thread callback failure.</summary>
        internal Exception? OwnerFailure { get; set; }

        /// <summary>Gets or sets a foreign-thread callback failure.</summary>
        internal Exception? ForeignFailure { get; set; }
    }
}
