// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Owns deterministic native queue scenarios and records every actual layout callback.</summary>
public sealed partial class UIElementLayoutQueueTests
{
    /// <summary>Owns a single dispatcher, one border parent and its observed child.</summary>
    private sealed class Scenario
    {
        /// <summary>The changed explicit child width.</summary>
        private const double ChangedExplicitWidth = 25;

        /// <summary>The accepted explicit root constraint.</summary>
        private static readonly Size Constraint = new(100, 80);

        /// <summary>The accepted explicit root slot.</summary>
        private static readonly Rect Slot = new(default(Point), Constraint);

        /// <summary>The asymmetric-free native border inset.</summary>
        private static readonly Thickness Insets = new(3);

        /// <summary>The child constraint after subtracting the border inset.</summary>
        private static readonly Size ChildConstraint = new(94, 74);

        /// <summary>The independent dirty-child requests.</summary>
        private static readonly Dictionary<string, Action<Scenario>> Changes = new(StringComparer.Ordinal)
        {
            ["collapse"] = static scenario => scenario._child.Visibility = Visibility.Collapsed,
            ["start-collapsed"] = static scenario => scenario._child.Visibility = Visibility.Hidden,
            ["focusable"] = static scenario => scenario._child.Focusable = true,
            ["measure"] = static scenario => scenario._child.InvalidateMeasure(),
            ["size"] = static scenario => scenario.Grow(),
            ["width"] = static scenario => scenario.SetWidth(),
            ["arrange"] = static scenario => scenario._child.InvalidateArrange(),
            ["visual"] = static scenario => scenario._child.InvalidateVisual(),
            ["align"] = static scenario => scenario._child.HorizontalAlignment = HorizontalAlignment.Right,
            ["parent-measure"] = static scenario => scenario._child.SetValue(Leaf.ParentMeasureProperty, 1),
            ["parent-arrange"] = static scenario => scenario._child.SetValue(Leaf.ParentArrangeProperty, 1),
            ["child-update"] = static scenario => scenario.Grow(),
            ["unrelated-update"] = static scenario => scenario.Grow(),
            ["pump"] = static scenario => scenario.Grow(),
            ["suppress-parent"] = static scenario => scenario.SuppressParent(),
            ["manual-child"] = static scenario => scenario.MeasureChild(),
            ["self-measure"] = static scenario => scenario.RequestSelfMeasure(),
            ["self-arrange"] = static scenario => scenario.RequestSelfArrange(),
            ["never-arranged"] = static scenario => scenario._child.InvalidateMeasure(),
            ["never-measured"] = static scenario => scenario._child.InvalidateMeasure(),
        };

        /// <summary>The complete ordered observations.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The observed child.</summary>
        private readonly Leaf _child;

        /// <summary>The border owning the accepted input constraint and slot.</summary>
        private readonly Root _root;

        /// <summary>The requested native transition.</summary>
        private readonly string _mode;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="mode">The requested native transition.</param>
        internal Scenario(string mode)
        {
            _mode = mode;
            _child = new(_trace);
            if (mode == "start-collapsed")
            {
                _child.Visibility = Visibility.Collapsed;
            }

            _root = new(_trace) { Child = _child, Padding = Insets };
        }

        /// <summary>Runs a single mutation and two explicit or dispatcher-driven flushes.</summary>
        /// <returns>The complete native observation trace.</returns>
        internal string Run()
        {
            Record("initial");
            if (_mode != "never-measured")
            {
                _root.Measure(Constraint);
            }

            if (_mode is not ("never-measured" or "never-arranged"))
            {
                _root.Arrange(Slot);
            }

            Record("ready");
            Changes[_mode](this);
            Record("changed");
            Flush();
            Record("updated");
            if (_mode == "collapse")
            {
                _child.Visibility = Visibility.Visible;
                Record("restored");
            }

            _root.UpdateLayout();
            Record("again");
            return string.Join('\n', _trace);
        }

        /// <summary>Captures native validity flags in a culture-independent form.</summary>
        /// <param name="element">The observed layout element.</param>
        /// <returns>The current measure and arrange validity.</returns>
        private static string Flags(UIElement element) => $"{element.IsMeasureValid}/{element.IsArrangeValid}";

