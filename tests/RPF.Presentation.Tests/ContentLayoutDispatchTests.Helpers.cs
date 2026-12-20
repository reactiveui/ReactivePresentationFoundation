// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Supplies actual inherited Control callbacks and content ownership probes.</summary>
public sealed partial class ContentLayoutDispatchTests
{
    /// <summary>The actual number of owner measures after an invalidated first pass and recovery.</summary>
    private const int RecoveryMeasures = 2;

    /// <summary>The bounded wait for a dedicated foreign thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The bounded forced-collection count after a real owner has been released.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>The bound on the owner thread waiting while the observer runs its full collections, which take longer than the ordinary wait on a loaded machine.</summary>
    private const int CollectionWaitSeconds = 300;

    /// <summary>The binding flags of private instance fields.</summary>
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The common owner allocation.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The common parent rectangle, including a nonzero origin.</summary>
    private static readonly Rect Final = new(2, 3, 100, 80);

    /// <summary>The ordinary leaf's desired content size.</summary>
    private static readonly Size LeafSize = new(17, 19);

    /// <summary>The custom no-base override's independent returned size.</summary>
    private static readonly Size CustomSize = new(42, 24);

    /// <summary>The asymmetric margin used to distinguish content size from outer desired size.</summary>
    private static readonly Thickness ProbeMargin = new(2, 3, 4, 5);

    /// <summary>The private slot of the content presentation, whose dirty flag is observed alongside public ownership and detach behavior.</summary>
    private static readonly FieldInfo PresentationSlot = typeof(ContentControl).GetField("_presentation", PrivateInstance)
        ?? throw new MissingFieldException(typeof(ContentControl).FullName, "_presentation");

    /// <summary>Performs an ordinary owner-thread measurement and arrangement.</summary>
    /// <param name="element">The actual element.</param>
    private static void Layout(UIElement element)
    {
        element.Measure(Available);
        element.Arrange(Final);
    }

    /// <summary>Reads the actual private state only to certify that nested accepted content was not dirtied.</summary>
    /// <param name="owner">The real content owner.</param>
    /// <returns>The stored dirty flag; a presentation that was never created is dirty.</returns>
    private static bool ReadDirty(ContentControl owner)
    {
        if (PresentationSlot.GetValue(owner) is not { } presentation)
        {
            return true;
        }

        var dirty = presentation.GetType().GetField("_contentDirty", PrivateInstance) ?? throw new MissingFieldException(presentation.GetType().FullName, "_contentDirty");
        return (bool)(dirty.GetValue(presentation) ?? throw new InvalidOperationException("The content dirty flag was not readable."));
    }

    /// <summary>Checks actual content, logical and physical ownership together.</summary>
    /// <param name="owner">The real owner.</param>
    /// <param name="child">The current content child.</param>
    /// <returns>Whether all three identities match.</returns>
    private static bool Owns(ContentControl owner, TrackingLeaf child) =>
        ReferenceEquals(owner.Content, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.VisualParent, owner);

    /// <summary>Checks that the exact accepted content has not been detached.</summary>
    /// <param name="owner">The real owner.</param>
    /// <param name="child">The accepted child.</param>
    /// <returns>Whether all memberships and the detach count remain intact.</returns>
    private static bool IsCurrentUndetached(ContentControl owner, TrackingLeaf child) => Owns(owner, child) && child.Detaches == 0;

    /// <summary>Checks both actual layout caches without invoking application callbacks.</summary>
    /// <param name="owner">The layout owner.</param>
    /// <returns>Whether both layout passes are current.</returns>
    private static bool HasValidLayout(UIElement owner) => owner.IsMeasureValid && owner.IsArrangeValid;

    /// <summary>Checks all recovered content geometry, cache and ownership observations.</summary>
    /// <param name="owner">The actual content owner.</param>
    /// <param name="child">The accepted current child.</param>
    /// <param name="size">The complete expected desired size.</param>
    /// <returns>Whether every original recovery condition holds.</returns>
    private static bool HasSettledContent(ContentControl owner, TrackingLeaf child, Size size) =>
        owner.DesiredSize == size && HasValidLayout(owner) && !ReadDirty(owner) && Owns(owner, child);

    /// <summary>Creates a real RPF template whose factory is counted independently of override dispatch.</summary>
    /// <param name="owner">The counted control.</param>
    /// <param name="child">The exact retained factory result.</param>
    /// <returns>The real template.</returns>
    private static ControlTemplate TemplateFor(ContentProbe owner, TrackingLeaf child) => new()
    {
        Factory = _ =>
        {
            owner.Hooks.FactoryCalls++;
            return child;
        },
    };

