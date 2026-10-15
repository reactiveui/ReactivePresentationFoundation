// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Tests current hook authority separately from already committed effective values.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>A nested write before base retires the actual adopted object, not the stale callback's old argument.</summary>
    /// <param name="userControl">Whether the virtual dispatch is inherited through UserControl.</param>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BeforeBaseReentryReconcilesTheActualAdoptedIdentity(bool userControl)
    {
        var (owner, log, read) = CreateOwner(userControl);
        var previous = new ContentNode();
        var obsolete = new ContentNode();
        var winner = new ContentNode();
        owner.Content = previous;
        log.BeforeBase = () => owner.Content = winner;
        owner.Content = obsolete;
        var current = ReferenceEquals(owner.Content, winner) && ReferenceEquals(winner.Parent, owner) && IsSingle(read(), winner);
        var retired = previous.Parent is null && obsolete.Parent is null;
        var previousChanges = previous.ParentChanges;
        var winnerChanges = winner.ParentChanges;
        await Assert.That(current && retired).IsTrue();
        await Assert.That(previousChanges).IsEqualTo(ParentChangePair);
        await Assert.That(winnerChanges).IsEqualTo(1);
    }

    /// <summary>An old hook cannot regain authority merely because nested writes restore the same content identity.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task BeforeBaseContentAbaDoesNotRepeatLogicalNotifications()
    {
        var owner = new ObservedContent();
        var first = new ContentNode();
        var next = new ContentNode();
        owner.Content = first;
        owner.Log.BeforeBase = () =>
        {
            owner.Content = first;
            owner.Content = next;
        };
        owner.Content = next;
        var current = ReferenceEquals(owner.Content, next) && ReferenceEquals(next.Parent, owner) && IsSingle(owner.Read(), next);
        var retired = first.Parent is null;
        var firstChanges = first.ParentChanges;
        var nextChanges = next.ParentChanges;
        await Assert.That(current && retired).IsTrue();
        await Assert.That(firstChanges).IsEqualTo(ParentChangePair);
        await Assert.That(nextChanges).IsEqualTo(1);
    }

    /// <summary>Omitting base leaves the actual prior logical member until a later authorized reconciliation.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task OmittedBaseLeavesActualAdoptionAndLaterChangeRetiresIt()
    {
        var owner = new ObservedContent();
        var previous = new ContentNode();
        var skipped = new ContentNode();
        var winner = new ContentNode();
        owner.Content = previous;
        owner.Log.OmitBase = true;
        owner.Content = skipped;
        var omitted = ReferenceEquals(owner.Content, skipped) && ReferenceEquals(previous.Parent, owner) && skipped.Parent is null;
        var actualMember = IsSingle(owner.Read(), previous);
        owner.Log.OmitBase = false;
        owner.Content = winner;
        var repaired = previous.Parent is null && skipped.Parent is null && ReferenceEquals(winner.Parent, owner) && IsSingle(owner.Read(), winner);
        await Assert.That(omitted && actualMember).IsTrue();
        await Assert.That(repaired).IsTrue();
    }

    /// <summary>A repeated base call in the same current hook is an idempotent logical reconciliation.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedBaseDoesNotRepeatActualParentPublications()
    {
        var owner = new ObservedContent();
        owner.Log.RepeatBase = true;
        var first = new ContentNode();
        var next = new ContentNode();
        owner.Content = first;
        owner.Content = next;
        var current = first.Parent is null && ReferenceEquals(next.Parent, owner) && IsSingle(owner.Read(), next);
        var firstChanges = first.ParentChanges;
        var nextChanges = next.ParentChanges;
        await Assert.That(current).IsTrue();
        await Assert.That(firstChanges).IsEqualTo(ParentChangePair);
        await Assert.That(nextChanges).IsEqualTo(1);
    }

    /// <summary>A saved base invocation after its originating callback returns has no active adoption authority.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SavedLateBaseCannotAdoptOrReplaceTheCurrentLogicalChild()
    {
        var owner = new ObservedContent();
        owner.Log.DelayBase = true;
        var skipped = new ContentNode();
        owner.Content = skipped;
        var delayed = owner.Log.DelayedBase;
        var initiallyUnowned = skipped.Parent is null && owner.Read().Length == 0;
        owner.Log.DelayBase = false;
        var winner = new ContentNode();
        owner.Content = winner;
        delayed?.Invoke();
        var current = ReferenceEquals(owner.Content, winner) && ReferenceEquals(winner.Parent, owner) && IsSingle(owner.Read(), winner);
        var unchanged = skipped.Parent is null && winner.ParentChanges == 1;
        await Assert.That(delayed is not null && initiallyUnowned).IsTrue();
        await Assert.That(current && unchanged).IsTrue();
    }

    /// <summary>A nested raw-store ABA cannot make the outer completion re-adopt an obsolete transition.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task EarlyStoreObserverAbaPreservesOnlyTheCurrentAdoptedChild()
    {
        var owner = new ObservedContent();
        var first = new ContentNode();
        var next = new ContentNode();
        owner.Content = first;
        var entered = new Counter();
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new ChangeObserver(_ =>
        {
            if (entered.Value != 0)
            {
                return;
            }

            entered.Value++;
            owner.Content = first;
            owner.Content = next;
        }));
        owner.Content = next;
        var current = ReferenceEquals(owner.Content, next) && ReferenceEquals(next.Parent, owner) && IsSingle(owner.Read(), next);
        var retired = first.Parent is null;
        var firstChanges = first.ParentChanges;
        var nextChanges = next.ParentChanges;
        await Assert.That(current && retired && entered.Value == 1).IsTrue();
        await Assert.That(firstChanges).IsEqualTo(ParentChangePair);
        await Assert.That(nextChanges).IsEqualTo(1);
    }

    /// <summary>A nested public-Begin failure before effective storage must restore a successful outer request's authority.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task FailedNestedPrewriteDoesNotSuppressSuccessfulOuterAdoption()
    {
        var owner = new RejectingContent();
        var outer = new ContentNode();
        var rejected = new ContentNode();
        var expected = new InvalidOperationException("nested before effective write");
        owner.Rejected = rejected;
        owner.Failure = expected;
        var observed = new FailureBox();
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new ChangeObserver(_ =>
            observed.Error = Capture(() => owner.Content = rejected)));
        owner.Content = outer;
        var current = ReferenceEquals(owner.Content, outer) && ReferenceEquals(outer.Parent, owner) && IsSingle(owner.Read(), outer);
        var rejectedUnowned = rejected.Parent is null;
        var parentChanges = outer.ParentChanges;
        await Assert.That(observed.Error).IsSameReferenceAs(expected);
        await Assert.That(current && rejectedUnowned).IsTrue();
        await Assert.That(parentChanges).IsEqualTo(1);
    }

    /// <summary>Retains an exception observed inside a genuine nested callback.</summary>
    private sealed class FailureBox
    {
        /// <summary>Gets or sets the actual original exception.</summary>
        internal Exception? Error { get; set; }
    }

    /// <summary>Rejects a selected effective candidate in the actual public preparation hook.</summary>
    private sealed class RejectingContent : ObservedContent
    {
        /// <summary>Gets or sets the exact candidate rejected before storage.</summary>
        internal object? Rejected { get; set; }

        /// <summary>Gets or sets the actual user error.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            if (ReferenceEquals(args.Property, ContentProperty) && ReferenceEquals(args.NewValue, Rejected) && Failure is { } failure)
            {
                ThrowFailure(failure);
            }

            return base.BeginPropertyChange(args);
        }
    }
}
