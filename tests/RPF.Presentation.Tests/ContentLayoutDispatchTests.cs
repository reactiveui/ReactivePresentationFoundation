// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited canonical content layout and superseded default-work ownership.</summary>
[NotInParallel]
public sealed partial class ContentLayoutDispatchTests
{
    /// <summary>Content and reusable-view subclasses can replace default layout without calling base.</summary>
    /// <param name="userControl">Whether the application subclass derives from UserControl.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoBaseCanonicalOverridesReplaceTheActualContentLayout(bool userControl)
    {
        HookState hooks;
        ContentControl owner;
        if (userControl)
        {
            var user = new UserProbe { OverridesDefaultStyle = true };
            user.Hooks.Forward = false;
            hooks = user.Hooks;
            owner = user;
        }
        else
        {
            var content = new ContentProbe();
            content.Hooks.Forward = false;
            hooks = content.Hooks;
            owner = content;
        }

        Layout(owner);
        var counts = (hooks.Measures, hooks.Arranges);
        var geometry = owner.DesiredSize == CustomSize && owner.RenderSize == CustomSize;
        Layout(owner);
        var cached = hooks.Measures == counts.Measures && hooks.Arranges == counts.Arranges;
        var settled = geometry && cached && owner.IsMeasureValid && owner.IsArrangeValid;
        await Assert.That(counts).IsEqualTo((1, 1));
        await Assert.That(settled).IsTrue();
    }

    /// <summary>Calling the Control-owned base hook reaches direct content once and retains cache/ownership.</summary>
    /// <param name="userControl">Whether the inherited route belongs to a reusable view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InheritedBaseCallsMeasureAndArrangeCurrentContent(bool userControl)
    {
        ContentControl owner;
        HookState hooks;
        if (userControl)
        {
            var user = new UserProbe { OverridesDefaultStyle = true };
            owner = user;
            hooks = user.Hooks;
        }
        else
        {
            var content = new ContentProbe();
            owner = content;
            hooks = content.Hooks;
        }

        var child = new TrackingLeaf();
        owner.Content = child;
        Layout(owner);
        var first = (OwnerMeasures: hooks.Measures, OwnerArranges: hooks.Arranges, ChildMeasures: child.Measures, ChildArranges: child.Arranges);
        Layout(owner);
        var cached = hooks.Measures == first.OwnerMeasures && hooks.Arranges == first.OwnerArranges &&
            child.Measures == first.ChildMeasures && child.Arranges == first.ChildArranges;
        var owned = Owns(owner, child) && owner.DesiredSize == LeafSize && owner.IsMeasureValid && owner.IsArrangeValid;
        await Assert.That(first).IsEqualTo((1, 1, 1, 1));
        await Assert.That(cached && owned).IsTrue();
    }

    /// <summary>The template branch still creates once and measures again only after real owner invalidation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateBaseWorkRetainsItsRootAndCachesTheActualChild()
    {
        var owner = new ContentProbe();
        var child = new TrackingLeaf();
        owner.Template = TemplateFor(owner, child);
        owner.Measure(Available);
        var firstInvalid = !owner.IsMeasureValid && owner.Hooks.Measures == 1 && child.Measures == 1;
        owner.Arrange(Final);
        var counts = (owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges, owner.Hooks.FactoryCalls);
        Layout(owner);
        var retained = ReferenceEquals(owner.AppliedRoot, child) && ReferenceEquals(child.VisualParent, owner) && owner.IsMeasureValid && owner.IsArrangeValid;
        var cached = counts == (owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges, owner.Hooks.FactoryCalls);
        await Assert.That(counts).IsEqualTo((RecoveryMeasures, 1, 1, 1, 1));
        await Assert.That(firstInvalid && retained && cached).IsTrue();
    }

    /// <summary>Existing open RPF Core extensions still reach one canonical call through their base bridge.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyCoreForwardingDoesNotDuplicateCanonicalOrChildLayout()
    {
        var child = new TrackingLeaf();
        var owner = new LegacyProbe { Content = child };
        Layout(owner);
        var counts = (owner.CoreMeasures, owner.CoreArranges, owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges);
        var owned = Owns(owner, child);
        await Assert.That(counts).IsEqualTo((1, 1, 1, 1, 1, 1));
        await Assert.That(owned).IsTrue();
    }