        /// <summary>Records both the local flags and the retained sizes before or after a transition.</summary>
        /// <param name="name">The observation boundary.</param>
        private void Record(string name) => _trace.Add($"{name}:root={Flags(_root)}:{_root.DesiredSize}/{_root.RenderSize} child={Flags(_child)}:{_child.DesiredSize}/{_child.RenderSize}");

        /// <summary>Changes the child's desired size through measurement metadata.</summary>
        private void Grow()
        {
            const double changedWidth = 32;
            _child.SetValue(Leaf.NaturalProperty, changedWidth);
        }

        /// <summary>Changes the child's explicit width through standard framework metadata.</summary>
        private void SetWidth() => _child.Width = ChangedExplicitWidth;

        /// <summary>Observes a desired-size callback that deliberately omits the base invalidation.</summary>
        private void SuppressParent()
        {
            _root.SuppressParent = true;
            Grow();
        }

        /// <summary>Measures the child independently before flushing the root's resulting request.</summary>
        private void MeasureChild()
        {
            Grow();
            _child.Measure(ChildConstraint);
            Record("manually-measured");
        }

        /// <summary>Requests an ignored same-phase invalidation in a measured attached child.</summary>
        private void RequestSelfMeasure()
        {
            _child.Measuring = _child.InvalidateMeasure;
            _child.InvalidateMeasure();
        }

        /// <summary>Requests an ignored same-phase invalidation in an arranged attached child.</summary>
        private void RequestSelfArrange()
        {
            _child.Arranging = _child.InvalidateArrange;
            _child.InvalidateArrange();
        }

        /// <summary>Drains the shared queue from the selected public entry or a native dispatcher frame.</summary>
        private void Flush()
        {
            if (_mode == "child-update")
            {
                _child.UpdateLayout();
            }
            else if (_mode == "unrelated-update")
            {
                new UIElement().UpdateLayout();
            }
            else if (_mode == "pump")
            {
                var frame = new DispatcherFrame();
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
                Dispatcher.PushFrame(frame);
            }
            else
            {
                _root.UpdateLayout();
            }
        }
    }

    /// <summary>Records real parent callbacks while permitting native desired-size notification suppression.</summary>
    /// <param name="trace">The ordered scenario observations.</param>
    private sealed class Root(List<string> trace) : Border
    {
        /// <summary>Gets or sets whether the protected callback deliberately omits the base implementation.</summary>
        internal bool SuppressParent { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            trace.Add($"root-measure:{constraint}");
            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            trace.Add($"root-arrange:{finalSize}");
            return base.ArrangeOverride(finalSize);
        }

        /// <inheritdoc/>
        protected override void OnChildDesiredSizeChanged(UIElement child)
        {
            trace.Add($"desired:{child.DesiredSize}");
            if (SuppressParent)
            {
                return;
            }

            base.OnChildDesiredSizeChanged(child);
        }
    }

    /// <summary>Provides explicit native metadata without any platform font dependency.</summary>
    /// <param name="trace">The ordered scenario observations.</param>
    private sealed class Leaf(List<string> trace) : FrameworkElement
    {
        /// <summary>The desired width used by actual measurement.</summary>
        internal static readonly DependencyProperty NaturalProperty = DependencyProperty.Register(
            "Natural",
            typeof(double),
            typeof(Leaf),
            new FrameworkPropertyMetadata(18D, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>The explicit parent measurement request.</summary>
        internal static readonly DependencyProperty ParentMeasureProperty = DependencyProperty.Register(
            "ParentMeasure",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        /// <summary>The explicit parent arrangement request.</summary>
        internal static readonly DependencyProperty ParentArrangeProperty = DependencyProperty.Register(
            "ParentArrange",
            typeof(int),
            typeof(Leaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentArrange));

        /// <summary>Gets or sets the one-shot measurement callback.</summary>
        internal Action? Measuring { get; set; }

        /// <summary>Gets or sets the one-shot arrangement callback.</summary>
        internal Action? Arranging { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            const double naturalHeight = 14;
            trace.Add($"child-measure:{availableSize}");
            var callback = Measuring;
            Measuring = null;
            callback?.Invoke();
            return new((double)GetValue(NaturalProperty)!, naturalHeight);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            trace.Add($"child-arrange:{finalSize}");
            var callback = Arranging;
            Arranging = null;
            callback?.Invoke();
            return finalSize;
        }
    }
}
