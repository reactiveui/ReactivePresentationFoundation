// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited ItemsControl layout while preserving existing container lifecycle policies.</summary>
[NotInParallel]
public sealed partial class ItemsLayoutDispatchTests
{
    /// <summary>A no-base override replaces lazy realization and controls returned-size alignment.</summary>
    /// <param name="hasItem">Whether unrealized data is already present.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoBaseOverridesReplaceContainerLayout(bool hasItem)
    {
        var owner = new Probe { Forward = false };
        if (hasItem)
        {
            _ = owner.Items.Add("unrealized");
        }

        Layout(owner);
        var first = (owner.Measures, owner.Arranges);
        Layout(owner);
        await Assert.That(first).IsEqualTo((1, 1));
        await Assert.That((owner.Measures, owner.Arranges, owner.Factories, owner.Prepares)).IsEqualTo((1, 1, 0, 0));
        await Assert.That(owner.Host.VisualChildren.Count).IsEqualTo(0);
        await Assert.That(owner.DesiredSize == CustomSize && owner.RenderSize == CustomSize && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Bounds).IsEqualTo(new(CenteredOffset, CenteredOffset, CustomSize.Width, CustomSize.Height));
    }

    /// <summary>Realization invalidates the initial owner pass, then base forwarding retains settled child/cache identity.</summary>
    /// <param name="generated">Whether data requires a generated container.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseForwardingRealizesOnceAndPreservesCachedLayout(bool generated)
    {
        var owner = generated ? GeneratedOwner() : new Probe();
        var leaf = new Leaf();
        _ = owner.Items.Add(generated ? "data" : leaf);
        owner.Measure(Available);
        var firstInvalid = !owner.IsMeasureValid && owner.Measures == 1;
        owner.Arrange(Final);
        var child = owner.Host.VisualChildren[0];
        var actualLeaf = generated ? owner.Leaves[0] : leaf;
        var counts = (owner.Measures, owner.Arranges, owner.Prepares, actualLeaf.Measures, actualLeaf.Arranges);
        Layout(owner);
        await Assert.That(counts).IsEqualTo((PairCount, 1, 1, 1, 1));
        await Assert.That(firstInvalid && IsSettled(owner) && owner.DesiredSize == LeafSize).IsTrue();
        await Assert.That((owner.Measures, owner.Arranges, owner.Prepares, actualLeaf.Measures, actualLeaf.Arranges)).IsEqualTo(counts);
        await Assert.That(owner.Host.VisualChildren[0]).IsSameReferenceAs(child);
        await Assert.That(child.VisualParent).IsSameReferenceAs(owner.Host);
    }

    /// <summary>The existing default ignores the control template even when it was explicitly applied.</summary>
    /// <param name="apply">Whether application code explicitly requests template creation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DispatchPreservesExistingTemplateIgnorePolicy(bool apply)
    {
        var owner = new Probe();
        var item = new Leaf();
        var root = new Leaf();
        var factories = 0;
        owner.Template = new()
        {
            Factory = _ =>
            {
                factories++;
                return root;
            },
        };
        _ = owner.Items.Add(item);
        var applied = apply && owner.ApplyTemplate();
        Layout(owner);
        await Assert.That(applied).IsEqualTo(apply);
        await Assert.That(factories).IsEqualTo(apply ? 1 : 0);
        await Assert.That((root.Measures, root.Arranges, item.Measures, item.Arranges)).IsEqualTo((0, 0, 1, 1));
        await Assert.That(ReferenceEquals(root.VisualParent, owner)).IsEqualTo(apply);
        await Assert.That(owner.DesiredSize == LeafSize && owner.Measures > 0 && owner.Arranges > 0).IsTrue();
    }

    /// <summary>Legacy Core calls still reach the canonical application callbacks without duplicate child work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyBaseForwardingRetainsItsOpenSlots()
    {
        var owner = new LegacyProbe();
        var leaf = new Leaf();
        _ = owner.Items.Add(leaf);
        Layout(owner);
        await Assert.That((owner.CoreMeasures, owner.CoreArranges, owner.Measures, owner.Arranges)).IsEqualTo((PairCount, 1, PairCount, 1));
        await Assert.That((leaf.Measures, leaf.Arranges)).IsEqualTo((1, 1));
        await Assert.That(IsSettled(owner)).IsTrue();
    }