    /// <summary>A base call reads current state after the canonical callback replaces the template with direct content.</summary>
    /// <param name="forward">Whether the callback requests default base work.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalCallbackChoosesWhetherCurrentDirectContentIsLaidOut(bool forward)
    {
        var owner = new ContentProbe();
        var original = new TrackingLeaf();
        var winner = new TrackingLeaf();
        owner.Content = original;
        owner.Template = TemplateFor(owner, new());
        owner.Hooks.Forward = forward;
        owner.Hooks.Entry = () =>
        {
            owner.Template = null;
            owner.Content = winner;
        };
        owner.Measure(Available);
        var firstSize = owner.DesiredSize;
        var expectedSize = forward ? LeafSize : CustomSize;
        var first = firstSize == expectedSize && !owner.IsMeasureValid && IsCurrentUndetached(owner, winner);
        Layout(owner);
        var counts = (owner.Hooks.Measures, owner.Hooks.Arranges, winner.Measures, winner.Arranges);
        var expectedChildCalls = forward ? 1 : 0;
        var final = owner.DesiredSize == expectedSize && IsCurrentUndetached(owner, winner) && HasValidLayout(owner);
        var settled = first && final && owner.Hooks.FactoryCalls == 0;
        await Assert.That(counts).IsEqualTo((RecoveryMeasures, 1, expectedChildCalls, expectedChildCalls));
        await Assert.That(settled).IsTrue();
    }

    /// <summary>Template replacement inside the override runs only the current template factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalCallbackTemplateReplacementDoesNotCreateObsoleteRoot()
    {
        var owner = new ContentProbe();
        var obsolete = new TrackingLeaf();
        var winner = new TrackingLeaf();
        var obsoleteCalls = 0;
        owner.Template = new()
        {
            Factory = _ =>
            {
                obsoleteCalls++;
                return obsolete;
            },
        };
        owner.Hooks.Entry = () => owner.Template = TemplateFor(owner, winner);
        Layout(owner);
        var current = ReferenceEquals(owner.AppliedRoot, winner) && ReferenceEquals(winner.VisualParent, owner) && obsolete.VisualParent is null;
        var counts = (obsoleteCalls, owner.Hooks.FactoryCalls, owner.Hooks.Measures, owner.Hooks.Arranges);
        var settled = current && owner.IsMeasureValid && owner.IsArrangeValid;
        await Assert.That(counts).IsEqualTo((0, 1, RecoveryMeasures, 1));
        await Assert.That(settled).IsTrue();
    }

    /// <summary>A deliberate notification override does not acquire an invisible layout cleanup prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoBaseOverrideAlsoReplacesDefaultCleanupWhenNotificationBaseWasSkipped()
    {
        var owner = new ContentProbe();
        var child = new TrackingLeaf();
        owner.Content = child;
        owner.SuppressTemplateNotification = true;
        owner.Template = TemplateFor(owner, new());
        owner.Hooks.Forward = false;
        var attachedAtEntry = false;
        owner.Hooks.Entry = () => attachedAtEntry = ReferenceEquals(child.VisualParent, owner);
        Layout(owner);
        var retained = attachedAtEntry && Owns(owner, child) && child.Detaches == 0 && child.Measures == 0 && child.Arranges == 0;
        var counts = (owner.Hooks.Measures, owner.Hooks.Arranges, owner.Hooks.FactoryCalls);
        var settled = retained && owner.DesiredSize == CustomSize && owner.RenderSize == CustomSize;
        await Assert.That(counts).IsEqualTo((1, 1, 0));
        await Assert.That(settled).IsTrue();
    }

    /// <summary>A superseded cleanup request preserves accepted nested content and returns content units exactly once.</summary>
    /// <param name="margin">Whether the request has asymmetric outer margins.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovalReentryStopsBeforeDirtyingOrDetachingAcceptedReplacement(bool margin)
    {
        var (owner, original, winner, receiver) = CreateRemovalReentry(margin);
        owner.Measure(Available);
        var marginSize = margin ? new Size(ProbeMargin.Left + ProbeMargin.Right, ProbeMargin.Top + ProbeMargin.Bottom) : default;
        var first = owner.DesiredSize == marginSize && !owner.IsMeasureValid && !ReadDirty(owner) && IsCurrentUndetached(owner, winner);
        var originalMoved = ReferenceEquals(original.Parent, receiver) && ReferenceEquals(original.VisualParent, receiver);
        Layout(owner);
        var expectedSize = new Size(LeafSize.Width + marginSize.Width, LeafSize.Height + marginSize.Height);
        var recovered = HasSettledContent(owner, winner, expectedSize);
        var counts = (owner.Hooks.Measures, owner.Hooks.Arranges, winner.Measures, winner.Arranges, winner.Detaches, owner.Hooks.FactoryCalls);
        Layout(owner);
        var cached = counts == (owner.Hooks.Measures, owner.Hooks.Arranges, winner.Measures, winner.Arranges, winner.Detaches, owner.Hooks.FactoryCalls);
        await Assert.That(counts).IsEqualTo((RecoveryMeasures, 1, 1, 1, 0, 0));
        await Assert.That(first && originalMoved && recovered && cached).IsTrue();
    }

