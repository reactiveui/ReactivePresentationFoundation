// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks UpdateSource dirty-state transitions against native WPF.</summary>
[NotInParallel]
public sealed class BindingExpressionUpdateSourceDirtyParityTests
{
    /// <summary>The initial source value.</summary>
    private const string InitialValue = "initial";

    /// <summary>The proposed target value.</summary>
    private const string EditedValue = "edited";

    /// <summary>The number of writes after a second explicit update.</summary>
    private const int TwoWrites = 2;

    /// <summary>Non-source-writing modes retain the explicit update request as dirty.</summary>
    /// <param name="mode">The non-source-writing mode.</param>
    /// <param name="kind">The target type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, "run")]
    [Arguments(BindingMode.OneWay, "textblock")]
    [Arguments(BindingMode.OneWay, "textbox")]
    [Arguments(BindingMode.OneTime, "run")]
    [Arguments(BindingMode.OneTime, "textblock")]
    [Arguments(BindingMode.OneTime, "textbox")]
    public async Task ExplicitUpdateOfNonWritingBindingRemainsDirty(BindingMode mode, string kind)
    {
        var result = await OnTargetThread(() =>
        {
            var source = new Source();
            var (target, property) = CreateTarget(kind);
            var expression = (BindingExpression)BindingOperations.SetBinding(target, property, new Binding(nameof(Source.Value))
            {
                Source = source, Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
            Settle();
            var before = expression.IsDirty;
            expression.UpdateSource();
            var after = expression.IsDirty;
            expression.UpdateTarget();
            return (before, after, afterTarget: expression.IsDirty, source.Value, source.Writes, targetValue: (string)target.GetValue(property));
        });
        await Assert.That(result.before).IsFalse();
        await Assert.That(result.after).IsTrue();
        await Assert.That(result.afterTarget).IsFalse();
        await Assert.That(result.Value).IsEqualTo(InitialValue);
        await Assert.That(result.Writes).IsEqualTo(0);
        await Assert.That(result.targetValue).IsEqualTo(InitialValue);
    }

    /// <summary>Successful writes clear the pending request; rejected writes stay dirty until recovery.</summary>
    /// <param name="reject">Whether the first explicit write is rejected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TwoWayExplicitUpdateReportsSuccessOrValidationFailure(bool reject)
    {
        var result = await OnTargetThread(() =>
        {
            var source = new Source();
            var target = new TextBox();
            var rule = new RejectRule { Reject = reject };
            var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
            binding.ValidationRules.Add(rule);
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            Settle();
            var initial = expression.IsDirty;
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
            var edited = expression.IsDirty;
            expression.UpdateSource();
            var first = (dirty: expression.IsDirty, hasError: expression.HasError, value: source.Value, writes: source.Writes);
            rule.Reject = false;
            expression.UpdateSource();
            return (initial, edited, first, finalDirty: expression.IsDirty, finalError: expression.HasError, finalValue: source.Value, finalWrites: source.Writes);
        });
        await Assert.That(result.initial).IsFalse();
        await Assert.That(result.edited).IsTrue();
        await Assert.That(result.first.dirty).IsEqualTo(reject);
        await Assert.That(result.first.hasError).IsEqualTo(reject);
        await Assert.That(result.first.value).IsEqualTo(reject ? InitialValue : EditedValue);
        await Assert.That(result.first.writes).IsEqualTo(reject ? 0 : 1);
        await Assert.That(result.finalDirty).IsFalse();
        await Assert.That(result.finalError).IsFalse();
        await Assert.That(result.finalValue).IsEqualTo(EditedValue);
        await Assert.That(result.finalWrites).IsEqualTo(reject ? 1 : TwoWrites);
    }

    /// <summary>LostFocus acts on existing pending work and does not create a request for a clean expression.</summary>
    /// <param name="mode">The binding mode.</param>
    /// <param name="edit">Whether to edit the target before focus is lost.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, false)]
    [Arguments(BindingMode.OneWay, true)]
    [Arguments(BindingMode.TwoWay, false)]
    [Arguments(BindingMode.TwoWay, true)]
    public async Task LostFocusProcessesOnlyPendingChanges(BindingMode mode, bool edit)
    {
        var result = await OnTargetThread(() =>
        {
            var source = new Source();
            var target = new TextBox();
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source, Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
            });
            Settle();
            if (edit)
            {
                target.SetCurrentValue(TextBox.TextProperty, EditedValue);
            }

            var before = expression.IsDirty;
            target.RaiseEvent(new(UIElement.LostFocusEvent));
            return (before, after: expression.IsDirty, source.Value, source.Writes, target.Text);
        });
        await Assert.That(result.before).IsEqualTo(mode == BindingMode.TwoWay && edit);
        await Assert.That(result.after).IsFalse();
        await Assert.That(result.Value).IsEqualTo(mode == BindingMode.TwoWay && edit ? EditedValue : InitialValue);
        await Assert.That(result.Writes).IsEqualTo(mode == BindingMode.TwoWay && edit ? 1 : 0);
        await Assert.That(result.Text).IsEqualTo(edit ? EditedValue : InitialValue);
    }

