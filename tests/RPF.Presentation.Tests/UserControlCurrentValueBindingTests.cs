// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks binding-preserving current values on reusable controls with callback-owned state.</summary>
[NotInParallel]
public sealed class UserControlCurrentValueBindingTests
{
    /// <summary>The initial binding-source value.</summary>
    private const double InitialProgress = 17D;

    /// <summary>The deliberately over-range current value.</summary>
    private const double RequestedProgress = 125D;

    /// <summary>The deliberately under-range replacement current value.</summary>
    private const double ReplacementProgress = -5D;

    /// <summary>The coerced upper boundary.</summary>
    private const double MaximumProgress = 100D;

    /// <summary>The later binding-source value.</summary>
    private const double UpdatedProgress = 72D;

    /// <summary>The accepted local binding replacement.</summary>
    private const double LocalProgress = 41D;

    /// <summary>A current value preserves a late-context binding through coercion and callback reentry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetCurrentValuePreservesLateDataContextBindingWithReadOnlyCallback()
    {
        var source = new Source { Progress = InitialProgress };
        var control = new CallbackControl();
        var host = new Border { Child = control };
        var expression = control.SetBinding(
            nameof(CallbackControl.Progress),
            new(nameof(Source.Progress)));

        host.DataContext = source;
        control.SetCurrentValue(CallbackControl.ProgressProperty, RequestedProgress);

        await Assert.That(control.Progress).IsEqualTo(MaximumProgress);
        await Assert.That(ReferenceEquals(expression, BindingOperations.GetBindingExpression(control, CallbackControl.ProgressProperty))).IsTrue();

        control.SetCurrentValue(CallbackControl.ProgressProperty, ReplacementProgress);

        await Assert.That(control.Progress).IsEqualTo(0D);
        await Assert.That(ReferenceEquals(expression, BindingOperations.GetBindingExpression(control, CallbackControl.ProgressProperty))).IsTrue();

        var invalidRejected = false;
        try
        {
            control.Progress = double.NaN;
        }
        catch (ArgumentException)
        {
            invalidRejected = true;
        }

        await Assert.That(invalidRejected).IsTrue();
        await Assert.That(ReferenceEquals(expression, BindingOperations.GetBindingExpression(control, CallbackControl.ProgressProperty))).IsTrue();

        source.Progress = UpdatedProgress;

        await Assert.That(control.Progress).IsEqualTo(UpdatedProgress);
        await Assert.That(ReferenceEquals(expression, BindingOperations.GetBindingExpression(control, CallbackControl.ProgressProperty))).IsTrue();
        await Assert.That(control.Revision).IsGreaterThan(0);
    }

    /// <summary>A valid local assignment still replaces a one-way binding after validation succeeds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidLocalAssignmentReplacesOneWayBinding()
    {
        var source = new Source { Progress = InitialProgress };
        var control = new CallbackControl();
        var host = new Border { Child = control, DataContext = source };
        _ = control.SetBinding(
            nameof(CallbackControl.Progress),
            new(nameof(Source.Progress)));

        control.Progress = LocalProgress;
        source.Progress = UpdatedProgress;

        await Assert.That(control.Progress).IsEqualTo(LocalProgress);
        await Assert.That(ReferenceEquals(control.Parent, host)).IsTrue();
        await Assert.That(BindingOperations.GetBindingExpression(control, CallbackControl.ProgressProperty)).IsNull();
    }

    /// <summary>Provides a notifying binding source.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>The equality tolerance for source values.</summary>
        private const double ProgressTolerance = 0.001D;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the current progress.</summary>
        public double Progress
        {
            get;
            set
            {
                if (Math.Abs(field - value) < ProgressTolerance)
                {
                    return;
                }

                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Progress)));
            }
        }
    }

    /// <summary>Matches the reusable sample's validated, coerced, and callback-bearing property shape.</summary>
    private sealed class CallbackControl : UserControl
    {
        /// <summary>Identifies the progress property.</summary>
        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            nameof(Progress),
            typeof(double),
            typeof(CallbackControl),
            new FrameworkPropertyMetadata(0D, OnProgressChanged, static (_, value) => Math.Clamp((double)value, 0D, MaximumProgress)),
            static value => value is double number && double.IsFinite(number));

        /// <summary>Identifies the read-only revision property.</summary>
        public static readonly DependencyProperty RevisionProperty;

        /// <summary>Authorizes revision writes.</summary>
        private static readonly DependencyPropertyKey RevisionPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Revision),
            typeof(int),
            typeof(CallbackControl),
            new FrameworkPropertyMetadata(0));

        /// <summary>Publishes the read-only property identity.</summary>
        static CallbackControl() => RevisionProperty = RevisionPropertyKey.DependencyProperty;

        /// <summary>Initializes a new instance of the <see cref="CallbackControl"/> class.</summary>
        public CallbackControl()
        {
            var meter = new ProgressBar();
            var binding = new Binding(nameof(Progress)) { Source = this };
            Content = meter;
            _ = BindingOperations.SetBinding(
                meter,
                ProgressBar.ValueProperty,
                binding);
        }

        /// <summary>Gets or sets progress.</summary>
        public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

        /// <summary>Gets the number of accepted progress changes.</summary>
        public int Revision => (int)GetValue(RevisionProperty);

        /// <summary>Advances callback-owned read-only state.</summary>
        /// <param name="owner">The changed control.</param>
        /// <param name="args">The progress change.</param>
        private static void OnProgressChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            var control = (CallbackControl)owner;
            control.SetValue(RevisionPropertyKey, control.Revision + 1);
        }
    }
}
