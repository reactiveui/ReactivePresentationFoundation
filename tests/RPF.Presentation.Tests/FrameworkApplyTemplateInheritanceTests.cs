// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks public base-typed template application and its actual control dispatch.</summary>
[NotInParallel]
public sealed class FrameworkApplyTemplateInheritanceTests
{
    /// <summary>The bounded actual foreign-thread join.</summary>
    private const int OwnerJoinSeconds = 4;

    /// <summary>The declaration belongs to FrameworkElement and is inherited by Control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicApplyTemplateHasInheritedNonvirtualShape()
    {
        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var declared = typeof(FrameworkElement).GetMethod(nameof(FrameworkElement.ApplyTemplate), declaredPublic);
        var duplicate = typeof(Control).GetMethod(nameof(FrameworkElement.ApplyTemplate), declaredPublic);
        var inherited = typeof(Control).GetMethod(nameof(FrameworkElement.ApplyTemplate), BindingFlags.Public | BindingFlags.Instance);
        await Assert.That(declared).IsNotNull();
        await Assert.That(declared!.DeclaringType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(declared.IsVirtual).IsFalse();
        await Assert.That(declared.IsStatic).IsFalse();
        await Assert.That(declared.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(declared.GetParameters().Length).IsEqualTo(0);
        await Assert.That(duplicate).IsNull();
        await Assert.That(inherited!.DeclaringType).IsEqualTo(typeof(FrameworkElement));
    }

    /// <summary>A FrameworkElement-typed Control builds its actual factory tree exactly once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BaseTypedControlAppliesActualCurrentTemplate()
    {
        var root = new Border();
        var observation = new ApplicationObservation();
        var control = new Control
        {
            Template = new ControlTemplate
            {
                Factory = _ =>
                {
                    observation.FactoryCalls++;
                    return root;
                },
            },
        };
        FrameworkElement element = control;
        var first = element.ApplyTemplate();
        var repeated = element.ApplyTemplate();
        var children = SnapshotVisuals(control.VisualChildren);
        var parent = root.VisualParent;
        var owner = root.TemplatedParent;
        await Assert.That(first).IsTrue();
        await Assert.That(repeated).IsFalse();
        await Assert.That(observation.FactoryCalls).IsEqualTo(1);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(root);
        await Assert.That(parent).IsSameReferenceAs(control);
        await Assert.That(owner).IsSameReferenceAs(control);
    }

    /// <summary>A plain FrameworkElement owns no supported template and adds no synthetic tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainFrameworkElementHasNoTemplateToApply()
    {
        var element = new FrameworkElement();
        var first = element.ApplyTemplate();
        var repeated = element.ApplyTemplate();
        var count = element.VisualChildren.Count;
        await Assert.That(first).IsFalse();
        await Assert.That(repeated).IsFalse();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Base-typed factory reentry preserves the genuine nested current root.</summary>
    /// <param name="throwAfterReplacement">Whether the original factory then throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseTypedFactoryReentryRetainsReplacementAndOriginalError(bool throwAfterReplacement)
    {
        var first = new Border();
        var second = new Border();
        var next = new ControlTemplate { Factory = _ => second };
        var control = new Control();
        FrameworkElement element = control;
        var observation = new ApplicationObservation();
        var expected = new InvalidOperationException("original base-typed factory failure after replacement");
        control.Template = new ControlTemplate
        {
            Factory = owner =>
            {
                owner.Template = next;
                observation.NestedApplied = element.ApplyTemplate();
                if (throwAfterReplacement)
                {
                    throw expected;
                }

                return first;
            },
        };
        var actual = CaptureFailure(() => observation.OuterApplied = element.ApplyTemplate());
        var children = SnapshotVisuals(control.VisualChildren);
        var firstParent = first.VisualParent;
        var firstOwner = first.TemplatedParent;
        var secondParent = second.VisualParent;
        var secondOwner = second.TemplatedParent;
        var template = control.Template;
        await Assert.That(observation.NestedApplied).IsTrue();
        await Assert.That(observation.OuterApplied).IsFalse();
        await Assert.That(actual).IsSameReferenceAs(throwAfterReplacement ? expected : null);
        await Assert.That(template).IsSameReferenceAs(next);
        await Assert.That(children.Length).IsEqualTo(1);
        await Assert.That(children[0]).IsSameReferenceAs(second);
        await Assert.That(firstParent).IsNull();
        await Assert.That(firstOwner).IsNull();
        await Assert.That(secondParent).IsSameReferenceAs(control);
        await Assert.That(secondOwner).IsSameReferenceAs(control);
    }

    /// <summary>Inherited application rejects a real foreign thread before any control factory runs.</summary>
    /// <param name="templated">Whether the actual element is a templated control.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseTypedApplyTemplateChecksActualOwnerThread(bool templated)
    {
        var observation = new ApplicationObservation();
        FrameworkElement element = templated
            ? new Control
            {
                Template = new ControlTemplate
                {
                    Factory = _ =>
                    {
                        observation.FactoryCalls++;
                        return new Border();
                    },
                },
            }
            : new FrameworkElement();
        var thread = new Thread(() => observation.Error = CaptureFailure(() => element.ApplyTemplate())) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual foreign template-application thread did not finish.");
        }

        var beforeCalls = observation.FactoryCalls;
        var beforeChildren = element.VisualChildren.Count;
        var applied = element.ApplyTemplate();
        var afterCalls = observation.FactoryCalls;
        var afterChildren = element.VisualChildren.Count;
        await Assert.That(observation.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(beforeCalls).IsEqualTo(0);
        await Assert.That(beforeChildren).IsEqualTo(0);
        await Assert.That(applied).IsEqualTo(templated);
        await Assert.That(afterCalls).IsEqualTo(templated ? 1 : 0);
        await Assert.That(afterChildren).IsEqualTo(templated ? 1 : 0);
    }

    /// <summary>Captures the genuine original owner or factory exception.</summary>
    /// <param name="action">The actual operation.</param>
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

    /// <summary>Records only genuine callbacks from actual template application.</summary>
    private sealed class ApplicationObservation
    {
        /// <summary>Gets or sets the actual factory call count.</summary>
        public int FactoryCalls { get; set; }

        /// <summary>Gets or sets the nested application result.</summary>
        public bool NestedApplied { get; set; }

        /// <summary>Gets or sets the outer application result.</summary>
        public bool OuterApplied { get; set; }

        /// <summary>Gets or sets an actual foreign-thread error.</summary>
        public Exception? Error { get; set; }
    }
}
