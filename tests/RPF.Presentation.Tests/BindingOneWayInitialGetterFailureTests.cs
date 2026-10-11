// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Dynamic;
using System.Reflection;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks the visual target lifecycle after an initial critical source getter failure.</summary>
public sealed class BindingOneWayInitialGetterFailureTests
{
    /// <summary>The source value after recovery.</summary>
    private const string Recovered = "recovered";

    /// <summary>The target value before attachment.</summary>
    private const string Previous = "before";

    /// <summary>The pending target edit.</summary>
    private const string Edited = "edited";

    /// <summary>The binding fallback.</summary>
    private const string Fallback = "fallback";

    /// <summary>The number of target changes after an edit and invalidation.</summary>
    private const int EditAndInvalidationChanges = 2;

    /// <summary>Failed attachment retains the active expression and defers publication of a later source read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalDynamicGetterRetainsPendingValueAndBindingGroup()
    {
        var group = new BindingGroup { Name = "edit" };
        var target = new ObservedContentControl { Content = Previous, BindingGroup = group };
        target.Changes.Clear();
        var source = new DynamicSource { Target = target, Value = Recovered };
        var binding = new Binding("[key]") { Source = source, Mode = BindingMode.OneWay, BindingGroupName = "edit" };

        var failure = await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty);
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions).HasSingleItem();
        await Assert.That(group.BindingExpressions[0]).IsSameReferenceAs(expression);
        await Assert.That(source.ValueDuringFailedRead).IsNull();
        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);

        source.ThrowOnRead = false;
        var readsBeforeUpdate = source.ReadCount;
        expression.UpdateTarget();
        var readsAfterUpdate = source.ReadCount;
        await Assert.That(readsAfterUpdate).IsGreaterThan(readsBeforeUpdate);
        await Assert.That(target.Content).IsNull();
        await Assert.That(target.Changes.Count).IsEqualTo(0);

        target.InvalidateProperty(ContentControl.ContentProperty);

        await Assert.That(target.Content).IsEqualTo(Recovered);
        await Assert.That(source.ReadCount).IsEqualTo(readsAfterUpdate);
        await Assert.That(target.Changes.Count).IsEqualTo(1);
        await Assert.That(target.Changes[0]).IsEqualTo(((object?)null, (object?)Recovered));
        await Assert.That(BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)).IsSameReferenceAs(expression);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions).HasSingleItem();
        await Assert.That(group.BindingExpressions[0]).IsSameReferenceAs(expression);
    }

    /// <summary>A target edit before source recovery retains the appropriate WPF base on invalidation.</summary>
    /// <param name="mode">The binding direction.</param>
    /// <param name="recover">Whether to refresh the source before invalidating.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, false)]
    [Arguments(BindingMode.OneWay, true)]
    [Arguments(BindingMode.TwoWay, false)]
    [Arguments(BindingMode.TwoWay, true)]
    public async Task TargetEditBeforeGetterRecoveryMatchesWpf(BindingMode mode, bool recover)
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new NotifyingSource();
        var binding = new Binding(nameof(NotifyingSource.Value))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };
        var failure = await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!;

        target.SetCurrentValue(ContentControl.ContentProperty, Edited);
        expression.UpdateSource();
        await Assert.That(source.WriteCount).IsEqualTo(0);
        await Assert.That(target.Content).IsEqualTo(Edited);
        await Assert.That(target.Changes.Count).IsEqualTo(1);
        await Assert.That(target.Changes[0]).IsEqualTo(((object?)null, (object?)Edited));
        source.ThrowOnRead = false;
        if (recover)
        {
            expression.UpdateTarget();
        }

        target.InvalidateProperty(ContentControl.ContentProperty);
        var unrecovered = mode == BindingMode.OneWay ? Fallback : Edited;
        var expected = recover ? Recovered : unrecovered;
        await Assert.That(target.Content).IsEqualTo(expected);
        await Assert.That(target.Changes.Count).IsEqualTo(!recover && mode == BindingMode.TwoWay ? 1 : EditAndInvalidationChanges);
        await Assert.That(source.WriteCount).IsEqualTo(0);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A successful source notification remains cached until the pending target is invalidated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceNotificationRecoversPendingGetter()
    {
        var target = new ObservedContentControl();
        var source = new NotifyingSource();
        var binding = new Binding(nameof(NotifyingSource.Value)) { Source = source, Mode = BindingMode.OneWay };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();
        source.ThrowOnRead = false;

        source.Notify();

        await Assert.That(target.Content).IsNull();
        target.InvalidateProperty(ContentControl.ContentProperty);
        await Assert.That(target.Content).IsEqualTo(Recovered);
    }

    /// <summary>An edit after a successful getter recovery writes a TwoWay source and remains current.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayEditAfterGetterRecoveryWritesSource()
    {
        var target = new ObservedContentControl();
        var source = new NotifyingSource();
        var binding = new Binding(nameof(NotifyingSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        };
        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty)!;
        source.ThrowOnRead = false;
        expression.UpdateTarget();

        target.SetCurrentValue(ContentControl.ContentProperty, Edited);
        await Assert.That(source.WriteCount).IsEqualTo(1);
        target.InvalidateProperty(ContentControl.ContentProperty);

        await Assert.That(source.WriteCount).IsEqualTo(1);
        await Assert.That(source.Value).IsEqualTo(Edited);
        await Assert.That(target.Content).IsEqualTo(Edited);
    }

    /// <summary>The pending fallback uses the target property's WPF conversion policy.</summary>
    /// <param name="fallback">The supplied fallback value.</param>
    /// <param name="expected">The converted value or target default.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("42", 42D)]
    [Arguments("bad", 0D)]
    [Arguments(42, 0D)]
    public async Task FailedGetterConvertsFallbackForTarget(object fallback, double expected)
    {
        const double PreviousValue = 5D;
        var target = new ProgressBar { Value = PreviousValue };
        var source = new NotifyingSource();
        var binding = new Binding(nameof(NotifyingSource.Value)) { Source = source, Mode = BindingMode.OneWay, FallbackValue = fallback };
        await Assert.That(() => BindingOperations.SetBinding(target, ProgressBar.ValueProperty, binding)).Throws<TargetInvocationException>();
        await Assert.That(target.Value).IsEqualTo(0D);

        target.InvalidateProperty(ProgressBar.ValueProperty);

        await Assert.That(target.Value).IsEqualTo(expected);
    }

    /// <summary>An invalid null fallback fails only on invalidation and can be replaced by source recovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedGetterDefersInvalidNullFallback()
    {
        const double RecoveredNumber = 42D;
        var target = new ProgressBar();
        var source = new NotifyingSource { Value = "42" };
        var binding = new Binding(nameof(NotifyingSource.Value)) { Source = source, Mode = BindingMode.OneWay, FallbackValue = null };

        var failure = await Assert.That(() => BindingOperations.SetBinding(target, ProgressBar.ValueProperty, binding)).Throws<TargetInvocationException>();
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        var expression = BindingOperations.GetBindingExpression(target, ProgressBar.ValueProperty)!;
        await Assert.That(() => target.InvalidateProperty(ProgressBar.ValueProperty)).Throws<NullReferenceException>();
        await Assert.That(target.Value).IsEqualTo(0D);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        source.ThrowOnRead = false;
        expression.UpdateTarget();
        target.InvalidateProperty(ProgressBar.ValueProperty);
        await Assert.That(target.Value).IsEqualTo(RecoveredNumber);
    }

    /// <summary>A target edit inside the failing getter retains its WPF invalidation behavior.</summary>
    /// <param name="mode">The binding direction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.TwoWay)]
    public async Task InitialGetterCanEditTargetBeforeThrowing(BindingMode mode)
    {
        var target = new ObservedContentControl { Content = Previous };
        target.Changes.Clear();
        var source = new NotifyingSource { BeforeRead = () => target.SetCurrentValue(ContentControl.ContentProperty, Edited) };
        var binding = new Binding(nameof(NotifyingSource.Value))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = Fallback,
        };

        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty);
        await Assert.That(expression).IsNotNull();
        await Assert.That(target.Content).IsEqualTo(Edited);
        await Assert.That(source.WriteCount).IsEqualTo(0);
        target.InvalidateProperty(ContentControl.ContentProperty);
        await Assert.That(target.Content).IsEqualTo(mode == BindingMode.OneWay ? Fallback : Edited);
        await Assert.That(expression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(source.WriteCount).IsEqualTo(0);
    }

    /// <summary>A getter may replace the binding before its critical exception escapes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialGetterReplacementRemainsAuthoritative()
    {
        var target = new ObservedContentControl { Content = Previous };
        var replacementSource = new NotifyingSource { ThrowOnRead = false };
        var source = new NotifyingSource
        {
            BeforeRead = () => BindingOperations.SetBinding(
                target,
                ContentControl.ContentProperty,
                new Binding(nameof(NotifyingSource.Value)) { Source = replacementSource, Mode = BindingMode.OneWay }),
        };
        var binding = new Binding(nameof(NotifyingSource.Value)) { Source = source, Mode = BindingMode.OneWay };

        await Assert.That(() => BindingOperations.SetBinding(target, ContentControl.ContentProperty, binding)).Throws<TargetInvocationException>();

        var expression = BindingOperations.GetBindingExpression(target, ContentControl.ContentProperty);
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.ParentBinding.Source).IsSameReferenceAs(replacementSource);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.Content).IsEqualTo(Recovered);
    }

    /// <summary>Records effective content changes.</summary>
    private sealed class ObservedContentControl : ContentControl
    {
        /// <summary>Gets the observed content changes.</summary>
        internal List<(object? OldValue, object? NewValue)> Changes { get; } = [];

        /// <inheritdoc />
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            Changes.Add((oldContent, newContent));
            base.OnContentChanged(oldContent, newContent);
        }
    }

    /// <summary>Provides a dynamic indexer which initially throws a critical exception.</summary>
    private sealed class DynamicSource : DynamicObject, INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets or sets the target observed during the failed read.</summary>
        internal ObservedContentControl Target { get; set; } = null!;

        /// <summary>Gets or sets the value returned after recovery.</summary>
        internal string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets whether source reads fail.</summary>
        internal bool ThrowOnRead { get; set; } = true;

        /// <summary>Gets the number of indexer reads.</summary>
        internal int ReadCount { get; private set; }

        /// <summary>Gets the target value observed by the failing getter.</summary>
        internal object? ValueDuringFailedRead { get; private set; }

        /// <inheritdoc />
        public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
        {
            ReadCount++;
            if (ThrowOnRead)
            {
                ValueDuringFailedRead = Target.Content;
                throw new SecurityException("critical getter failure");
            }

            result = Value;
            return true;
        }
    }

    /// <summary>Provides a notifying property with a critical initial read failure.</summary>
    private sealed class NotifyingSource : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get
            {
                BeforeRead?.Invoke();
                return ThrowOnRead ? throw new SecurityException("critical getter failure") : field;
            }
            set
            {
                field = value;
                WriteCount++;
            }
        } = Recovered;

        /// <summary>Gets or sets whether reading the source fails.</summary>
        internal bool ThrowOnRead { get; set; } = true;

        /// <summary>Gets the number of source writes.</summary>
        internal int WriteCount { get; private set; }

        /// <summary>Gets or sets a callback invoked during a source read.</summary>
        internal Action? BeforeRead { get; set; }

        /// <summary>Raises a notification for the bound value.</summary>
        internal void Notify() => PropertyChanged?.Invoke(this, new(nameof(Value)));
    }
}