    /// <summary>Default work reads items after the actual canonical callback has replaced them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalEntryCanChooseCurrentItemsBeforeCallingBase()
    {
        var owner = new Probe();
        var old = new Leaf();
        var current = new Leaf();
        _ = owner.Items.Add(old);
        owner.MeasureEntry = () =>
        {
            owner.Items.Clear();
            _ = owner.Items.Add(current);
        };
        Layout(owner);
        await Assert.That(owner.Host.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(owner.Host.VisualChildren[0]).IsSameReferenceAs(current);
        await Assert.That(old.VisualParent).IsNull();
        await Assert.That((old.Measures, current.Measures, current.Arranges)).IsEqualTo((0, 1, 1));
        await Assert.That(IsSettled(owner)).IsTrue();
    }

    /// <summary>Collection cleanup remains immediate even after application code stops calling base layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NoBaseLayoutDoesNotSuppressAcceptedCollectionRemoval()
    {
        var owner = GeneratedOwner();
        _ = owner.Items.Add("data");
        Layout(owner);
        var retained = (FrameworkElement)owner.Host.VisualChildren[0];
        owner.Forward = false;
        owner.Items.RemoveAt(0);
        var removedBeforeLayout = retained.VisualParent is null && owner.Host.VisualChildren.Count == 0 && owner.Clears == 1;
        var releasedContext = retained.DataContext?.ToString() == "{DisconnectedItem}";
        Layout(owner);
        await Assert.That(removedBeforeLayout && releasedContext).IsTrue();
        await Assert.That(owner.Prepares).IsEqualTo(1);
        await Assert.That(owner.DesiredSize).IsEqualTo(CustomSize);
    }

    /// <summary>Preparation errors keep their identity and prior committed container through the new route.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparationFailurePreservesCommittedVisualAndRecovers()
    {
        var owner = GeneratedOwner();
        _ = owner.Items.Add("old");
        Layout(owner);
        var retained = owner.Host.VisualChildren[0];
        var failure = new InvalidOperationException("original prepare failure");
        owner.PrepareFailure = failure;
        _ = owner.Items.Add("bad");
        var caught = await Assert.That(() => owner.Measure(Available)).Throws<InvalidOperationException>();
        var preserved = ReferenceEquals(owner.Host.VisualChildren[0], retained) && owner.Host.VisualChildren.Count == 1;
        owner.PrepareFailure = null;
        Layout(owner);
        await Assert.That(caught).IsSameReferenceAs(failure);
        await Assert.That(preserved && IsSettled(owner)).IsTrue();
        await Assert.That(owner.Host.VisualChildren.Count).IsEqualTo(PairCount);
    }

    /// <summary>All reset cleanup runs before OnItemsChanged while preserving the first actual clear failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetKeepsFirstExceptionAndReleasesEveryContainer()
    {
        var owner = GeneratedOwner();
        _ = owner.Items.Add("first");
        _ = owner.Items.Add("second");
        Layout(owner);
        FrameworkElement[] containers = [(FrameworkElement)owner.Host.VisualChildren[0], (FrameworkElement)owner.Host.VisualChildren[1]];
        var failure = new InvalidOperationException("first clear failure");
        owner.ClearFailure = failure;
        owner.History.Clear();
        var caught = await Assert.That(() => owner.Items.Clear()).Throws<InvalidOperationException>();
        var released = Array.TrueForAll(containers, static child => child.VisualParent is null && child.DataContext?.ToString() == "{DisconnectedItem}");
        await Assert.That(caught).IsSameReferenceAs(failure);
        await Assert.That(owner.Clears).IsEqualTo(PairCount);
        await Assert.That(released && owner.Host.VisualChildren.Count == 0).IsTrue();
        await Assert.That(owner.History[^1]).IsEqualTo("changed:Reset");
        await Assert.That(owner.History.Count).IsEqualTo(PairCount + 1);
    }

    /// <summary>Captured preparation membership preserves the observed three-request convergence instead of retrying callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparationReentryRetainsEachAcceptedContainerAndConvergesOnRequestedPass()
    {
        var owner = GeneratedOwner();
        _ = owner.Items.Add("first");
        owner.PrepareEntry = () => _ = owner.Items.Add("nested");
        owner.Measure(Available);
        var first = owner.Items.Count == PairCount && owner.Host.VisualChildren.Count == 1 && !owner.IsMeasureValid;
        var retained = owner.Host.VisualChildren[0];
        owner.Arrange(Final);
        var second = owner.Host.VisualChildren.Count == PairCount && !owner.IsMeasureValid && !owner.IsArrangeValid;
        var firstRealized = owner.Host.VisualChildren[0];
        var secondRealized = owner.Host.VisualChildren[1];
        Layout(owner);
        await Assert.That(first && second && IsSettled(owner)).IsTrue();
        await Assert.That((owner.Factories, owner.Prepares, owner.Clears)).IsEqualTo((PairCount, PairCount, 0));
        await Assert.That(owner.Host.VisualChildren[0]).IsSameReferenceAs(retained);
        await Assert.That(owner.Host.VisualChildren[0]).IsSameReferenceAs(firstRealized);
        await Assert.That(owner.Host.VisualChildren[1]).IsSameReferenceAs(secondRealized);
        await Assert.That(owner.DesiredSize).IsEqualTo(new(LeafSize.Width, LeafSize.Height * PairCount));
    }

    /// <summary>Thread rejection occurs before application callbacks and the owner can recover normally.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignLayoutCannotEnterCanonicalOrLifecycleCallbacks()
    {
        var owner = new Probe();
        _ = owner.Items.Add(new Leaf());
        var rejectedMeasure = false;
        var rejectedArrange = false;
        Exception? unexpected = null;
        var thread = new Thread(() =>
        {
            try
            {
                owner.Measure(Available);
            }
            catch (InvalidOperationException)
            {
                rejectedMeasure = true;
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
                rejectedArrange = true;
            }
            catch (Exception failure)
            {
                unexpected ??= failure;
            }
        }) { IsBackground = true };
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        var untouched = (owner.Measures, owner.Arranges, owner.Prepares) == (0, 0, 0);
        Layout(owner);
        await Assert.That(completed && rejectedMeasure && rejectedArrange && unexpected is null && untouched).IsTrue();
        await Assert.That(IsSettled(owner) && owner.Measures > 0 && owner.Arranges > 0).IsTrue();
    }

    /// <summary>Collapsed owners skip application callbacks and realization until made visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedOwnerDefersCanonicalAndContainerWork()
    {
        var owner = new Probe { Visibility = Visibility.Collapsed };
        _ = owner.Items.Add(new Leaf());
        Layout(owner);
        var skipped = (owner.Measures, owner.Arranges, owner.Prepares) == (0, 0, 0);
        owner.Visibility = Visibility.Visible;
        Layout(owner);
        await Assert.That(skipped && owner.DesiredSize == LeafSize && IsSettled(owner)).IsTrue();
        await Assert.That((owner.Measures, owner.Arranges, owner.Prepares)).IsEqualTo((PairCount, 1, 1));
    }
}
