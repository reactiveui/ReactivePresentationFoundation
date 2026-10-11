// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using ValueSource = RPF.Presentation.Tests.FrameworkContentElementTwoWayBindingTests.Source;

namespace RPF.Presentation.Tests;

/// <summary>Shares mutable Freezable source-writing binding regressions with native WPF.</summary>
[NotInParallel]
public sealed class FreezableTwoWayBindingTests
{
    /// <summary>The source's initial value.</summary>
    private const string InitialValue = "first";

    /// <summary>The proposed target value.</summary>
    private const string TargetValue = "target";

    /// <summary>The source's subsequent notification.</summary>
    private const string ChangedValue = "changed";

    /// <summary>The normalized target proposal.</summary>
    private const string NormalizedValue = "TARGET";

    /// <summary>The deferred current value retained by the original.</summary>
    private const string PendingValue = "pending";

    /// <summary>The independent base clone's proposal.</summary>
    private const string CloneValue = "clone";

    /// <summary>The target metadata whose default mode permits source writes.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "FreezableTwoWayValue",
        typeof(object),
        typeof(FreezableTwoWayBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>The target metadata whose default trigger defers source writes.</summary>
    private static readonly DependencyProperty ExplicitProperty = DependencyProperty.RegisterAttached(
        "FreezableExplicitValue",
        typeof(object),
        typeof(FreezableTwoWayBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault) { DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit });

    /// <summary>Ordinary and current assignments retain the source-writing expression.</summary>
    /// <param name="mode">The explicit or metadata-selected transfer mode.</param>
    /// <param name="trigger">The explicit or metadata-selected update timing.</param>
    /// <param name="current">Whether the caller sets a current value directly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, false)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, true)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, false)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, true)]
    [Arguments(BindingMode.Default, UpdateSourceTrigger.Default, false)]
    [Arguments(BindingMode.Default, UpdateSourceTrigger.Default, true)]
    public async Task TargetEditsPreserveBinding(BindingMode mode, UpdateSourceTrigger trigger, bool current)
    {
        var source = new ValueSource();
        var target = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(ValueSource.Name))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = trigger,
        });
        if (current)
        {
            target.SetCurrentValue(ValueProperty, TargetValue);
        }
        else
        {
            target.SetValue(ValueProperty, TargetValue);
        }

        var written = source.Name;
        var raw = target.ReadLocalValue(ValueProperty);
        var dirty = expression.IsDirty;
        expression.UpdateSource();
        var after = source.Name;
        var canFreeze = target.CanFreeze;
        source.Name = ChangedValue;
        var forwarded = target.GetValue(ValueProperty);
        await Assert.That(written).IsEqualTo(trigger is UpdateSourceTrigger.Explicit or UpdateSourceTrigger.LostFocus ? InitialValue : TargetValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(dirty).IsEqualTo(trigger is UpdateSourceTrigger.Explicit or UpdateSourceTrigger.LostFocus);
        await Assert.That(after).IsEqualTo(TargetValue);
        await Assert.That(canFreeze).IsFalse();
        await Assert.That(forwarded).IsEqualTo(ChangedValue);
    }

    /// <summary>Freezable metadata can select an explicit default source-update trigger.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataDefaultTriggerIsExplicit()
    {
        var source = new ValueSource();
        var target = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(target, ExplicitProperty, new Binding(nameof(ValueSource.Name)) { Source = source });
        target.SetValue(ExplicitProperty, TargetValue);
        var before = source.Name;
        var dirty = expression.IsDirty;
        expression.UpdateSource();
        var after = source.Name;
        await Assert.That(before).IsEqualTo(InitialValue);
        await Assert.That(dirty).IsTrue();
        await Assert.That(after).IsEqualTo(TargetValue);
    }

    /// <summary>A rejected writable accessor retains the newly installed raw identity without reading its value.</summary>
    /// <param name="path">The source property without a public setter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(ValueSource.ReadOnly))]
    [Arguments(nameof(ValueSource.PrivateSet))]
    public async Task ReadOnlyFailureRetainsExpression(string path)
    {
        var source = new ValueSource();
        var target = new SolidColorBrush();
        var original = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(ValueSource.Name))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        var requested = new Binding(path) { Source = source, Mode = BindingMode.TwoWay };
        var failure = Capture(() => BindingOperations.SetBinding(target, ValueProperty, requested));
        var retained = BindingOperations.GetBindingExpressionBase(target, ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsNotSameReferenceAs(original);
        await Assert.That(retained?.ParentBindingBase).IsSameReferenceAs(requested);
        await Assert.That(raw).IsSameReferenceAs(retained);
        await Assert.That(source.ReadOnlyGets).IsEqualTo(0);
    }

    /// <summary>Source setter normalization and rejection preserve their native target and validation state.</summary>
    /// <param name="reject">Whether the source setter throws instead of normalizing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceWriteOutcomeRetainsBinding(bool reject)
    {
        var source = new ValueSource { RejectWrites = reject, NormalizeWrites = !reject };
        var target = new SolidColorBrush();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(ValueSource.Name))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            ValidatesOnExceptions = true,
        });
        var failure = Capture(() => target.SetValue(ValueProperty, TargetValue));
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        var error = expression.HasValidationError;
        await Assert.That(failure).IsNull();
        await Assert.That(value).IsEqualTo(reject ? TargetValue : NormalizedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(error).IsEqualTo(reject);
    }

    /// <summary>Base clones copy source-writing expressions while current clones capture independent scalars.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseAndCurrentClonesPreserveDifferentState()
    {
        var source = new ValueSource();
        var target = new SolidColorBrush();
        _ = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(ValueSource.Name))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        target.SetCurrentValue(ValueProperty, PendingValue);
        var clone = target.Clone();
        var current = target.CloneCurrentValue();
        var original = target.GetValue(ValueProperty);
        var cloneValue = clone.GetValue(ValueProperty);
        var currentValue = current.GetValue(ValueProperty);
        var clonedBinding = BindingOperations.GetBindingExpression(clone, ValueProperty);
        var currentBound = BindingOperations.IsDataBound(current, ValueProperty);
        clone.SetValue(ValueProperty, CloneValue);
        var sourceBefore = source.Name;
        clonedBinding!.UpdateSource();
        var sourceAfter = source.Name;
        await Assert.That(original).IsEqualTo(PendingValue);
        await Assert.That(cloneValue).IsEqualTo(InitialValue);
        await Assert.That(currentValue).IsEqualTo(PendingValue);
        await Assert.That(currentBound).IsFalse();
        await Assert.That(sourceBefore).IsEqualTo(InitialValue);
        await Assert.That(sourceAfter).IsEqualTo(CloneValue);
    }

    /// <summary>LostFocus rejects a nonframework target after installing its new identity and before reading its source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LostFocusAttachmentRetainsNewIdentity()
    {
        var source = new ValueSource();
        var target = new SolidColorBrush();
        var original = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(ValueSource.Name))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        var requested = new Binding(nameof(ValueSource.ReadOnly))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
        };
        var failure = Capture(() => BindingOperations.SetBinding(target, ValueProperty, requested));
        var retained = BindingOperations.GetBindingExpressionBase(target, ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsNotSameReferenceAs(original);
        await Assert.That(retained?.ParentBindingBase).IsSameReferenceAs(requested);
        await Assert.That(raw).IsSameReferenceAs(retained);
        await Assert.That(source.ReadOnlyGets).IsEqualTo(0);
    }

    /// <summary>Captures an attachment or source-write exception before asynchronous assertions.</summary>
    /// <param name="action">The operation under inspection.</param>
    /// <returns>The thrown failure, or null.</returns>
    private static Exception? Capture(Action action)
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
}
