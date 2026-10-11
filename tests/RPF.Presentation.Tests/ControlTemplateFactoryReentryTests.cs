// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks real public control factories before retained-root admission.</summary>
[NotInParallel]
public sealed class ControlTemplateFactoryReentryTests
{
    /// <summary>The bounded foreign-owner thread join.</summary>
    private const int OwnerJoinSeconds = 4;

    /// <summary>An old factory cannot replace a nested current root or install old triggers.</summary>
    /// <param name="throwAfterReplacement">Whether the original factory then throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactoryReplacementRetainsCurrentRootAndOriginalFailure(bool throwAfterReplacement)
    {
        const double obsoleteOpacity = 0.5;
        const double defaultOpacity = 1;
        var first = new Border();
        var second = new Border();
        var secondTemplate = new ControlTemplate { Factory = _ => second };
        var expected = new InvalidOperationException("original control factory failure after replacement");
        var state = new FactoryObservation();
        var control = new Control();
        var firstTemplate = new ControlTemplate
        {
            Factory = owner =>
            {
                owner.Template = secondTemplate;
                state.InnerApplied = owner.ApplyTemplate();
                if (throwAfterReplacement)
                {
                    throw expected;
                }

                return first;
            },
        };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, obsoleteOpacity));
        firstTemplate.Triggers.Add(trigger);
        control.Template = firstTemplate;
        var actual = CaptureFailure(() => state.OuterApplied = control.ApplyTemplate());
        var template = control.Template;
        var children = SnapshotVisuals(control.VisualChildren);
        var firstParent = first.VisualParent;
        var firstOwner = first.TemplatedParent;
        var secondParent = second.VisualParent;
        var opacity = control.Opacity;
        await Assert.That(state.InnerApplied).IsTrue();
        await Assert.That(state.OuterApplied).IsFalse();
        await Assert.That(template).IsSameReferenceAs(secondTemplate);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(second);
        await Assert.That(firstParent).IsNull();
        await Assert.That(firstOwner).IsNull();
        await Assert.That(secondParent).IsSameReferenceAs(control);
        await Assert.That(opacity).IsEqualTo(defaultOpacity);
        await Assert.That(actual).IsSameReferenceAs(throwAfterReplacement ? expected : null);
    }

    /// <summary>Changing away and restoring the same template identity still invalidates an outer factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateRemoveAndRestoreRejectsObsoleteOuterRoot()
    {
        var first = new Border();
        var second = new Border();
        var state = new FactoryObservation();
        var template = new ControlTemplate();
        template.Factory = owner =>
        {
            if (!state.Entered)
            {
                state.Entered = true;
                owner.Template = null;
                owner.Template = template;
                state.InnerApplied = owner.ApplyTemplate();
                return first;
            }

            return second;
        };
        var control = new Control { Template = template };
        var applied = control.ApplyTemplate();
        var children = SnapshotVisuals(control.VisualChildren);
        var firstParent = first.VisualParent;
        var firstOwner = first.TemplatedParent;
        var secondOwner = second.TemplatedParent;
        await Assert.That(applied).IsFalse();
        await Assert.That(state.InnerApplied).IsTrue();
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(second);
        await Assert.That(firstParent).IsNull();
        await Assert.That(firstOwner).IsNull();
        await Assert.That(secondOwner).IsSameReferenceAs(control);
    }

    /// <summary>The same public factory can attempt a nested application without recursively creating roots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameRequestReentryCreatesOneActualRoot()
    {
        var first = new Border();
        var second = new Border();
        var state = new FactoryObservation();
        var template = new ControlTemplate
        {
            Factory = owner =>
            {
                state.FactoryCalls++;
                if (!state.Entered)
                {
                    state.Entered = true;
                    state.InnerApplied = owner.ApplyTemplate();
                    return first;
                }

                return second;
            },
        };
        var control = new Control { Template = template };
        var applied = control.ApplyTemplate();
        var children = SnapshotVisuals(control.VisualChildren);
        var secondParent = second.VisualParent;
        await Assert.That(applied).IsTrue();
        await Assert.That(state.InnerApplied).IsFalse();
        await Assert.That(state.FactoryCalls).IsEqualTo(1);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(first);
        await Assert.That(secondParent).IsNull();
    }

    /// <summary>Owner-thread rejection happens before a private root can poison later application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignFactoryResultPreservesSameTemplateRecovery()
    {
        var observation = new ForeignVisualObservation();
        var thread = new Thread(() => observation.Visual = new()) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual foreign template-root owner did not finish.");
        }

        var foreign = observation.Visual ?? throw new InvalidOperationException("Actual foreign visual was not created.");
        var template = new ControlTemplate { Factory = _ => foreign };
        var control = new Control { Template = template };
        var failure = CaptureFailure(() => control.ApplyTemplate());
        var second = new Border();
        template.Factory = _ => second;
        var recovered = control.ApplyTemplate();
        var children = SnapshotVisuals(control.VisualChildren);
        var secondParent = second.VisualParent;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(recovered).IsTrue();
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(second);
        await Assert.That(secondParent).IsSameReferenceAs(control);
    }

    /// <summary>Captures the original callback or owner-check failure.</summary>
    /// <param name="action">The real operation.</param>
    /// <returns>The original exception or null.</returns>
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

    /// <summary>Captures actual visual observations while preserving snapshot and single-child fixture contracts.</summary>
    internal static class VisualObservations
    {
        /// <summary>Copies the actual retained child list without a LINQ traversal.</summary>
        /// <param name="children">The actual visual children at observation.</param>
        /// <returns>A stable snapshot of those exact children.</returns>
        internal static Visual[] SnapshotVisuals(IReadOnlyList<Visual> children)
        {
            var snapshot = new Visual[children.Count];
            for (var index = 0; index < snapshot.Length; index++)
            {
                snapshot[index] = children[index];
            }

            return snapshot;
        }

        /// <summary>Observes the single actual visual while retaining the original cardinality requirement.</summary>
        /// <param name="children">The actual visual children at observation.</param>
        /// <returns>The sole actual child.</returns>
        internal static Visual SingleVisual(IReadOnlyList<Visual> children)
        {
            if (children.Count != 1)
            {
                throw new InvalidOperationException("The actual visual observation requires exactly one child.");
            }

            return children[0];
        }
    }

    /// <summary>Records actual factory/application callbacks.</summary>
    private sealed class FactoryObservation
    {
        /// <summary>Gets or sets whether the first callback entered.</summary>
        public bool Entered { get; set; }

        /// <summary>Gets or sets whether nested application installed a root.</summary>
        public bool InnerApplied { get; set; }

        /// <summary>Gets or sets whether outer application installed its root.</summary>
        public bool OuterApplied { get; set; }

        /// <summary>Gets or sets the genuine factory invocation count.</summary>
        public int FactoryCalls { get; set; }
    }

    /// <summary>Transfers only a genuinely created foreign visual after its thread joins.</summary>
    private sealed class ForeignVisualObservation
    {
        /// <summary>Gets or sets the actual foreign visual.</summary>
        public Border? Visual { get; set; }
    }
}
