// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises real protected visual ownership after independent parent and owner callback failures.</summary>
[NotInParallel]
public sealed class FrameworkInitializationParentFailureTests
{
    /// <summary>The cached layout extent.</summary>
    private const double Extent = 17;

    /// <summary>The bounded observation deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The child completes at the next real dirty layout despite an earlier attachment failure.</summary>
    /// <param name="visibility">The actual ordinary or collapsed layout branch.</param>
    /// <returns>The owner-captured assertion task.</returns>
    [Test]
    [Arguments(Visibility.Visible)]
    [Arguments(Visibility.Collapsed)]
    public async Task FailedParentCallbackStillInvalidatesAndInitializesRetainedChild(Visibility visibility)
    {
        var result = await OnOwnerAsync(() => ObserveAttachment(visibility));
        await Assert.That(result.InitiallyValid && result.OriginalFailure && result.Coherent).IsTrue();
        await Assert.That(result.Dirty && result.ChildDeferred && result.ChildCompleted && result.ValidAfterLayout).IsTrue();
        await Assert.That(result.ChildCallbacks).IsEqualTo(1);
        await Assert.That(result.OwnerNotifications).IsEqualTo(1);
    }

    /// <summary>Detachment completes owner invalidation and preserves the earlier child's exact failure.</summary>
    /// <returns>The owner-captured assertion task.</returns>
    [Test]
    public async Task FailedDetachCallbackStillInvalidatesOwnerAndPreservesFirstError()
    {
        var result = await OnOwnerAsync(ObserveDetachment);
        await Assert.That(result.InitiallyValid && result.OriginalFailure && result.Coherent && result.Dirty).IsTrue();
        await Assert.That(result.OwnerNotifications).IsEqualTo(1);
    }

    /// <summary>Attaches through the genuine protected API and exercises the cached-layout fallback.</summary>
    /// <param name="visibility">The actual layout branch.</param>
    /// <returns>The immutable owner-thread observations.</returns>
    private static AttachmentObservation ObserveAttachment(Visibility visibility)
    {
        var owner = new CustomOwner { Visibility = visibility };
        owner.BeginInit();
        owner.EndInit();
        owner.Measure(new(Extent, Extent));
        var initiallyValid = owner.IsInitialized && owner.IsMeasureValid == (visibility != Visibility.Collapsed);
        var original = new InvalidOperationException("original child attachment callback");
        var child = new FailingChild { AttachmentFailure = original };
        var childCallbacks = 0;
        child.Initialized += (_, _) => childCallbacks++;
        owner.ChildrenFailure = new InvalidOperationException("later owner attachment callback");
        var actual = CaptureFailure(() => owner.Attach(child));
        var coherent = owner.VisualChildren.Count == 1 && ReferenceEquals(owner.VisualChildren[0], child) && ReferenceEquals(child.VisualParent, owner);
        var dirty = !owner.IsMeasureValid;
        var deferred = !child.IsInitialized;
        var notifications = owner.OwnerNotifications;
        owner.ChildrenFailure = null;
        owner.Measure(new(Extent, Extent));
        owner.Measure(new(Extent, Extent));
        owner.Arrange(new(0, 0, Extent, Extent));
        return new(
            initiallyValid,
            ReferenceEquals(actual, original),
            coherent,
            dirty,
            deferred,
            child.IsInitialized,
            owner.IsMeasureValid == (visibility != Visibility.Collapsed),
            childCallbacks,
            notifications);
    }

    /// <summary>Detaches a genuinely initialized child after caching its owner's layout.</summary>
    /// <returns>The immutable owner-thread observations.</returns>
    private static DetachmentObservation ObserveDetachment()
    {
        var owner = new CustomOwner();
        var child = new FailingChild();
        owner.Attach(child);
        owner.Measure(new(Extent, Extent));
        var initiallyValid = !owner.IsInitialized && child.IsInitialized && owner.IsMeasureValid;
        var original = new InvalidOperationException("original child detachment callback");
        child.DetachmentFailure = original;
        owner.ChildrenFailure = new InvalidOperationException("later owner detachment callback");
        var before = owner.OwnerNotifications;
        var actual = CaptureFailure(() => owner.Detach(child));
        return new(
            initiallyValid,
            ReferenceEquals(actual, original),
            child.VisualParent is null && owner.VisualChildren.Count == 0,
            !owner.IsMeasureValid,
            owner.OwnerNotifications - before);
    }

