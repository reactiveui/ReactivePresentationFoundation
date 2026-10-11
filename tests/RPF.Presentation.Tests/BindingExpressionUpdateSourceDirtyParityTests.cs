// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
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

    /// <summary>The accepted value used after raw validation recovery.</summary>
    private const string AcceptedValue = "accepted";

    /// <summary>The active expression status label.</summary>
    private const string ActiveStatus = "Active";

    /// <summary>The detached expression status label.</summary>
    private const string DetachedStatus = "Detached";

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
            var before = ReadIsDirty(expression);
            expression.UpdateSource();
            var after = ReadIsDirty(expression);
            expression.UpdateTarget();
            return (before, after, afterTarget: ReadIsDirty(expression), source.Value, source.Writes, targetValue: (string)target.GetValue(property));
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
            var initial = ReadIsDirty(expression);
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
            var edited = ReadIsDirty(expression);
            expression.UpdateSource();
            var first = (dirty: ReadIsDirty(expression), hasError: expression.HasError, value: source.Value, writes: source.Writes);
            rule.Reject = false;
            expression.UpdateSource();
            return (initial, edited, first, finalDirty: ReadIsDirty(expression), finalError: expression.HasError, finalValue: source.Value, finalWrites: source.Writes);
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

    /// <summary>ConvertBack DoNothing clears the explicit update request for both direct and recovered raw-error paths.</summary>
    /// <param name="recoverRawError">Whether to first reject and then recover a raw proposed value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConvertBackDoNothingClearsDirtyAfterDirectOrRecoveredRawValidation(bool recoverRawError)
    {
        var result = await OnTargetThread(() =>
        {
            var source = new Source();
            var target = new TextBox();
            var rule = new RejectRule { Reject = recoverRawError };
            var binding = new Binding(nameof(Source.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                Converter = new DoNothingConverter(),
            };
            binding.ValidationRules.Add(rule);
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            Settle();

            var initiallyDirty = ReadIsDirty(expression);
            var editedDirty = false;
            if (recoverRawError)
            {
                target.SetCurrentValue(TextBox.TextProperty, "rejected");
                expression.UpdateSource();
            }
            else
            {
                target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);
                editedDirty = ReadIsDirty(expression);
                expression.UpdateSource();
            }

            var afterFirstUpdateDirty = ReadIsDirty(expression);
            var firstUpdateHasError = expression.HasError;
            rule.Reject = false;
            target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);
            editedDirty |= ReadIsDirty(expression);
            expression.UpdateSource();
            return (initiallyDirty, afterFirstUpdateDirty, firstUpdateHasError, editedDirty,
                finalDirty: ReadIsDirty(expression), expression.HasError, source.Value, source.Writes, target.Text);
        });

        await Assert.That(result.initiallyDirty).IsFalse();
        await Assert.That(result.afterFirstUpdateDirty).IsEqualTo(recoverRawError);
        await Assert.That(result.firstUpdateHasError).IsEqualTo(recoverRawError);
        await Assert.That(result.editedDirty).IsTrue();
        await Assert.That(result.finalDirty).IsFalse();
        await Assert.That(result.HasError).IsFalse();
        await Assert.That(result.Value).IsEqualTo(InitialValue);
        await Assert.That(result.Writes).IsEqualTo(0);
        await Assert.That(result.Text).IsEqualTo(AcceptedValue);
    }

    /// <summary>Nested updates and clearing the binding during ConvertBack preserve native DoNothing dirty-state behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantNestedDoNothingAndClearBindingRemainActiveAndClean()
    {
        var result = await OnTargetThread(RunReentrantNestedDoNothingAndClearBinding);

        await Assert.That(result.initialStatus).IsEqualTo(ActiveStatus);
        await Assert.That(result.statusAtOuterEntry).IsEqualTo(ActiveStatus);
        await Assert.That(result.dirtyAtOuterEntry).IsTrue();
        await Assert.That(result.statusAfterNestedUpdate).IsEqualTo(ActiveStatus);
        await Assert.That(result.dirtyAfterNestedUpdate).IsFalse();
        await Assert.That(result.statusAfterClear).IsEqualTo(DetachedStatus);
        await Assert.That(result.dirtyAfterClear).IsFalse();
        await Assert.That(result.finalStatus).IsEqualTo(DetachedStatus);
        await Assert.That(result.finalDirty).IsFalse();
        await Assert.That(result.sourceValue).IsEqualTo(InitialValue);
        await Assert.That(result.sourceWrites).IsEqualTo(0);
        await Assert.That(result.targetText).IsEqualTo(string.Empty);
        await Assert.That(result.hasBinding).IsFalse();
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

            var before = ReadIsDirty(expression);
            target.RaiseEvent(new(UIElement.LostFocusEvent));
            return (before, after: ReadIsDirty(expression), source.Value, source.Writes, target.Text);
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
            var before = ReadIsDirty(expression);
            target.RaiseEvent(new(UIElement.LostFocusEvent));
            return (before, after: ReadIsDirty(expression), source.Value, source.Writes);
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
                during = ReadIsDirty(expression);
                source.OnWrite = null;
                expression.UpdateSource();
            };
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
            expression.UpdateSource();
            return (during, after: ReadIsDirty(expression), source.Value, source.Writes);
        });
        await Assert.That(result.during).IsTrue();
        await Assert.That(result.after).IsFalse();
        await Assert.That(result.Value).IsEqualTo(EditedValue);
        await Assert.That(result.Writes).IsEqualTo(TwoWrites);
    }

    /// <summary>Runs a nested update and clear from inside the outer ConvertBack callback.</summary>
    /// <returns>The observed expression and source state.</returns>
    private static (string initialStatus, string? statusAtOuterEntry, bool dirtyAtOuterEntry,
        string? statusAfterNestedUpdate, bool dirtyAfterNestedUpdate, string? statusAfterClear,
        bool dirtyAfterClear, string finalStatus, bool finalDirty, string sourceValue, int sourceWrites,
        string targetText, bool hasBinding) RunReentrantNestedDoNothingAndClearBinding()
    {
        var source = new Source();
        var target = new TextBox();
        var depth = 0;
        BindingExpression? expression = null;
        string? statusAtOuterEntry = null;
        var dirtyAtOuterEntry = false;
        string? statusAfterNestedUpdate = null;
        var dirtyAfterNestedUpdate = true;
        string? statusAfterClear = null;
        var dirtyAfterClear = true;
        var converter = new CallbackDoNothingConverter(() =>
        {
            var currentDepth = depth;
            depth++;
            if (currentDepth != 0)
            {
                return;
            }

            statusAtOuterEntry = expression!.Status.ToString();
            dirtyAtOuterEntry = ReadIsDirty(expression);
            target.SetCurrentValue(TextBox.TextProperty, "nested");
            expression.UpdateSource();
            statusAfterNestedUpdate = expression.Status.ToString();
            dirtyAfterNestedUpdate = ReadIsDirty(expression);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            statusAfterClear = expression.Status.ToString();
            dirtyAfterClear = ReadIsDirty(expression);
        });
        expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        });
        Settle();
        var initialStatus = expression.Status.ToString();
        target.SetCurrentValue(TextBox.TextProperty, "outer");
        expression.UpdateSource();
        return (initialStatus, statusAtOuterEntry, dirtyAtOuterEntry, statusAfterNestedUpdate,
            dirtyAfterNestedUpdate, statusAfterClear, dirtyAfterClear, expression.Status.ToString(),
            ReadIsDirty(expression), source.Value, source.Writes, target.Text,
            BindingOperations.IsDataBound(target, TextBox.TextProperty));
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

    /// <summary>Reads the dirty-state property from RPF or the nonpublic native WPF binding expression.</summary>
    /// <param name="expression">The binding expression.</param>
    /// <returns>Whether an explicit source update remains pending.</returns>
    private static bool ReadIsDirty(BindingExpression expression)
    {
        for (var current = expression.GetType(); current is not null; current = current.BaseType)
        {
            var property = current.GetProperty("IsDirty", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                return (bool)property.GetValue(expression)!;
            }
        }

        throw new InvalidOperationException("BindingExpression IsDirty property was not found.");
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

    /// <summary>A converter that leaves the proposed target value unapplied to the source.</summary>
    private sealed class DoNothingConverter : IValueConverter
    {
        /// <inheritdoc />
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
    }

    /// <summary>A converter that invokes its callback and then leaves the source unchanged.</summary>
    /// <param name="callback">The action to run during ConvertBack.</param>
    private sealed class CallbackDoNothingConverter(Action callback) : IValueConverter
    {
        /// <inheritdoc />
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callback();
            return Binding.DoNothing;
        }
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
