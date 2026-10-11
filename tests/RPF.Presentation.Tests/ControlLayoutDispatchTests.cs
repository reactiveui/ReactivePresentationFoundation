// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical Control hooks independently of deferred content-control routes.</summary>
[NotInParallel]
public sealed partial class ControlLayoutDispatchTests
{
    /// <summary>Public layout reaches custom Control hooks and honors the returned arrangement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalOverridesProduceTheActualDesiredAndRenderedSize()
    {
        var control = new HookControl { ForwardToTemplate = false };
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(1);
        await Assert.That(control.Arranges).IsEqualTo(1);
        await Assert.That(control.DesiredSize).IsEqualTo(ChildSize);
        await Assert.That(control.RenderSize).IsEqualTo(ChildSize);
        await Assert.That(control.Bounds).IsEqualTo(new(OffsetX, OffsetY, ChildSize.Width, ChildSize.Height));
    }

    /// <summary>Template attachment remeasures its invalidated owner, then retains the cached child layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutomaticTemplateRemeasuresOwnerThenCachesTheRetainedChild()
    {
        var (control, child) = CreateTemplatedControl();
        control.Measure(Available);
        await Assert.That(control.Measures).IsEqualTo(1);
        await Assert.That(child.Measures).IsEqualTo(1);
        await Assert.That(control.IsMeasureValid).IsFalse();
        await Assert.That(control.Arranges).IsEqualTo(0);
        control.Arrange(Final);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(control.IsArrangeValid).IsTrue();
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.Arranges).IsEqualTo(1);
        await Assert.That(control.FactoryCalls).IsEqualTo(1);
        await Assert.That(control.TemplateApplications).IsEqualTo(1);
        await Assert.That(child.Measures).IsEqualTo(1);
        await Assert.That(child.Arranges).IsEqualTo(1);
        await Assert.That(control.AppliedRoot).IsSameReferenceAs(child);
        await Assert.That(child.VisualParent).IsSameReferenceAs(control);
        await Assert.That(control.DesiredSize).IsEqualTo(ChildSize);
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(control.IsArrangeValid).IsTrue();
    }

    /// <summary>Retained RPF Core overrides forwarding to base do not double-dispatch canonical hooks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyCoreForwardingCallsEachCanonicalHookOnce()
    {
        var control = new LegacyControl { ForwardToTemplate = false };
        Layout(control);
        await Assert.That(control.CoreMeasures).IsEqualTo(1);
        await Assert.That(control.CoreArranges).IsEqualTo(1);
        await Assert.That(control.Measures).IsEqualTo(1);
        await Assert.That(control.Arranges).IsEqualTo(1);
    }

    /// <summary>Factory and child reentry preserve the existing active-layout guards.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantTemplateAndChildLayoutDoNotDuplicateTheOwnerHooks()
    {
        var (control, child) = CreateTemplatedControl();
        control.FactoryCallback = () =>
        {
            _ = control.ApplyTemplate();
            control.Measure(Available);
        };
        child.MeasureCallback = () => control.Measure(Available);
        child.ArrangeCallback = () => control.Arrange(Final);
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.Arranges).IsEqualTo(1);
        await Assert.That(control.FactoryCalls).IsEqualTo(1);
        await Assert.That(control.TemplateApplications).IsEqualTo(1);
        await Assert.That(child.Measures).IsEqualTo(1);
        await Assert.That(child.Arranges).IsEqualTo(1);
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(control.IsArrangeValid).IsTrue();
    }

    /// <summary>Collapsed layout does not eagerly create a template through the new dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedLayoutDefersTemplateWorkUntilVisible()
    {
        var (control, child) = CreateTemplatedControl();
        control.Visibility = Visibility.Collapsed;
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(0);
        await Assert.That(control.FactoryCalls).IsEqualTo(0);
        control.Visibility = Visibility.Visible;
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.FactoryCalls).IsEqualTo(1);
        await Assert.That(child.Measures).IsEqualTo(1);
    }

    /// <summary>A child failure escapes unchanged, then a later owner pass recovers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateMeasureFailurePreservesTheExceptionAndRecovers()
    {
        var (control, child) = CreateTemplatedControl();
        var expected = new InvalidOperationException("original template measurement failure");
        child.MeasureCallback = () => throw expected;
        Exception? actual = null;
        try
        {
            Layout(control);
        }
        catch (Exception failure)
        {
            actual = failure;
        }

        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(control.IsMeasureValid).IsFalse();
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.Arranges).IsEqualTo(1);
        await Assert.That(control.FactoryCalls).IsEqualTo(1);
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(control.IsArrangeValid).IsTrue();
    }

    /// <summary>Foreign requests reject before template creation or custom hooks, then the owner recovers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignAccessRejectsBeforeTemplateOrCanonicalHooks()
    {
        var (control, _) = CreateTemplatedControl();
        var owner = Environment.CurrentManagedThreadId;
        var foreign = owner;
        var access = true;
        Exception? measureError = null;
        Exception? arrangeError = null;
        var thread = new Thread(() =>
        {
            foreign = Environment.CurrentManagedThreadId;
            access = control.CheckAccess();
            try
            {
                control.Measure(Available);
            }
            catch (Exception failure)
            {
                measureError = failure;
            }

            try
            {
                control.Arrange(Final);
            }
            catch (Exception failure)
            {
                arrangeError = failure;
            }
        }) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(TimeoutSeconds))).IsTrue();
        await Assert.That(foreign).IsNotEqualTo(owner);
        await Assert.That(access).IsFalse();
        await Assert.That(measureError).IsTypeOf<InvalidOperationException>();
        await Assert.That(arrangeError).IsTypeOf<InvalidOperationException>();
        await Assert.That(control.Measures).IsEqualTo(0);
        await Assert.That(control.Arranges).IsEqualTo(0);
        await Assert.That(control.FactoryCalls).IsEqualTo(0);
        Layout(control);
        await Assert.That(control.Measures).IsEqualTo(TemplateOwnerMeasures);
        await Assert.That(control.Arranges).IsEqualTo(1);
        await Assert.That(control.FactoryCalls).IsEqualTo(1);
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(control.IsArrangeValid).IsTrue();
    }
}