    /// <summary>Creates the precise old-removal callback that installs and reparents accepted nested winners.</summary>
    /// <param name="margin">Whether outer desired size includes the asymmetric margin.</param>
    /// <param name="failure">The optional exact exception thrown after nested ownership commits.</param>
    /// <returns>The owner and all actual old/current memberships.</returns>
    private static (ContentProbe Owner, TrackingLeaf Original, TrackingLeaf Winner, Border Receiver) CreateRemovalReentry(bool margin, Exception? failure = null)
    {
        var owner = new ContentProbe();
        var original = new TrackingLeaf();
        var winner = new TrackingLeaf();
        var receiver = new Border();
        owner.Content = original;
        owner.SuppressTemplateNotification = true;
        owner.Template = TemplateFor(owner, new());
        if (margin)
        {
            owner.Margin = ProbeMargin;
        }

        original.Detached = () =>
        {
            owner.SuppressTemplateNotification = false;
            owner.Template = null;
            owner.Content = winner;
            receiver.Child = original;
            if (failure is null)
            {
                return;
            }

            throw failure;
        };
        return (owner, original, winner, receiver);
    }

    /// <summary>Creates and lays out a real view in a frame that returns before collection is attempted.</summary>
    /// <param name="state">Only explicit strong and weak observations survive this frame.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CaptureLifetime(LifetimeState state)
    {
        var child = new TrackingLeaf();
        var owner = new UserProbe { Content = child };
        Layout(owner);
        state.Owner = new(owner);
        state.Child = new(child);
        state.HeldOwner = owner;
    }

    /// <summary>Releases the sole positive-control root without reading it into another lasting frame.</summary>
    /// <param name="state">The actual worker observations.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseLifetime(LifetimeState state) => state.HeldOwner = null;

    /// <summary>Keeps the real physical owner thread alive until the collection observation completes.</summary>
    /// <param name="state">The explicit strong and weak controls.</param>
    /// <param name="ready">Signals completed owner creation.</param>
    /// <param name="release">Requests releasing the positive-control root.</param>
    /// <param name="released">Signals completed root release.</param>
    /// <param name="finish">Keeps the owner thread idle until observations finish.</param>
    private static void RunLifetimeWorker(LifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release, ManualResetEventSlim released, ManualResetEventSlim finish)
    {
        try
        {
            CaptureLifetime(state);
            ready.Set();
            if (!release.Wait(TimeSpan.FromSeconds(CollectionWaitSeconds)))
            {
                throw new TimeoutException("Content lifetime release was not requested.");
            }

            ReleaseLifetime(state);
            released.Set();
            if (!finish.Wait(TimeSpan.FromSeconds(CollectionWaitSeconds)))
            {
                throw new TimeoutException("Content lifetime observer did not complete.");
            }
        }
        catch (Exception failure)
        {
            state.Failure = failure;
        }
        finally
        {
            ready.Set();
            released.Set();
        }
    }

