// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <content>Checks native target edits made while a source transfer prepares its value.</content>
public sealed partial class BindingSourceTransferDirtyParityNotificationTests
{
    /// <summary>The callback in the source value getter.</summary>
    private const string PreparationGetterPhase = "getter";

    /// <summary>The callback in notification-error availability.</summary>
    private const string PreparationHasErrorsPhase = "has-errors";

    /// <summary>The callback in notification-error enumeration.</summary>
    private const string PreparationErrorsPhase = "errors";

    /// <summary>A current-value target assignment.</summary>
    private const string PreparationCurrentAction = "current";

    /// <summary>An ordinary target assignment.</summary>
    private const string PreparationLocalAction = "local";

    /// <summary>An explicit target refresh.</summary>
    private const string PreparationTargetTrigger = "target";

    /// <summary>A genuine source notification.</summary>
    private const string PreparationNotifyTrigger = "notify";

    /// <summary>Replaces preparation-time edits with source while preserving every observed native phase.</summary>
    /// <param name="phase">The application callback that edits the target.</param>
    /// <param name="action">The target assignment API.</param>
    /// <param name="trigger">The source transfer trigger.</param>
    /// <returns>The complete native trace assertion.</returns>
    [Test]
    [Arguments(PreparationGetterPhase, PreparationCurrentAction, PreparationTargetTrigger)]
    [Arguments(PreparationHasErrorsPhase, PreparationCurrentAction, PreparationTargetTrigger)]
    [Arguments(PreparationErrorsPhase, PreparationCurrentAction, PreparationTargetTrigger)]
    [Arguments(PreparationGetterPhase, PreparationLocalAction, PreparationTargetTrigger)]
    [Arguments(PreparationHasErrorsPhase, PreparationLocalAction, PreparationTargetTrigger)]
    [Arguments(PreparationErrorsPhase, PreparationLocalAction, PreparationTargetTrigger)]
    [Arguments(PreparationGetterPhase, PreparationCurrentAction, PreparationNotifyTrigger)]
    [Arguments(PreparationHasErrorsPhase, PreparationCurrentAction, PreparationNotifyTrigger)]
    [Arguments(PreparationErrorsPhase, PreparationCurrentAction, PreparationNotifyTrigger)]
    [Arguments(PreparationGetterPhase, PreparationLocalAction, PreparationNotifyTrigger)]
    [Arguments(PreparationHasErrorsPhase, PreparationLocalAction, PreparationNotifyTrigger)]
    [Arguments(PreparationErrorsPhase, PreparationLocalAction, PreparationNotifyTrigger)]
    public async Task OrdinaryPreparationRetiresTargetEdit(string phase, string action, string trigger)
    {
        var result = await OnTargetThread(() => CapturePreparationTrace(phase, action, trigger));
        var final = trigger == PreparationNotifyTrigger ? ChangedSourceValue : FirstSourceValue;
        var expected = $"before:target={FirstSourceValue}:dirty=False | " +
            $"{phase}-before:target={FirstSourceValue}:dirty=False | " +
            $"{phase}-after:target=nested:dirty=False | " +
            "converter:target=nested:dirty=False | " +
            $"immediate:target={final}:dirty=False | " +
            $"settled:target={final}:dirty=False | called=True";
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Captures getter, notification validation and converter observations around actual target mutation.</summary>
    /// <param name="phase">The preparation callback.</param>
    /// <param name="action">The target assignment API.</param>
    /// <param name="trigger">The source trigger.</param>
    /// <returns>The complete synchronous and settled trace.</returns>
    private static string CapturePreparationTrace(string phase, string action, string trigger)
    {
        var source = new PreparationSource();
        var target = new TextBox();
        var armed = false;
        var entered = false;
        var log = new List<string>();
        BindingExpression? expression = null;
        void Snapshot(string current) => log.Add($"{current}:target={target.Text}:dirty={expression?.IsDirty}");
        source.Callback = current =>
        {
            if (!armed || entered || current != phase)
            {
                return;
            }

            entered = true;
            Snapshot($"{current}-before");
            ApplyPreparationEdit(action, target);
            Snapshot($"{current}-after");
        };
        var binding = new Binding(nameof(PreparationSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnNotifyDataErrors = true,
            Converter = new Converter(() =>
            {
                if (!armed)
                {
                    return;
                }

                Snapshot("converter");
            }),
        };
        expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        SettlePreparationTarget();
        armed = true;
        Snapshot("before");
        if (trigger == PreparationTargetTrigger)
        {
            expression.UpdateTarget();
        }
        else
        {
            source.Change(ChangedSourceValue);
        }

        Snapshot("immediate");
        SettlePreparationTarget();
        Snapshot("settled");
        return string.Join(" | ", log) + $" | called={entered}";
    }

    /// <summary>Uses the requested public target assignment without editing inside conversion.</summary>
    /// <param name="action">The assignment identity.</param>
    /// <param name="target">The bound text box.</param>
    private static void ApplyPreparationEdit(string action, TextBox target)
    {
        if (action == PreparationCurrentAction)
        {
            target.SetCurrentValue(TextBox.TextProperty, "nested");
        }
        else
        {
            target.SetValue(TextBox.TextProperty, "nested");
        }
    }

    /// <summary>Completes any queued native binding work before capturing settled state.</summary>
    private static void SettlePreparationTarget() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));

    /// <summary>Runs application callbacks during source resolution and notification validation.</summary>
    private sealed class PreparationSource : INotifyPropertyChanged, INotifyDataErrorInfo
    {
        /// <summary>The genuine source value.</summary>
        private string _value = FirstSourceValue;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged { add { } remove { } }

        /// <summary>Gets or sets the preparation observer.</summary>
        public Action<string>? Callback { get; set; }

        /// <summary>Gets or sets the observed source value.</summary>
        public string Value
        {
            get
            {
                Callback?.Invoke(PreparationGetterPhase);
                return _value;
            }

            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <inheritdoc/>
        public bool HasErrors
        {
            get
            {
                Callback?.Invoke(PreparationHasErrorsPhase);
                return true;
            }
        }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName)
        {
            Callback?.Invoke(PreparationErrorsPhase);
            return Array.Empty<object>();
        }

        /// <summary>Publishes a genuine source change without reading its application getter.</summary>
        /// <param name="value">The new source value.</param>
        internal void Change(string value)
        {
            _value = value;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }
}