    /// <summary>Checks focus loss after a non-writing explicit update left a pending request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LostFocusDoesNotClearOneWayExplicitUpdateRequest()
    {
        var result = await OnTargetThread(static () =>
        {
            var source = new Source();
            var target = new TextBox();
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source, Mode = BindingMode.OneWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
            });
            Settle();
            expression.UpdateSource();
            var before = expression.IsDirty;
            target.RaiseEvent(new(UIElement.LostFocusEvent));
            return (before, after: expression.IsDirty, source.Value, source.Writes);
        });
        await Assert.That(result.before).IsTrue();
        await Assert.That(result.after).IsTrue();
        await Assert.That(result.Value).IsEqualTo(InitialValue);
        await Assert.That(result.Writes).IsEqualTo(0);
    }

    /// <summary>A single reentrant explicit update from the source setter remains observable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceSetterCanReenterUpdateSource()
    {
        var result = await OnTargetThread(static () =>
        {
            var source = new Source();
            var target = new TextBox();
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
            {
                Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            });
            Settle();
            var during = false;
            source.OnWrite = () =>
            {
                during = expression.IsDirty;
                source.OnWrite = null;
                expression.UpdateSource();
            };
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
            expression.UpdateSource();
            return (during, after: expression.IsDirty, source.Value, source.Writes);
        });
        await Assert.That(result.during).IsTrue();
        await Assert.That(result.after).IsFalse();
        await Assert.That(result.Value).IsEqualTo(EditedValue);
        await Assert.That(result.Writes).IsEqualTo(TwoWrites);
    }

    /// <summary>Creates the requested binding target.</summary>
    /// <param name="kind">The target type.</param>
    /// <returns>The target and its text property.</returns>
    private static (DependencyObject Target, DependencyProperty Property) CreateTarget(string kind) => kind switch
    {
        "run" => (new Run(), Run.TextProperty),
        "textblock" => (new TextBlock(), TextBlock.TextProperty),
        _ => (new TextBox(), TextBox.TextProperty),
    };

    /// <summary>Completes deferred native binding setup; RPF setup is synchronous.</summary>
    private static void Settle()
    {
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(() => { }));
#else
        // RPF binding initialization is synchronous and requires no dispatcher pump.
#endif
    }

    /// <summary>Runs native WPF operations on an STA; RPF operations run on the caller.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The captured result.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action()); }
            catch (Exception exception) { completion.SetException(exception); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>A switchable raw-value validation rule.</summary>
    private sealed class RejectRule : ValidationRule
    {
        /// <summary>Gets or sets a value indicating whether to reject the update.</summary>
        public bool Reject { get; set; }

        /// <inheritdoc />
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) =>
            Reject ? new ValidationResult(false, "rejected") : ValidationResult.ValidResult;
    }

    /// <summary>A source that counts writes and exposes a setter callback.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the setter callback.</summary>
        public Action? OnWrite { get; set; }

        /// <summary>Gets the number of source writes.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets the bound value.</summary>
        public string Value
        {
            get;
            set
            {
                Writes++;
                field = value;
                OnWrite?.Invoke();
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = InitialValue;
    }
}
