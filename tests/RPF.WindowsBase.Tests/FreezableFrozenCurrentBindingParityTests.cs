// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the WPF frozen-copy order around source and copy freeze policies.</summary>
public sealed class FreezableFrozenCurrentBindingParityTests
{
    /// <summary>The initial local value copied by the probes.</summary>
    private const int InitialValue = 7;

    /// <summary>The later value written to confirm the source remains mutable.</summary>
    private const int ReplacementValue = 9;

    /// <summary>The current scalar proposed on the bound target.</summary>
    private const string CurrentBindingValue = "current";

    /// <summary>The updated binding source value.</summary>
    private const string UpdatedBindingValue = "updated";

    /// <summary>Identifies the bound value shared by the source and its clones.</summary>
    private static readonly DependencyProperty BoundValueProperty = DependencyProperty.RegisterAttached(
        "FrozenBindingValue",
        typeof(object),
        typeof(FreezableFrozenCurrentBindingParityTests),
        new FrameworkPropertyMetadata(null));

    /// <summary>A plain one-way expression is copied by Clone but prevents freezing the copied expression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainBindingCopiesExpressionButCannotFreezeBaseCopy()
    {
        var model = new BindingSource();
        var source = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(source, BoundValueProperty, new Binding(nameof(BindingSource.Value)) { Source = model, Mode = BindingMode.OneWay });
        var copy = source.Clone();
        var copiedExpression = BindingOperations.GetBindingExpression(copy, BoundValueProperty);
        var failure = CaptureFailure(() => _ = source.GetAsFrozen());
        var sourceExpressionPreserved = ReferenceEquals(BindingOperations.GetBindingExpression(source, BoundValueProperty), expression);
        var sourceMutable = !source.IsFrozen;
        model.Value = UpdatedBindingValue;
        var sourceValue = source.GetValue(BoundValueProperty);
        var copyValue = copy.GetValue(BoundValueProperty);

        await Assert.That(copiedExpression).IsNotNull();
        await Assert.That(ReferenceEquals(copiedExpression, expression)).IsFalse();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(sourceExpressionPreserved).IsTrue();
        await Assert.That(sourceMutable).IsTrue();
        await Assert.That(sourceValue).IsEqualTo(UpdatedBindingValue);
        await Assert.That(copyValue).IsEqualTo(UpdatedBindingValue);
    }

    /// <summary>Base copies reject a projected current scalar while current copies snapshot it and preserve the source binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundCurrentScalarSeparatesBaseAndCurrentCopyBehavior()
    {
        var model = new BindingSource();
        var source = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(source, BoundValueProperty, new Binding(nameof(BindingSource.Value)) { Source = model, Mode = BindingMode.OneWay });
        source.SetCurrentValue(BoundValueProperty, CurrentBindingValue);
        var cloneFailure = CaptureFailure(() => _ = source.Clone());
        var frozenFailure = CaptureFailure(() => _ = source.GetAsFrozen());
        var current = source.CloneCurrentValue();
        var frozenCurrent = source.GetCurrentValueAsFrozen();
        var sourceExpressionPreserved = ReferenceEquals(BindingOperations.GetBindingExpression(source, BoundValueProperty), expression);
        var sourceMutable = !source.IsFrozen;
        model.Value = UpdatedBindingValue;
        var sourceValue = source.GetValue(BoundValueProperty);

        await Assert.That(cloneFailure).IsTypeOf<InvalidCastException>();
        await Assert.That(frozenFailure).IsTypeOf<InvalidCastException>();
        await Assert.That(current.GetValue(BoundValueProperty)).IsEqualTo(CurrentBindingValue);
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(frozenCurrent.GetValue(BoundValueProperty)).IsEqualTo(CurrentBindingValue);
        await Assert.That(frozenCurrent.IsFrozen).IsTrue();
        await Assert.That(sourceExpressionPreserved).IsTrue();
        await Assert.That(sourceMutable).IsTrue();
        await Assert.That(sourceValue).IsEqualTo(UpdatedBindingValue);
    }