    /// <summary>Observes actual synchronous exception identity.</summary>
    /// <param name="action">The actual visual operation.</param>
    /// <returns>The original failure or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Keeps all UI construction, mutation and observation on one real owner thread.</summary>
    /// <typeparam name="T">The immutable observation type.</typeparam>
    /// <param name="observe">The owner-thread operation.</param>
    /// <returns>The bounded completed observation.</returns>
    private static async Task<T> OnOwnerAsync<T>(Func<T> observe)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(observe());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Stores actual attachment and layout observations without retaining the tree.</summary>
    /// <param name="InitiallyValid">Whether the original initialized root had cached layout.</param>
    /// <param name="OriginalFailure">Whether the exact first child failure propagated.</param>
    /// <param name="Coherent">Whether actual retained ownership committed.</param>
    /// <param name="Dirty">Whether the owner invalidated despite its child's failure.</param>
    /// <param name="ChildDeferred">Whether protected attachment kept its deferred initialization boundary.</param>
    /// <param name="ChildCompleted">Whether later real layout completed the child.</param>
    /// <param name="ValidAfterLayout">Whether layout became valid after recovery.</param>
    /// <param name="ChildCallbacks">The child's actual initialization callback count.</param>
    /// <param name="OwnerNotifications">The independent owner notification count.</param>
    private readonly record struct AttachmentObservation(
        bool InitiallyValid,
        bool OriginalFailure,
        bool Coherent,
        bool Dirty,
        bool ChildDeferred,
        bool ChildCompleted,
        bool ValidAfterLayout,
        int ChildCallbacks,
        int OwnerNotifications);

    /// <summary>Stores actual detachment and first-failure observations.</summary>
    /// <param name="InitiallyValid">Whether the initialized child had a detached, uninitialized owner with cached layout.</param>
    /// <param name="OriginalFailure">Whether the exact first child failure propagated.</param>
    /// <param name="Coherent">Whether both sides of the retained relationship were removed.</param>
    /// <param name="Dirty">Whether owner invalidation completed.</param>
    /// <param name="OwnerNotifications">The independent owner notification count for this operation.</param>
    private readonly record struct DetachmentObservation(bool InitiallyValid, bool OriginalFailure, bool Coherent, bool Dirty, int OwnerNotifications);

    /// <summary>Owns actual retained visuals without relying on child measurement for initialization.</summary>
    private sealed class CustomOwner : FrameworkElement
    {
        /// <summary>Gets or sets the later independent owner notification failure.</summary>
        internal Exception? ChildrenFailure { get; set; }

        /// <summary>Gets the number of actual owner notifications.</summary>
        internal int OwnerNotifications { get; private set; }

        /// <summary>Attaches through the protected framework operation.</summary>
        /// <param name="child">The actual unparented child.</param>
        internal void Attach(FrameworkElement child) => AddChildVisual(child);

        /// <summary>Detaches through the protected framework operation.</summary>
        /// <param name="child">The actual retained child.</param>
        internal void Detach(FrameworkElement child) => RemoveChildVisual(child);

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => new(Extent, Extent);

        /// <inheritdoc/>
        protected override void OnVisualChildrenChanged()
        {
            OwnerNotifications++;
            base.OnVisualChildrenChanged();
            if (ChildrenFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }

    /// <summary>Fails before base notification, leaving owner invalidation as an independent real phase.</summary>
    private sealed class FailingChild : FrameworkElement
    {
        /// <summary>Gets or sets the actual attachment callback failure.</summary>
        internal Exception? AttachmentFailure { get; set; }

        /// <summary>Gets or sets the actual detachment callback failure.</summary>
        internal Exception? DetachmentFailure { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            var failure = VisualParent is null ? DetachmentFailure : AttachmentFailure;
            if (failure is not null)
            {
                throw failure;
            }

            base.OnVisualParentChanged();
        }
    }
}
