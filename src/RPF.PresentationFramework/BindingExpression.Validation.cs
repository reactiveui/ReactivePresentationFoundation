// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Provides validation and notification policies for a single-source binding expression.</content>
public sealed partial class BindingExpression
{
    /// <inheritdoc/>
    internal override void NotifyDataErrorsChanged()
    {
        if (_multiChild is { } multiChild)
        {
            multiChild.NotifyDataErrorsChanged();
            return;
        }

        if (IsDetached)
        {
            return;
        }

        if (Target.CheckAccess())
        {
            RefreshNotificationErrors();
        }
        else if (System.Threading.Interlocked.CompareExchange(ref _notifyDataErrorsChangePending, 1, 0) == 0)
        {
            _ = Target.Dispatcher.BeginInvoke(RefreshQueuedNotificationErrors);
        }
    }

    /// <summary>Runs application rules for one source-update stage.</summary>
    /// <param name="value">The value supplied to each rule.</param>
    /// <param name="step">The current validation step.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step)
        => ValidateRules(value, step, out _);

    /// <summary>Runs application rules for one source-update stage.</summary>
    /// <param name="value">The value supplied to each rule.</param>
    /// <param name="step">The current validation step.</param>
    /// <param name="ranDataErrorRule">Whether an explicit synchronous data-error rule participated.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateRules(object? value, ValidationStep step, out bool ranDataErrorRule)
    {
        var recoveredError = GetStageError(step);
        ranDataErrorRule = false;
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (rule.ValidationStep != step)
            {
                continue;
            }

            ranDataErrorRule |= rule is DataErrorValidationRule;

            if (!ValidateRule(rule, value))
            {
                return false;
            }
        }

        if (ReferenceEquals(ValidationError, recoveredError))
        {
            UpdateValidationError(null);
        }