    /// <summary>An equal-reference current proposal retains the ordinary binding copy path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualBoundCurrentValueKeepsBaseCopyExpression()
    {
        var model = new BindingSource();
        var source = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(source, BoundValueProperty, new Binding(nameof(BindingSource.Value)) { Source = model, Mode = BindingMode.OneWay });
        var initial = source.GetValue(BoundValueProperty);
        source.SetCurrentValue(BoundValueProperty, initial);
        var copy = source.Clone();
        var frozenFailure = CaptureFailure(() => _ = source.GetAsFrozen());
        var repeatedFailure = CaptureFailure(() => _ = source.GetAsFrozen());
        var current = source.CloneCurrentValue();
        var frozenCurrent = source.GetCurrentValueAsFrozen();
        var sourceBound = ReferenceEquals(BindingOperations.GetBindingExpression(source, BoundValueProperty), expression);
        var copyBound = BindingOperations.GetBindingExpression(copy, BoundValueProperty) is not null;
        var sourceMutable = !source.IsFrozen;
        model.Value = UpdatedBindingValue;
        var sourceValue = source.GetValue(BoundValueProperty);
        var copiedValue = copy.GetValue(BoundValueProperty);

        await Assert.That(frozenFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(repeatedFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(sourceBound).IsTrue();
        await Assert.That(copyBound).IsTrue();
        await Assert.That(sourceMutable).IsTrue();
        await Assert.That(sourceValue).IsEqualTo(UpdatedBindingValue);
        await Assert.That(copiedValue).IsEqualTo(UpdatedBindingValue);
        await Assert.That(current.GetValue(BoundValueProperty)).IsSameReferenceAs(initial);
        await Assert.That(frozenCurrent.GetValue(BoundValueProperty)).IsSameReferenceAs(initial);
        await Assert.That(frozenCurrent.IsFrozen).IsTrue();
    }

    /// <summary>A null current proposal over a nonnull binding fails base copies while current copies snapshot null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullBoundCurrentValueFailsBaseCopiesWithoutDetachingSource()
    {
        var model = new BindingSource();
        var source = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(source, BoundValueProperty, new Binding(nameof(BindingSource.Value)) { Source = model, Mode = BindingMode.OneWay });
        source.SetCurrentValue(BoundValueProperty, null!);
        var cloneFailure = CaptureFailure(() => _ = source.Clone());
        var frozenFailure = CaptureFailure(() => _ = source.GetAsFrozen());
        var repeatedFailure = CaptureFailure(() => _ = source.GetAsFrozen());
        var current = source.CloneCurrentValue();
        var frozenCurrent = source.GetCurrentValueAsFrozen();
        var sourceBound = ReferenceEquals(BindingOperations.GetBindingExpression(source, BoundValueProperty), expression);
        var sourceMutable = !source.IsFrozen;
        model.Value = UpdatedBindingValue;
        var sourceValue = source.GetValue(BoundValueProperty);

        await Assert.That(cloneFailure).IsTypeOf<NullReferenceException>();
        await Assert.That(frozenFailure).IsTypeOf<NullReferenceException>();
        await Assert.That(repeatedFailure).IsTypeOf<NullReferenceException>();
        await Assert.That(current.GetValue(BoundValueProperty)).IsNull();
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(frozenCurrent.GetValue(BoundValueProperty)).IsNull();
        await Assert.That(frozenCurrent.IsFrozen).IsTrue();
        await Assert.That(sourceBound).IsTrue();
        await Assert.That(sourceMutable).IsTrue();
        await Assert.That(sourceValue).IsEqualTo(UpdatedBindingValue);
    }

    /// <summary>A source-only veto does not run before the newly created copy is frozen.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceVetoDoesNotPrecedeCloneAndFreeze()
    {
        var trace = new CopyTrace { CopyCanFreeze = true };
        var source = new CopyProbe(trace, false, false) { Value = InitialValue };
        var copy = (CopyProbe)source.GetAsFrozen();
        var sequence = string.Join(",", trace.Events);
        var sourceCanFreeze = source.CanFreeze;
        var sourceFrozen = source.IsFrozen;
        source.Value = ReplacementValue;

        await Assert.That(sequence).IsEqualTo("create,copy,copy-check,copy-commit");
        await Assert.That(sourceCanFreeze).IsFalse();
        await Assert.That(sourceFrozen).IsFalse();
        await Assert.That(source.Value).IsEqualTo(ReplacementValue);
        await Assert.That(copy.IsFrozen).IsTrue();
        await Assert.That(copy.Value).IsEqualTo(InitialValue);
        await Assert.That(ReferenceEquals(source, copy)).IsFalse();
    }

    /// <summary>A copied instance can veto freezing after its copy hook has run without freezing the source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopyVetoFailsAfterCopyWithoutFreezingSource()
    {
        var trace = new CopyTrace { CopyCanFreeze = false };
        var source = new CopyProbe(trace, true, false) { Value = InitialValue };
        var failure = CaptureFailure(() => _ = source.GetAsFrozen());
        var sequence = string.Join(",", trace.Events);
        var copiedValue = trace.Copy!.Value;
        var copiedFrozen = trace.Copy.IsFrozen;
        var sourceFrozen = source.IsFrozen;
        source.Value = ReplacementValue;

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(sequence).IsEqualTo("create,copy,copy-check");
        await Assert.That(copiedValue).IsEqualTo(InitialValue);
        await Assert.That(copiedFrozen).IsFalse();
        await Assert.That(sourceFrozen).IsFalse();
        await Assert.That(source.Value).IsEqualTo(ReplacementValue);
    }

    /// <summary>A failure in the copy hook wins before any freeze check and leaves the source mutable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CopyHookExceptionPrecedesFreezeCheck()
    {
        var expected = new InvalidOperationException("copy hook");
        var trace = new CopyTrace { CopyCanFreeze = true, CopyFailure = expected };
        var source = new CopyProbe(trace, false, false) { Value = InitialValue };
        var failure = CaptureFailure(() => _ = source.GetAsFrozen());
        var sequence = string.Join(",", trace.Events);
        var sourceFrozen = source.IsFrozen;
        source.Value = ReplacementValue;

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(sequence).IsEqualTo("create,copy");
        await Assert.That(sourceFrozen).IsFalse();
        await Assert.That(source.Value).IsEqualTo(ReplacementValue);
    }

    /// <summary>Captures the exact exception without asserting inside a callback.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The thrown exception, if any.</returns>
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

    /// <summary>Records the order of creating, copying and freezing one fresh instance.</summary>
    private sealed class CopyTrace
    {
        /// <summary>Gets the ordered operation names.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets or sets whether the copy's freeze check succeeds.</summary>
        internal bool CopyCanFreeze { get; set; }

        /// <summary>Gets or sets an optional copy hook failure.</summary>
        internal Exception? CopyFailure { get; set; }

        /// <summary>Gets or sets the fresh copy.</summary>
        internal CopyProbe? Copy { get; set; }
    }

    /// <summary>Supplies observable values for the one-way binding.</summary>
    private sealed class BindingSource : System.ComponentModel.INotifyPropertyChanged
    {
        /// <summary>The binding's initial source value.</summary>
        private const string InitialBindingValue = "initial";

        /// <inheritdoc/>
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = InitialBindingValue;
    }

    /// <summary>Separates a source-only policy from the newly created copy's policy.</summary>
    /// <param name="trace">The shared operation trace.</param>
    /// <param name="canFreeze">Whether this instance accepts freezing.</param>
    /// <param name="isCopy">Whether this is the created copy.</param>
    private sealed class CopyProbe(CopyTrace trace, bool canFreeze, bool isCopy) : Freezable
    {
        /// <summary>Identifies the ordinary local value.</summary>
        private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(CopyProbe), new(0));

        /// <summary>Gets or sets the local value.</summary>
        internal int Value { get => (int)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            trace.Events.Add("create");
            return trace.Copy = new(trace, trace.CopyCanFreeze, true);
        }

        /// <inheritdoc/>
        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            trace.Events.Add("copy");
            if (trace.CopyFailure is { } failure)
            {
                throw failure;
            }

            base.GetAsFrozenCore(sourceFreezable);
        }

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isCopy)
            {
                trace.Events.Add(isChecking ? "copy-check" : "copy-commit");
            }
            else
            {
                trace.Events.Add("source-check");
            }

            return canFreeze && base.FreezeCore(isChecking);
        }
    }
}
