// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides isolated canonical, retained-Core and real template-child layout probes.</summary>
public sealed partial class ControlLayoutDispatchTests
{
    /// <summary>The centered horizontal origin of a 17-wide result inside the common allocation.</summary>
    private const double OffsetX = 43.5;

    /// <summary>The centered vertical origin of a 19-high result inside the common allocation.</summary>
    private const double OffsetY = 33.5;

    /// <summary>The maximum wait for a dedicated background access probe.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The actual owner measurement count after initial template attachment or a failed first pass.</summary>
    private const int TemplateOwnerMeasures = 2;

    /// <summary>The common available measurement space.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The actual child content size returned by the canonical hooks.</summary>
    private static readonly Size ChildSize = new(17, 19);

    /// <summary>The common arrangement rectangle, including its nonzero origin.</summary>
    private static readonly Rect Final = new(2, 3, 100, 80);

    /// <summary>Runs one ordinary public measurement and arrangement pass.</summary>
    /// <param name="element">The owner-thread element under observation.</param>
    private static void Layout(UIElement element)
    {
        element.Measure(availableSize: Available);
        element.Arrange(finalRect: Final);
    }

    /// <summary>Creates an unmeasured control whose real template factory retains the observed child.</summary>
    /// <returns>The control and the exact child returned by its retained template factory.</returns>
    private static (HookControl Control, HookChild Child) CreateTemplatedControl()
    {
        var control = new HookControl();
        var child = new HookChild();
        control.Template = new()
        {
            Factory = _ =>
            {
                control.FactoryCalls++;
                var callback = control.FactoryCallback;
                control.FactoryCallback = null;
                callback?.Invoke();
                return child;
            },
        };
        return (control, child);
    }

    /// <summary>Records canonical Control dispatch and optionally forwards to real template work.</summary>
    private class HookControl : Control
    {
        /// <summary>Gets whether the canonical hooks forward to the default template implementation.</summary>
        public bool ForwardToTemplate { get; init; } = true;

        /// <summary>Gets the actual canonical measurement callback count.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets the actual canonical arrangement callback count.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets or sets the actual template-factory invocation count.</summary>
        public int FactoryCalls { get; set; }

        /// <summary>Gets the actual template-application notification count.</summary>
        public int TemplateApplications { get; private set; }

        /// <summary>Gets or sets the callback cleared before the next factory invocation reenters layout.</summary>
        public Action? FactoryCallback { get; set; }

        /// <summary>Gets the retained template root so tests verify actual ownership.</summary>
        public FrameworkElement? AppliedRoot => TemplateRoot;

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            TemplateApplications++;
            base.OnApplyTemplate();
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Control parameter name against the older RPF inherited slot.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Control parameter name against the older RPF inherited slot.")]
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            return ForwardToTemplate ? base.MeasureOverride(constraint) : ChildSize;
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Control parameter name against the older RPF inherited slot.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Control parameter name against the older RPF inherited slot.")]
        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            Arranges++;
            return ForwardToTemplate ? base.ArrangeOverride(arrangeBounds) : ChildSize;
        }
    }

    /// <summary>Retains both old RPF Core overrides while forwarding each operation to its base route.</summary>
    private sealed class LegacyControl : HookControl
    {
        /// <summary>Gets the actual legacy measurement callback count.</summary>
        public int CoreMeasures { get; private set; }

        /// <summary>Gets the actual legacy arrangement callback count.</summary>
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

    /// <summary>Records the exact real template child's content callbacks and clears one-shot reentry first.</summary>
    private sealed class HookChild : FrameworkElement
    {
        /// <summary>Gets the actual child measurement count.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets the actual child arrangement count.</summary>
        public int Arranges { get; private set; }

        /// <summary>Gets or sets the callback cleared before the next child measurement invokes it.</summary>
        public Action? MeasureCallback { get; set; }

        /// <summary>Gets or sets the callback cleared before the next child arrangement invokes it.</summary>
        public Action? ArrangeCallback { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            var callback = MeasureCallback;
            MeasureCallback = null;
            callback?.Invoke();
            return ChildSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            Arranges++;
            var callback = ArrangeCallback;
            ArrangeCallback = null;
            callback?.Invoke();
            return finalSize;
        }
    }
}