    /// <summary>Performs finite full collections without retrieving either weak target.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Explicit collection proves weak lifetime on a live owner thread, with a held-root positive control.")]
    private static void CollectReleasedContent()
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Observes the held-root and released controls using the unchanged finite collection protocol.</summary>
    /// <param name="state">The exact strong and weak observations.</param>
    /// <param name="thread">The physical owner kept alive throughout collection.</param>
    /// <param name="ready">Signals completed owner creation.</param>
    /// <param name="release">Requests clearing the sole positive root.</param>
    /// <param name="released">Signals completed root release.</param>
    /// <returns>The actual held and released observations.</returns>
    [SuppressMessage("Maintainability", "CA1508", Justification = "The physical worker can publish a failure between the two synchronization waits.")]
    private static (bool Held, bool Collected) ObserveLifetime(LifetimeState state, Thread thread, ManualResetEventSlim ready, ManualResetEventSlim release, ManualResetEventSlim released)
    {
        if (!ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)) || state.Failure is not null)
        {
            return default;
        }

        CollectReleasedContent();
        var held = state.Owner is { IsAlive: true } && state.Child is { IsAlive: true };
        release.Set();
        if (!released.Wait(TimeSpan.FromSeconds(TimeoutSeconds)) || state.Failure is not null)
        {
            return (held, false);
        }

        CollectReleasedContent();
        var collected = thread.IsAlive && state.Owner is { IsAlive: false } && state.Child is { IsAlive: false };
        return (held, collected);
    }

    /// <summary>Transfers observations between physical threads without a hidden application target cache.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets the actual weak owner observation.</summary>
        public WeakReference? Owner { get; set; }

        /// <summary>Gets or sets the actual weak child observation.</summary>
        public WeakReference? Child { get; set; }

        /// <summary>Gets or sets the explicit positive-control strong root.</summary>
        public object? HeldOwner { get; set; }

        /// <summary>Gets or sets an unexpected physical-worker failure.</summary>
        public Exception? Failure { get; set; }
    }

    /// <summary>Stores callback observations outside product objects.</summary>
    private sealed class HookState
    {
        /// <summary>Gets or sets whether the canonical override invokes its real base implementation.</summary>
        public bool Forward { get; set; } = true;

        /// <summary>Gets or sets the actual measurement count.</summary>
        public int Measures { get; set; }

        /// <summary>Gets or sets the actual arrangement count.</summary>
        public int Arranges { get; set; }

        /// <summary>Gets or sets actual template factory entries.</summary>
        public int FactoryCalls { get; set; }

        /// <summary>Gets or sets a one-shot action invoked inside canonical measurement.</summary>
        public Action? Entry { get; set; }
    }

    /// <summary>Records the inherited canonical Control slots without declaring product-owned ContentControl slots.</summary>
    private class ContentProbe : ContentControl
    {
        /// <summary>Initializes a new instance of the <see cref="ContentProbe"/> class without a theme style, so that it keeps RPF's presentation without a template.</summary>
        public ContentProbe() => OverridesDefaultStyle = true;

        /// <summary>Gets actual application callback observations.</summary>
        public HookState Hooks { get; } = new();

        /// <summary>Gets or sets deliberate suppression used only to expose the otherwise already-retired cleanup path.</summary>
        public bool SuppressTemplateNotification { get; set; }

        /// <summary>Gets the exact applied root so ownership can be checked.</summary>
        public FrameworkElement? AppliedRoot => TemplateRoot;

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (SuppressTemplateNotification && e.Property == TemplateProperty)
            {
                return;
            }

            base.OnPropertyChanged(e);
        }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Hooks.Measures++;
            var action = Hooks.Entry;
            Hooks.Entry = null;
            action?.Invoke();
            return Hooks.Forward ? base.MeasureOverride(constraint) : CustomSize;
        }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Hooks.Arranges++;
            return Hooks.Forward ? base.ArrangeOverride(arrangeBounds) : CustomSize;
        }
    }

    /// <summary>Records an ordinary WPF-style reusable view's inherited canonical callbacks.</summary>
    private sealed class UserProbe : UserControl
    {
        /// <summary>Gets actual application callback observations.</summary>
        public HookState Hooks { get; } = new();

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Hooks.Measures++;
            return Hooks.Forward ? base.MeasureOverride(constraint) : CustomSize;
        }

        /// <inheritdoc/>
        [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned canonical Control parameter name on its inherited slot.")]
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Hooks.Arranges++;
            return Hooks.Forward ? base.ArrangeOverride(arrangeBounds) : CustomSize;
        }
    }

    /// <summary>Retains genuine existing RPF Core extensions while reaching the repaired inherited callbacks once.</summary>
    private sealed class LegacyProbe : ContentProbe
    {
        /// <summary>Gets actual legacy measurement entries.</summary>
        public int CoreMeasures { get; private set; }

        /// <summary>Gets actual legacy arrangement entries.</summary>
        public int CoreArranges { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            CoreMeasures++;
            return base.MeasureCore(availableSize);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            CoreArranges++;
            base.ArrangeCore(finalSize);
        }
    }

    /// <summary>Observes actual layout and physical detach callbacks on a real child.</summary>
    private sealed class TrackingLeaf : FrameworkElement
    {
        /// <summary>Gets actual child measurement entries.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets actual child arrangement entries.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets actual physical detach entries.</summary>
        public int Detaches { get; private set; }

        /// <summary>Gets or sets the one-shot action cleared before removal can reenter.</summary>
        public Action? Detached { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (oldParent is null || VisualParent is not null)
            {
                return;
            }

            Detaches++;
            var action = Detached;
            Detached = null;
            action?.Invoke();
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return LeafSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            return finalSize;
        }
    }
}
