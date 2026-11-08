// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks resource evaluation during empty visual precomputation.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class EmptyVisualResourceProbeTests
{
    /// <summary>An attached freezable can observe identity-transform precomputation.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
        "Probe",
        typeof(ProbeFreezable),
        typeof(EmptyVisualResourceProbeTests),
        new(null));

    /// <summary>Precomputing an empty visual still checks whether its transform can freeze.</summary>
    /// <param name="nested">Whether the transform belongs to an empty child.</param>
    /// <param name="geometry">Whether to query using geometry.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task EmptyVisualPrecomputationEvaluatesTransform(bool nested, bool geometry)
    {
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        var target = new ContainerVisual { Transform = transform };
        var root = new ContainerVisual();
        if (nested)
        {
            _ = root.Children.Add(target);
        }
        else
        {
            root = target;
        }

        probe.Armed = true;
        probe.ThrowOnCheck = true;
        Exception? failure = null;
        try
        {
            HitTestParameters parameters = geometry
                ? new GeometryHitTestParameters(new RectangleGeometry(new Rect(0, 0, 1, 1)))
                : new PointHitTestParameters(new Point(0, 0));
            VisualTreeHelper.HitTest(root, null, static _ => HitTestResultBehavior.Continue, parameters);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(probe.Calls).IsGreaterThan(0);
    }

    /// <summary>A clean empty subtree does not rerun its resource checks until invalidated.</summary>
    /// <param name="nested">Whether the transform belongs to an empty child.</param>
    /// <returns>A task representing the assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CleanEmptySubtreeDoesNotRecheckTransform(bool nested)
    {
        var probe = new ProbeFreezable();
        var transform = new MatrixTransform();
        transform.SetValue(ProbeProperty, probe);
        var target = new ContainerVisual { Transform = transform };
        var root = new ContainerVisual();
        if (nested)
        {
            _ = root.Children.Add(target);
        }
        else
        {
            root = target;
        }

        probe.Armed = true;
        _ = VisualTreeHelper.HitTest(root, new(0, 0));
        var first = probe.Calls;
        _ = VisualTreeHelper.HitTest(root, new(0, 0));
        var second = probe.Calls;
        target.Offset = new(1, 0);
        _ = VisualTreeHelper.HitTest(root, new(0, 0));
        var third = probe.Calls;

        await Assert.That(first).IsGreaterThan(0);
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(third).IsGreaterThan(second);
    }

    /// <summary>Throws from its user-defined freeze check after being armed.</summary>
    private sealed class ProbeFreezable : Freezable
    {
        /// <summary>Gets or sets a value indicating whether to throw.</summary>
        public bool Armed { get; set; }

        /// <summary>Gets or sets whether a check throws.</summary>
        public bool ThrowOnCheck { get; set; }

        /// <summary>Gets the number of armed checks.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (Armed)
            {
                Calls++;
                if (ThrowOnCheck)
                {
                    throw new InvalidOperationException("The probe was evaluated.");
                }
            }

            return base.FreezeCore(isChecking);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeFreezable();
    }
}