        return !IsDetached;
    }

    /// <summary>Runs rules that explicitly opt into source-to-target validation.</summary>
    /// <param name="rawTargetValue">The current unconverted target value.</param>
    /// <param name="sourceValue">The current unconverted source value.</param>
    /// <param name="ranDataErrorRule">Whether an explicit synchronous data-error rule participated.</param>
    /// <returns>Whether every applicable rule accepted the value.</returns>
    private bool ValidateTargetUpdatedRules(object? rawTargetValue, object? sourceValue, out bool ranDataErrorRule)
    {
        ranDataErrorRule = false;
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (!rule.ValidatesOnTargetUpdated)
            {
                continue;
            }

            ranDataErrorRule |= rule is DataErrorValidationRule;

            var value = rule.ValidationStep switch
            {
                ValidationStep.RawProposedValue => rawTargetValue,
                ValidationStep.ConvertedProposedValue or ValidationStep.UpdatedValue or ValidationStep.CommittedValue => sourceValue,
                _ => throw new InvalidOperationException($"The validation rule '{rule}' has an unknown validation step '{rule.ValidationStep}'."),
            };
            if (!ValidateRule(rule, value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs one validation rule and publishes its failure.</summary>
    /// <param name="rule">The applicable rule.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the rule accepted the value.</returns>
    private bool ValidateRule(ValidationRule rule, object? value)
    {
        if (!IsPriorityValidationCurrent())
        {
            return false;
        }

        var result = rule.Validate(value, ParentBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture, this)
            ?? throw new InvalidOperationException("A validation rule returned null.");
        if (IsDetached || !IsPriorityValidationCurrent())
        {
            return false;
        }

        if (result.IsValid)
        {
            return true;
        }

        UpdateValidationError(new(rule, this, result.ErrorContent, null));
        return false;
    }

    /// <summary>Gets whether source-update exceptions participate in validation.</summary>
    /// <param name="sourceWrite">Whether the exception came from writing the source, where a binding group also turns it into an error.</param>
    /// <returns>Whether an exception rule, the convenience property or the binding group is active.</returns>
    private bool UsesExceptionValidation(bool sourceWrite) =>
        ParentBinding.ValidatesOnExceptions || FindRule<ExceptionValidationRule>() is not null || (sourceWrite && BindingGroup is not null);

    /// <summary>Converts a caught source setter failure into a validation error.</summary>
    /// <param name="exception">The reflection or application exception.</param>
    /// <param name="sourceWrite">Whether the exception came from writing the source.</param>
    private void PublishExceptionValidationError(Exception exception, bool sourceWrite = false) =>
        ProcessSourceException(exception, UsesExceptionValidation(sourceWrite), ParentBinding.UpdateSourceExceptionFilter);

    /// <summary>Applies the implicit synchronous source validation requested by the binding flag.</summary>
    /// <returns>Whether synchronous source validation currently reports no error.</returns>
    private bool ApplyImplicitDataErrorValidation()
    {
        if (!IsPriorityValidationCurrent())
        {
            return false;
        }

        var content = GetDataError();
        if (IsDetached || !IsPriorityValidationCurrent())
        {
            return false;
        }

        if (content is null)
        {
            if (ReferenceEquals(ValidationError?.RuleInError, DataErrorValidationRule.Instance))
            {
                UpdateValidationError(null);
            }

            return true;
        }

        UpdateValidationError(new(DataErrorValidationRule.Instance, this, content, null));
        return false;
    }

    /// <summary>Gets the current synchronous validation message.</summary>
    /// <returns>The nonempty validation message, if any.</returns>
    private string? GetDataError()
    {
        var propertyName = _source.SourcePropertyName;
        if (!ParentBinding.ValidatesOnDataErrors || _source.SourceItem is not IDataErrorInfo dataErrors || string.IsNullOrEmpty(propertyName))
        {
            return null;
        }

        try
        {
            var message = dataErrors[propertyName];
            return string.IsNullOrEmpty(message) ? null : message;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            return null;
        }
    }

    /// <summary>Finds the first explicitly configured built-in validation rule.</summary>
    /// <typeparam name="TRule">The rule type.</typeparam>
    /// <returns>The configured rule, if present.</returns>
    private TRule? FindRule<TRule>()
        where TRule : ValidationRule
    {
        foreach (var rule in ParentBinding.ValidationRules)
        {
            if (rule is TRule typed)
            {
                return typed;
            }
        }

        return null;
    }

    /// <summary>Runs one coalesced cross-thread notification refresh on the target dispatcher.</summary>
    private void RefreshQueuedNotificationErrors()
    {
        System.Threading.Volatile.Write(ref _notifyDataErrorsChangePending, 0);
        RefreshNotificationErrors();
    }

    /// <summary>Re-evaluates asynchronous validation errors on the target thread.</summary>
    private void RefreshNotificationErrors()
    {
        if (IsDetached)
        {
            return;
        }

        RefreshNotifyDataErrorSubscriptions();
        var rule = NotifyDataErrorValidationRule.Instance;
        if (!ParentBinding.ValidatesOnNotifyDataErrors)
        {
            UpdateNotifyValidationErrors(rule, []);
            return;
        }

        if (!TryGetNotifyDataErrors(out var errors))
        {
            return;
        }

        UpdateNotifyValidationErrors(rule, errors);
    }

    /// <summary>Tracks both the bound property owner and its current value through weak subscriptions.</summary>
    private void RefreshNotifyDataErrorSubscriptions()
    {
        var observesChanges = ParentBinding.ValidatesOnNotifyDataErrors && IsDynamicBinding;
        var owner = observesChanges ? _source.SourceItem as INotifyDataErrorInfo : null;
        var value = observesChanges ? _source.Value as INotifyDataErrorInfo : null;
        if (ReferenceEquals(owner, value))
        {
            value = null;
        }

        var revision = ++_notifySubscriptionRevision;
        ReplaceNotifyDataErrorSubscription(ref _notifyDataErrorOwnerSubscription, owner, _source.SourcePropertyName ?? string.Empty, revision);
        ReplaceNotifyDataErrorSubscription(ref _notifyDataErrorValueSubscription, value, string.Empty, revision);
    }

    /// <summary>Replaces one weak error subscription when its source identity changes.</summary>
    /// <param name="subscription">The owned subscription slot.</param>
    /// <param name="source">The desired source.</param>
    /// <param name="propertyName">The property queried for errors.</param>
    /// <param name="revision">The refresh revision that selected the desired source.</param>
    private void ReplaceNotifyDataErrorSubscription(
        ref ExpressionErrorsSubscription? subscription,
        INotifyDataErrorInfo? source,
        string propertyName,
        ulong revision)
    {
        if (!OwnsNotifySubscriptionRevision(revision) || subscription?.Matches(source, propertyName) == true || (subscription is null && source is null))
        {
            return;
        }

        var previous = subscription;
        subscription = null;
        previous?.Dispose();
        if (source is null || !OwnsNotifySubscriptionRevision(revision))
        {
            return;
        }

        var replacement = ExpressionErrorsSubscription.Create(this, source, propertyName);
        subscription = replacement;
        try
        {
            replacement.Register();
        }
        catch (Exception registrationFailure)
        {
            ClearNotifyDataErrorSubscription(ref subscription, replacement);
            throw RetireFailedNotifyDataErrorSubscription(replacement, registrationFailure);
        }

        if (ReferenceEquals(subscription, replacement))
        {
            return;
        }

        replacement.Dispose();
    }

    /// <summary>Checks whether a subscription replacement still owns the current binding state.</summary>
    /// <param name="revision">The proposed replacement revision.</param>
    /// <returns>Whether no reentrant refresh invalidated the operation.</returns>
    private bool OwnsNotifySubscriptionRevision(ulong revision) => !IsDetached && revision == _notifySubscriptionRevision;

    /// <summary>Collects every property- and value-level notification error.</summary>
    /// <param name="errors">The merged current payload set; an empty set that allocates nothing when no source can report errors.</param>
    /// <returns>Whether every application query completed successfully.</returns>
    private bool TryGetNotifyDataErrors(out IReadOnlyList<object?> errors)
    {
        errors = [];
        try
        {
            if (!IsDynamicBinding)
            {
                if (ParentBinding.ValidatesOnNotifyDataErrors && _source.SourceItem is INotifyDataErrorInfo source)
                {
                    List<object?> reported = [];
                    errors = reported;
                    ExpressionErrorsSubscription.ReadErrors(source, _source.SourcePropertyName ?? string.Empty, reported);
                }

                return true;
            }

            if (_notifyDataErrorOwnerSubscription is null && _notifyDataErrorValueSubscription is null)
            {
                return true;
            }

            List<object?> merged = [];
            errors = merged;
            if (_notifyDataErrorOwnerSubscription is { } owner)
            {
                ExpressionErrorsSubscription.ReadErrors(owner.Source, owner.PropertyName, merged);
                if (ReferenceEquals(owner.Source, _source.Value))
                {
                    ExpressionErrorsSubscription.ReadErrors(owner.Source, string.Empty, merged);
                }
            }

            if (_notifyDataErrorValueSubscription is { } value)
            {
                ExpressionErrorsSubscription.ReadErrors(value.Source, value.PropertyName, merged);
            }

            return true;
        }
        catch (Exception exception) when (!IsCriticalException(exception))
        {
            return false;
        }
    }

    /// <summary>Detaches the asynchronous validation source while retaining the first cleanup failure.</summary>
    /// <param name="failure">The first captured cleanup failure, if any.</param>
    private void ReleaseNotifyDataErrors(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var owner = _notifyDataErrorOwnerSubscription;
        var value = _notifyDataErrorValueSubscription;
        _notifyDataErrorOwnerSubscription = null;
        _notifyDataErrorValueSubscription = null;
        ReleaseSubscription(owner, ref failure);
        ReleaseSubscription(value, ref failure);
    }
}
