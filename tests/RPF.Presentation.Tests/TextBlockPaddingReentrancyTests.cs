// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native parent layout rejection and committed padding mutation during inline callbacks.</summary>
[NotInParallel]
public sealed class TextBlockPaddingReentrancyTests
{
    /// <summary>Rejects nested calls without accepting their different constraints and recovers after property mutation.</summary>
    /// <param name="mode">The child callback that reenters its parent.</param>
    /// <param name="expected">The complete native event, constraint, exception and content-size trace.</param>
    /// <returns>The asynchronous native trace assertion.</returns>
    [Test]
    [Arguments("measure", """
before:size=0,0 baseline=NaN padding=5,7,11,13 child=0,0
child-measure:34,40
callback:size=0,0 baseline=NaN padding=5,7,11,13 child=0,0
nested-error:InvalidOperationException:Cannot call method while measure is in progress.
measured:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
after:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
child-arrange:18,14
recovered:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
""")]
    [Arguments("padding", """
before:size=0,0 baseline=NaN padding=5,7,11,13 child=0,0
child-measure:34,40
callback:size=0,0 baseline=NaN padding=5,7,11,13 child=0,0
outer-error:InvalidOperationException:Document tree or properties were modified during measure or arrange.
after:size=0,0 baseline=NaN padding=2,3,4,5 child=0,0
child-measure:44,52
child-arrange:18,14
recovered:size=24,22 baseline=14 padding=2,3,4,5 child=18,14
""")]
    [Arguments("arrange", """
before:size=0,0 baseline=NaN padding=5,7,11,13 child=0,0
child-measure:34,40
measured:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
child-arrange:18,14
callback:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
nested-error:InvalidOperationException:Cannot call method while arrange is in progress.
after:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
recovered:size=34,34 baseline=14 padding=5,7,11,13 child=18,14
""")]
    public async Task InlineLayoutReentrancyMatchesNative(string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(new Scenario(mode).Run());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo(expected);
    }

    /// <summary>Owns one font-independent inline object and its parent layout callbacks.</summary>
    private sealed class Scenario
    {
        /// <summary>The initial native content insets.</summary>
        private static readonly Thickness InitialPadding = new(5, 7, 11, 13);

        /// <summary>The insets committed before native mutation rejection.</summary>
        private static readonly Thickness ChangedPadding = new(2, 3, 4, 5);

        /// <summary>The outer parent measurement constraint.</summary>
        private static readonly Size OuterConstraint = new(50, 60);

        /// <summary>The prohibited nested measurement constraint.</summary>
        private static readonly Size NestedConstraint = new(100, 80);

        /// <summary>The requested callback.</summary>
        private readonly string _mode;

        /// <summary>The complete ordered callback observations.</summary>
        private readonly List<string> _trace = [];

        /// <summary>The actual inline object.</summary>
        private readonly CallbackChild _child;

        /// <summary>The parent whose formatter owns the original constraint.</summary>
        private readonly TextBlock _target;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="mode">The selected callback.</param>
        internal Scenario(string mode)
        {
            _mode = mode;
            _child = new(_trace);
            _target = new(new InlineUIContainer(_child)) { Padding = InitialPadding };
            if (mode == "arrange")
            {
                _child.Arranging = Reenter;
            }
            else
            {
                _child.Measuring = Reenter;
            }
        }

        /// <summary>Runs the first layout attempt and a separate recovery using the original outer constraint.</summary>
        /// <returns>The complete observable native trace.</returns>
        internal string Run()
        {
            Record("before");
            try
            {
                _target.Measure(OuterConstraint);
                Record("measured");
                if (_mode == "arrange")
                {
                    _target.Arrange(new(default(Point), NestedConstraint));
                }
            }
            catch (Exception exception)
            {
                _trace.Add($"outer-error:{exception.GetType().Name}:{exception.Message}");
            }

            Record("after");
            _target.InvalidateMeasure();
            _target.Measure(OuterConstraint);
            _target.Arrange(new(default(Point), OuterConstraint));
            Record("recovered");
            return string.Join('\n', _trace);
        }

        /// <summary>Attempts a distinct parent measurement after optionally committing a padding change.</summary>
        private void Reenter()
        {
            Record("callback");
            if (_mode == "padding")
            {
                _target.Padding = ChangedPadding;
            }

            try
            {
                _target.Measure(NestedConstraint);
                _trace.Add("nested-return");
            }
            catch (Exception exception)
            {
                _trace.Add($"nested-error:{exception.GetType().Name}:{exception.Message}");
            }
        }

        /// <summary>Records content geometry and padding independently of platform font metrics and global layout flag timing.</summary>
        /// <param name="name">The current callback.</param>
        private void Record(string name)
        {
            var padding = _target.Padding;
            var components = $"{padding.Left},{padding.Top},{padding.Right},{padding.Bottom}";
            _trace.Add($"{name}:size={_target.DesiredSize} baseline={_target.BaselineOffset:0.######} padding={components} child={_child.DesiredSize}");
        }
    }

    /// <summary>Provides an exact-size inline object with one-shot layout callbacks.</summary>
    /// <param name="trace">The shared callback trace.</param>
    private sealed class CallbackChild(List<string> trace) : FrameworkElement
    {
        /// <summary>The stable font-independent child allocation.</summary>
        private static readonly Size Allocation = new(18, 14);

        /// <summary>Gets or sets the first measurement callback.</summary>
        internal Action? Measuring { get; set; }

        /// <summary>Gets or sets the first arrangement callback.</summary>
        internal Action? Arranging { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            trace.Add($"child-measure:{availableSize}");
            var callback = Measuring;
            Measuring = null;
            callback?.Invoke();
            return Allocation;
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
