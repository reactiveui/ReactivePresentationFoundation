// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Separates committed content, actual logical ownership and independent error cleanup.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>Foreign visual content transfers logical ownership before any visual template work.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task ForeignFrameworkElementAdoptionDoesNotThrowBeforeLayout()
    {
        var foreignOwner = new ContentControl { OverridesDefaultStyle = true };
        var child = new FrameworkElement();
        foreignOwner.Content = child;
        var owner = new ObservedContent();
        var error = Capture(() => owner.Content = child);
        await Assert.That(error).IsNull();
        await Assert.That(ReferenceEquals(child.Parent, owner) && ReferenceEquals(owner.Content, child)).IsTrue();
        await Assert.That(ReferenceEquals(foreignOwner.Content, child) && IsSingle(owner.Read(), child)).IsTrue();
    }

    /// <summary>An early storage observer failure cannot skip current logical, physical or initialization completion.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task EarlyObserverFailurePreservesFirstErrorAndCompletesTheCurrentDirectVisual()
    {
        var owner = new ObservedContent();
        var previous = new Border();
        owner.Content = previous;
        var first = new InvalidOperationException("content storage observer first");
        var secondary = new InvalidOperationException("initialization second");
        var next = new LifecycleLeaf();
        var descendant = new FrameworkElement();
        var initialized = new Counter();
        next.AfterPhysical = () => next.AddRaw(descendant);
        next.Initialized += (_, _) =>
        {
            initialized.Value++;
            ThrowFailure(secondary);
        };
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new ChangeObserver(_ => ThrowFailure(first)));
        var actual = Capture(() => owner.Content = next);
        var owned = OwnsCurrentVisual(owner, next);
        var retired = previous.Parent is null && previous.VisualParent is null;
        var initializedBeforeLayout = next.IsInitialized && descendant.IsInitialized;
        var membership = IsSingle(owner.Read(), next);
        var originalSite = actual?.StackTrace?.Contains(nameof(ThrowFailure), StringComparison.Ordinal) == true;
        await Assert.That(actual).IsSameReferenceAs(first);
        await Assert.That(owned && retired && membership).IsTrue();
        await Assert.That(initializedBeforeLayout && initialized.Value == 1 && next.PhysicalChanges == 1).IsTrue();
        await Assert.That(originalSite).IsTrue();
    }

    /// <summary>A failed old-child removal stops the supplied base transition before new-child adoption.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task LogicalDetachFailureStopsNewChildAdoption()
    {
        var owner = new ObservedContent();
        var previous = new ContentNode();
        var next = new ContentNode();
        owner.Content = previous;
        var first = new InvalidOperationException("old logical callback");
        var secondary = new InvalidOperationException("new logical callback");
        var coherent = new Counter();
        previous.ParentChanged = () =>
        {
            if (previous.Parent is not null)
            {
                return;
            }

            coherent.Value = ReferenceEquals(owner.Content, next) ? 1 : 0;
            ThrowFailure(first);
        };
        next.ParentChanged = () => ThrowFailure(secondary);
        var actual = Capture(() => owner.Content = next);
        var current = previous.Parent is null && next.Parent is null && IsSingle(owner.Read(), next);
        var newPublished = next.ParentChanges;
        await Assert.That(actual).IsSameReferenceAs(first);
        await Assert.That(coherent.Value).IsEqualTo(1);
        await Assert.That(current).IsTrue();
        await Assert.That(newPublished).IsEqualTo(0);
    }

    /// <summary>A public inherited context callback preserves the native partial detach result.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task DataContextDetachFailureLeavesNewContentUnparented()
    {
        var owner = new ObservedContent { DataContext = new(), ContentTemplate = new() };
        var previous = new FrameworkElement();
        var next = new FrameworkElement();
        owner.Content = previous;
        var expected = new InvalidOperationException("detach context callback");
        previous.DataContextChanged += (_, _) => ThrowFailure(expected);
        var actual = Capture(() => owner.Content = next);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(previous.Parent is null && next.Parent is null).IsTrue();
        await Assert.That(ReferenceEquals(owner.Content, next) && IsSingle(owner.Read(), next)).IsTrue();
        await Assert.That(owner.ReadLocalValue(ContentControl.ContentProperty)).IsSameReferenceAs(next);
    }

    /// <summary>Content adoption transfers a foreign logical parent while the former owner's content remains.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task ForeignLogicalOwnerTransfersItsChildWithoutChangingItsContent()
    {
        var foreignOwner = new ContentControl { OverridesDefaultStyle = true };
        var foreign = new ContentNode();
        foreignOwner.Content = foreign;
        var owner = new ObservedContent();
        var previous = new ContentNode();
        owner.Content = previous;
        var actual = Capture(() => owner.Content = foreign);
        var transferred = ReferenceEquals(foreign.Parent, owner) && previous.Parent is null && ReferenceEquals(foreignOwner.Content, foreign);
        var actualMember = IsSingle(owner.Read(), foreign);
        owner.Content = null;
        var repaired = previous.Parent is null && foreign.Parent is null && owner.Read().Length == 0;
        await Assert.That(actual).IsNull();
        await Assert.That(transferred && actualMember).IsTrue();
        await Assert.That(repaired).IsTrue();
    }

    /// <summary>A cyclic candidate retires the old child before rejecting self attachment.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SelfCycleRejectionRetiresPreviousChildAndAllowsClear()
    {
        var owner = new ObservedContent();
        var previous = new ContentNode();
        owner.Content = previous;
        var actual = Capture(() => owner.Content = owner);
        var unchanged = owner.Parent is null && owner.VisualParent is null && previous.Parent is null;
        var actualMember = IsSingle(owner.Read(), owner);
        owner.Content = null;
        var repaired = previous.Parent is null && owner.Read().Length == 0;
        await Assert.That(actual is InvalidOperationException).IsTrue();
        await Assert.That(unchanged && actualMember && repaired).IsTrue();
    }

    /// <summary>Distinct nonvisual dependency objects retain independent logical ownership during replacement.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task DistinctContentElementsGetTheirOwnHookAndLogicalParent()
    {
        var owner = new ObservedContent();
        var previous = new FrameworkContentElement();
        var next = new FrameworkContentElement();
        owner.Content = previous;
        var before = owner.Log.Changes.Count;
        owner.Content = next;
        var current = ReferenceEquals(owner.Content, next) && ReferenceEquals(next.Parent, owner) && previous.Parent is null;
        var actualMember = IsSingle(owner.Read(), next);
        var exact = owner.Log.Changes.Count == before + 1 && ReferenceEquals(owner.Log.Changes[before].Old, previous) &&
            ReferenceEquals(owner.Log.Changes[before].New, next);
        await Assert.That(current && actualMember).IsTrue();
        await Assert.That(exact).IsTrue();
    }

    /// <summary>Legal plain value equality cannot suppress actual content identity and hook replacement.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task EqualPlainValuesRetainDistinctContentMembershipAndHookPayloads()
    {
        var owner = new ObservedContent();
        var previous = new EqualPayload();
        var next = new EqualPayload();
        owner.Content = previous;
        var before = owner.Log.Changes.Count;
        var comparisons = previous.EqualityCalls;
        owner.Content = next;
        var current = ReferenceEquals(owner.Content, next) && IsSingle(owner.Read(), next);
        var exact = owner.Log.Changes.Count == before + 1 && ReferenceEquals(owner.Log.Changes[before].Old, previous) &&
            ReferenceEquals(owner.Log.Changes[before].New, next);
        await Assert.That(previous.EqualityCalls).IsEqualTo(comparisons);
        await Assert.That(current && exact).IsTrue();
        owner.Content = null;
        await Assert.That(owner.Read().Length).IsEqualTo(0);
    }

    /// <summary>The protected hook reports and adopts the actual coerced effective object.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task CoercedEffectiveContentSuppliesHookPayloadAndAdoption()
    {
        var owner = new CoercingContent();
        var requested = new object();
        var effective = new ContentNode();
        owner.Requested = requested;
        owner.Effective = effective;
        owner.Content = requested;
        var stored = ReferenceEquals(owner.Content, effective) && ReferenceEquals(effective.Parent, owner) && IsSingle(owner.Read(), effective);
        var exact = owner.Log.Changes.Count == 1 && owner.Log.Changes[0].Old is null && ReferenceEquals(owner.Log.Changes[0].New, effective);
        await Assert.That(stored).IsTrue();
        await Assert.That(exact).IsTrue();
    }

    /// <summary>Observes current visual membership at the original pre-assertion capture point.</summary>
    /// <param name="owner">The actual current content owner.</param>
    /// <param name="child">The actual candidate visual.</param>
    /// <returns>Whether all three original ownership identities match.</returns>
    private static bool OwnsCurrentVisual(ContentControl owner, FrameworkElement child) =>
        ReferenceEquals(owner.Content, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.VisualParent, owner);

    /// <summary>Exposes actual physical and initialization work without manufacturing those notifications.</summary>
    private sealed class LifecycleLeaf : FrameworkElement
    {
        /// <summary>Gets actual physical callback entries.</summary>
        internal int PhysicalChanges { get; private set; }

        /// <summary>Gets or sets an application action after the actual lower physical work.</summary>
        internal Action? AfterPhysical { get; set; }

        /// <summary>Adds a newly constructed real raw visual descendant.</summary>
        /// <param name="child">The actual fresh descendant.</param>
        internal void AddRaw(Visual child) => AddVisualChild(child);

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            PhysicalChanges++;
            var action = AfterPhysical;
            AfterPhysical = null;
            action?.Invoke();
        }
    }

    /// <summary>Supplies legal application value equality independently of dependency-object identity.</summary>
    private sealed class EqualPayload
    {
        /// <summary>Gets the actual value comparisons performed by the content publication pipeline.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return obj is EqualPayload;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Uses the actual dependency-property coercion callback.</summary>
    private sealed class CoercingContent : ObservedContent
    {
        /// <summary>Initializes actual coercion metadata for the derived control.</summary>
        static CoercingContent() => ContentProperty.OverrideMetadata(typeof(CoercingContent), new FrameworkPropertyMetadata { CoerceValueCallback = Coerce });

        /// <summary>Gets or sets the incoming raw request.</summary>
        internal object? Requested { get; set; }

        /// <summary>Gets or sets its actual effective substitute.</summary>
        internal object? Effective { get; set; }

        /// <summary>Returns the independently selected effective object for one exact request.</summary>
        /// <param name="target">The actual owner.</param>
        /// <param name="value">The raw requested value.</param>
        /// <returns>The selected effective value or unchanged input.</returns>
        private static object? Coerce(DependencyObject target, object? value) => target is CoercingContent owner && ReferenceEquals(value, owner.Requested)
            ? owner.Effective
            : value;
    }
}