    /// <summary>A detach failure after nested accepted ownership is rethrown without obsolete dirty writes or cleanup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OriginalDetachExceptionPreservesNewerContentAndOwnerRecovery()
    {
        var sentinel = new InvalidOperationException("original detach failure");
        var (owner, original, winner, receiver) = CreateRemovalReentry(false, sentinel);
        Exception? caught = null;
        try
        {
            owner.Measure(Available);
        }
        catch (Exception failure)
        {
            caught = failure;
        }

        var retainedAfterFailure = IsCurrentUndetached(owner, winner) && !ReadDirty(owner) && !owner.IsMeasureValid;
        var originalMoved = ReferenceEquals(original.Parent, receiver) && ReferenceEquals(original.VisualParent, receiver);
        Layout(owner);
        var recovered = IsCurrentUndetached(owner, winner) && owner.DesiredSize == LeafSize && HasValidLayout(owner);
        var counts = (owner.Hooks.Measures, owner.Hooks.Arranges, winner.Measures, winner.Arranges);
        await Assert.That(caught).IsSameReferenceAs(sentinel);
        await Assert.That(counts).IsEqualTo((RecoveryMeasures, 1, 1, 1));
        await Assert.That(retainedAfterFailure && originalMoved && recovered).IsTrue();
    }

    /// <summary>Foreign threads are rejected before inherited callbacks and the owner can still perform real content layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadRejectionPrecedesCallbacksAndOwnerRecovery()
    {
        var child = new TrackingLeaf();
        var owner = new ContentProbe { Content = child };
        var ownerThread = Environment.CurrentManagedThreadId;
        var workerThread = 0;
        var measureRejected = false;
        var arrangeRejected = false;
        Exception? unexpected = null;
        var thread = new Thread(() =>
        {
            workerThread = Environment.CurrentManagedThreadId;
            try
            {
                owner.Measure(Available);
            }
            catch (InvalidOperationException)
            {
                measureRejected = true;
            }
            catch (Exception failure)
            {
                unexpected = failure;
            }

            try
            {
                owner.Arrange(Final);
            }
            catch (InvalidOperationException)
            {
                arrangeRejected = true;
            }
            catch (Exception failure)
            {
                unexpected ??= failure;
            }
        }) { IsBackground = true };
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        if (!joined)
        {
            throw new TimeoutException("Dedicated content-layout thread did not complete.");
        }

        var before = (owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges);
        Layout(owner);
        var recovered = Owns(owner, child) && owner.DesiredSize == LeafSize && owner.Hooks.Measures == 1 && owner.Hooks.Arranges == 1;
        await Assert.That(before).IsEqualTo((0, 0, 0, 0));
        await Assert.That(ownerThread != workerThread && measureRejected && arrangeRejected && unexpected is null && recovered).IsTrue();
    }

    /// <summary>Collapsed content defers canonical work and resumes it when visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedContentDefersCanonicalCallbacksThenRecovers()
    {
        var child = new TrackingLeaf();
        var owner = new ContentProbe { Content = child, Visibility = Visibility.Collapsed };
        Layout(owner);
        var collapsed = (owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges) == (0, 0, 0, 0) && owner.DesiredSize == default;
        owner.Visibility = Visibility.Visible;
        Layout(owner);
        var visible = (owner.Hooks.Measures, owner.Hooks.Arranges, child.Measures, child.Arranges) == (1, 1, 1, 1) && Owns(owner, child);
        await Assert.That(collapsed && visible && owner.IsMeasureValid && owner.IsArrangeValid).IsTrue();
    }

    /// <summary>Repaired layout does not retain a released view or child while its physical owner thread stays idle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleasedOwnerAndChildCollectOnALiveIdleThreadWithHeldPositiveControl()
    {
        var state = new LifetimeState();
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        using var finish = new ManualResetEventSlim();
        var thread = new Thread(() => RunLifetimeWorker(state, ready, release, released, finish)) { IsBackground = true };
        thread.Start();
        (bool Held, bool Collected) observations;
        bool joined;
        try
        {
            observations = ObserveLifetime(state, thread, ready, release, released);
        }
        finally
        {
            release.Set();
            finish.Set();
            joined = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        }

        await Assert.That(observations.Held && observations.Collected && joined && state.Failure is null).IsTrue();
    }
}
