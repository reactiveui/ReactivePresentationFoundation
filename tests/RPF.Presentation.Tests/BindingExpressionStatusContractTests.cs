// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public binding status contract and stable lifecycle states.</summary>
[NotInParallel]
public sealed class BindingExpressionStatusContractTests
{
    /// <summary>The target value proposed to a source update.</summary>
    private const string ProposedText = "changed";

    /// <summary>The nested binding path used by recovery cases.</summary>
    private const string ChildValuePath = "Child.Value";

    /// <summary>The fallback used by unavailable source and converter tests.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The value used when a failed source path recovers.</summary>
    private const string RecoveredText = "recovered";

    /// <summary>The numeric fallback used for a failed opacity conversion.</summary>
    private const double FallbackOpacity = 0.25;

    /// <summary>The rule calls needed to reject a proposal and then accept its retry.</summary>
    private const int RejectedAndRecoveredRuleCalls = 2;

    /// <summary>The nullable-number target's position in the conversion matrix.</summary>
    private const int NullableNumberKind = 2;

    /// <summary>The stable names and numeric values of the public binding status members.</summary>
    private const string ExpectedStatusValues = "Unattached=0,Inactive=1,Active=2,Detached=3,AsyncRequestPending=4,PathError=5,UpdateTargetError=6,UpdateSourceError=7";

    /// <summary>Controls the source-update behavior used by the status regression.</summary>
    private enum SourceUpdateFailure
    {
        /// <summary>Transfers the converted value.</summary>
        None,

        /// <summary>Throws from the source setter.</summary>
        ThrowSetter,

        /// <summary>Returns the unset sentinel from ConvertBack.</summary>
        Unset,

        /// <summary>Returns the do-nothing sentinel from ConvertBack.</summary>
        DoNothing,
    }

    /// <summary>Checks the public status property shape and exact enum values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusApiHasStablePublicShapeAndValues()
    {
        var property = typeof(BindingExpressionBase).GetProperty(
            nameof(BindingExpressionBase.Status),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var actualValues = new StringBuilder();
        foreach (var name in Enum.GetNames<BindingStatus>())
        {
            if (actualValues.Length > 0)
            {
                _ = actualValues.Append(',');
            }

            _ = actualValues.Append(name).Append('=').Append((int)Enum.Parse<BindingStatus>(name));
        }

        await Assert.That(property is not null).IsTrue();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(BindingStatus));
        await Assert.That(property.GetMethod is { IsPublic: true, IsStatic: false, IsVirtual: false }).IsTrue();
        await Assert.That(property.SetMethod is null).IsTrue();
        await Assert.That(actualValues.ToString()).IsEqualTo(ExpectedStatusValues);
    }

    /// <summary>Checks active, path-error, and detached states on retained expressions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusTracksActivationPathFailureAndClearBinding()
    {
        var result = await OnSta(static () =>
        {
            var source = new Source { Text = "value" };
            var activeTarget = new TextBlock();
            var activeBinding = new Binding(nameof(Source.Text)) { Source = source };
            var active = BindingOperations.SetBinding(
                activeTarget,
                TextBlock.TextProperty,
                activeBinding);
            var activeStatus = active.Status;

            var pathErrorTarget = new TextBlock();
            var missingBinding = new Binding("Missing") { Source = source };
            var pathError = BindingOperations.SetBinding(
                pathErrorTarget,
                TextBlock.TextProperty,
                missingBinding);

            BindingOperations.ClearBinding(activeTarget, TextBlock.TextProperty);
            return (
                activeStatus,
                pathErrorStatus: pathError.Status,
                detached: active.Status);
        });

        await Assert.That(result.activeStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.pathErrorStatus).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>Checks detached validation skips clean proposals and rejects pending proposals before calling application rules.</summary>
    /// <param name="twoWay">Whether the clean expression supports source updates.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedCleanExpressionValidatesWithoutRunningRules(bool twoWay)
    {
        var result = await OnSta(() =>
        {
            var source = new Source { Text = RecoveredText };
            var target = new TextBox();
            var rule = new DetachmentRule();
            var binding = new Binding(nameof(Source.Text))
            {
                Source = source,
                Mode = twoWay ? BindingMode.TwoWay : BindingMode.OneWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            };
            binding.ValidationRules.Add(rule);
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            var attachedValid = expression.ValidateWithoutUpdate();
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            var detachedValid = expression.ValidateWithoutUpdate();
            return (attachedValid, detachedValid, expression.Status, expression.IsDirty, rule.Calls, source.Text);
        });

        await Assert.That(result.attachedValid).IsTrue();
        await Assert.That(result.detachedValid).IsTrue();
        await Assert.That(result.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(result.IsDirty).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(0);
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks detachment clears errors while retaining a pending validation obligation.</summary>
    /// <param name="validateFirst">Whether to publish a rejected raw proposal before detaching.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachedDirtyExpressionRejectsValidationBeforeApplicationRules(bool validateFirst)
    {
        var result = await OnSta(() =>
        {
            var source = new Source { Text = RecoveredText };
            var target = new TextBox();
            var rule = new DetachmentRule();
            var binding = new Binding(nameof(Source.Text))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            };
            binding.ValidationRules.Add(rule);
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            target.Text = ProposedText;
            var rejected = validateFirst && !expression.ValidateWithoutUpdate();
            var hadError = expression.HasValidationError;
            var calls = rule.Calls;
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            Exception? failure = null;
            try
            {
                _ = expression.ValidateWithoutUpdate();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (rejected, hadError, calls, afterCalls: rule.Calls, failure,
                expression.Status, expression.IsDirty, expression.HasValidationError,
                targetHasError: Validation.GetHasError(target), source.Text);
        });

        await Assert.That(result.rejected).IsEqualTo(validateFirst);
        await Assert.That(result.hadError).IsEqualTo(validateFirst);
        await Assert.That(result.failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(result.afterCalls).IsEqualTo(result.calls);
        await Assert.That(result.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(result.IsDirty).IsTrue();
        await Assert.That(result.HasValidationError).IsFalse();
        await Assert.That(result.targetHasError).IsFalse();
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks a completed target refresh retires a pending ordinary or priority-child validation proposal.</summary>
    /// <param name="priority">Whether a priority expression owns the source binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TargetRefreshClearsPendingValidationBeforeDetachment(bool priority)
    {
        var result = await OnSta(() =>
        {
            var source = new Source { Text = RecoveredText };
            var target = new TextBox();
            var rule = new PendingValidationRule(ValidationStep.RawProposedValue);
            var child = new Binding(nameof(Source.Text))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            };
            child.ValidationRules.Add(rule);
            BindingExpression active;
            if (priority)
            {
                var binding = new PriorityBinding();
                binding.Bindings.Add(child);
                var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
                active = (BindingExpression)expression.ActiveBindingExpression!;
            }
            else
            {
                active = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, child);
            }

            target.Text = ProposedText;
            var dirtyBeforeRefresh = active.IsDirty;
            var pendingValid = active.ValidateWithoutUpdate();
            var pendingCalls = rule.Calls;
            active.UpdateTarget();
            var refreshedValue = target.Text;
            var retained = ReferenceEquals(BindingOperations.GetBindingExpression(target, TextBox.TextProperty), active);
            var refreshedValid = active.ValidateWithoutUpdate();
            var refreshedCalls = rule.Calls;
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            var detachedValid = active.ValidateWithoutUpdate();
            return (dirtyBeforeRefresh, pendingValid, pendingCalls, refreshedValue, retained,
                refreshedValid, refreshedCalls, detachedValid, active.Status, active.IsDirty,
                finalCalls: rule.Calls, source.Text);
        });

        await Assert.That(result.dirtyBeforeRefresh).IsTrue();
        await Assert.That(result.pendingValid).IsTrue();
        await Assert.That(result.pendingCalls).IsEqualTo(1);
        await Assert.That(result.refreshedValue).IsEqualTo(RecoveredText);
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.refreshedValid).IsTrue();
        await Assert.That(result.refreshedCalls).IsEqualTo(result.pendingCalls);
        await Assert.That(result.detachedValid).IsTrue();
        await Assert.That(result.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(result.IsDirty).IsFalse();
        await Assert.That(result.finalCalls).IsEqualTo(result.pendingCalls);
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks a failed setter retains validation work after its dirty update lifetime ends.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachedFailedSourceUpdateStillRequiresValidation()
    {
        var result = await OnSta(static () =>
        {
            var source = new SourceUpdateModel { ThrowOnSet = true };
            var target = new TextBox();
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(SourceUpdateModel.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            });
            target.Text = ProposedText;
            expression.UpdateSource();
            var dirty = expression.IsDirty;
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            Exception? failure = null;
            try
            {
                _ = expression.ValidateWithoutUpdate();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (dirty, failure, expression.Status, expression.HasValidationError, source.Value);
        });

        await Assert.That(result.dirty).IsFalse();
        await Assert.That(result.failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(result.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(result.HasValidationError).IsFalse();
        await Assert.That(result.Value).IsEqualTo(SourceUpdateModel.InitialValue);
    }

    /// <summary>Checks a no-op conversion validates without accepting the pending source proposal.</summary>
    /// <param name="updateSource">Whether to complete the no-op source update before detachment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DoNothingValidationPreservesProposalUntilSourceUpdate(bool updateSource)
    {
        var result = await OnSta(() =>
        {
            var source = new SourceUpdateModel();
            var target = new TextBox();
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(SourceUpdateModel.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                Converter = new SourceUpdateConverter { Failure = SourceUpdateFailure.DoNothing },
            });
            target.Text = ProposedText;
            var valid = expression.ValidateWithoutUpdate();
            var dirty = expression.IsDirty;
            if (updateSource)
            {
                expression.UpdateSource();
            }

            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            Exception? failure = null;
            var detachedValid = false;
            try
            {
                detachedValid = expression.ValidateWithoutUpdate();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (valid, dirty, detachedValid, threw: failure is not null, expression.IsDirty, source.Value);
        });

        await Assert.That(result.valid).IsTrue();
        await Assert.That(result.dirty).IsTrue();
        await Assert.That(result.detachedValid).IsEqualTo(updateSource);
        await Assert.That(result.threw).IsEqualTo(!updateSource);
        await Assert.That(result.IsDirty).IsEqualTo(!updateSource);
        await Assert.That(result.Value).IsEqualTo(SourceUpdateModel.InitialValue);
    }

    /// <summary>Checks an updated group member retains validation until the committed stage succeeds.</summary>
    /// <param name="commit">Whether the group should complete the committed stage.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BindingGroupUpdateRetainsValidationUntilCommit(bool commit)
    {
        var result = await OnSta(() =>
        {
            var source = new Source { Text = RecoveredText };
            var group = new BindingGroup();
            var target = new TextBox { DataContext = source, BindingGroup = group };
            var rule = new PendingValidationRule(ValidationStep.RawProposedValue);
            var binding = new Binding(nameof(Source.Text)) { Mode = BindingMode.TwoWay };
            binding.ValidationRules.Add(rule);
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            target.Text = ProposedText;
            var updated = group.UpdateSources();
            var committed = commit && group.CommitEdit();
            var beforeCalls = rule.Calls;
            var valid = expression.ValidateWithoutUpdate();
            var afterCalls = rule.Calls;
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            var detachedValid = false;
            Exception? failure = null;
            try
            {
                detachedValid = expression.ValidateWithoutUpdate();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            return (updated, committed, valid, beforeCalls, afterCalls, detachedValid,
                threw: failure is not null, expression.IsDirty, source.Text);
        });

        await Assert.That(result.updated).IsTrue();
        await Assert.That(result.committed).IsEqualTo(commit);
        await Assert.That(result.valid).IsTrue();
        await Assert.That(result.afterCalls - result.beforeCalls).IsEqualTo(commit ? 0 : 1);
        await Assert.That(result.detachedValid).IsEqualTo(commit);
        await Assert.That(result.threw).IsEqualTo(!commit);
        await Assert.That(result.IsDirty).IsFalse();
        await Assert.That(result.Text).IsEqualTo(ProposedText);
    }

    /// <summary>Checks clean group commits skip binding rules while a rejected committed stage can be retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingGroupCommittedRulesRunOnlyWhileValidationIsPending()
    {
        var result = await OnSta(static () =>
        {
            var source = new Source { Text = RecoveredText };
            var group = new BindingGroup();
            var target = new TextBox { DataContext = source, BindingGroup = group };
            var rule = new PendingValidationRule(ValidationStep.CommittedValue) { IsValid = false };
            var binding = new Binding(nameof(Source.Text)) { Mode = BindingMode.TwoWay };
            binding.ValidationRules.Add(rule);
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            var cleanCommit = group.CommitEdit();
            var cleanCalls = rule.Calls;
            target.Text = ProposedText;
            var rejected = group.CommitEdit();
            var hadError = expression.HasValidationError;
            rule.IsValid = true;
            var recovered = group.CommitEdit();
            var recoveryCalls = rule.Calls;
            var repeated = group.CommitEdit();
            return (cleanCommit, cleanCalls, rejected, hadError, recovered, recoveryCalls, repeated,
                finalCalls: rule.Calls, expression.IsDirty, expression.HasValidationError, source.Text);
        });

        await Assert.That(result.cleanCommit).IsTrue();
        await Assert.That(result.cleanCalls).IsEqualTo(0);
        await Assert.That(result.rejected).IsFalse();
        await Assert.That(result.hadError).IsTrue();
        await Assert.That(result.recovered).IsTrue();
        await Assert.That(result.recoveryCalls).IsEqualTo(RejectedAndRecoveredRuleCalls);
        await Assert.That(result.repeated).IsTrue();
        await Assert.That(result.finalCalls).IsEqualTo(result.recoveryCalls);
        await Assert.That(result.IsDirty).IsFalse();
        await Assert.That(result.HasValidationError).IsFalse();
        await Assert.That(result.Text).IsEqualTo(ProposedText);
    }

    /// <summary>Checks a clean manual error triggers target-side validation and only matching stages recover.</summary>
    /// <param name="step">The stage associated with the existing manual error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ValidationStep.RawProposedValue)]
    [Arguments(ValidationStep.ConvertedProposedValue)]
    [Arguments(ValidationStep.UpdatedValue)]
    [Arguments(ValidationStep.CommittedValue)]
    public async Task CleanManualErrorRevalidatesTargetStages(ValidationStep step)
    {
        var result = await OnSta(() =>
        {
            var source = new Source { Text = RecoveredText };
            var target = new TextBox();
            var raw = new PendingValidationRule(ValidationStep.RawProposedValue);
            var converted = new PendingValidationRule(ValidationStep.ConvertedProposedValue);
            var binding = new Binding(nameof(Source.Text)) { Source = source, Mode = BindingMode.TwoWay };
            binding.ValidationRules.Add(raw);
            binding.ValidationRules.Add(converted);
            var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
            var error = new ValidationError(new PendingValidationRule(step), expression, "manual proposal", null);
            Validation.MarkInvalid(expression, error);
            var valid = expression.ValidateWithoutUpdate();
            var rawCalls = raw.Calls;
            var convertedCalls = converted.Calls;
            var repeated = expression.ValidateWithoutUpdate();
            return (valid, rawCalls, convertedCalls, repeated, repeatedCalls: raw.Calls,
                expression.IsDirty, expression.HasValidationError, source.Text);
        });

        var retainsError = step is ValidationStep.UpdatedValue or ValidationStep.CommittedValue;
        await Assert.That(result.valid).IsTrue();
        await Assert.That(result.rawCalls).IsEqualTo(1);
        await Assert.That(result.convertedCalls).IsEqualTo(1);
        await Assert.That(result.repeated).IsTrue();
        await Assert.That(result.repeatedCalls).IsEqualTo(retainsError ? RejectedAndRecoveredRuleCalls : 1);
        await Assert.That(result.IsDirty).IsFalse();
        await Assert.That(result.HasValidationError).IsEqualTo(retainsError);
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks native path resolution distinguishes path failures from valid null values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusReportsNativePathResolutionFailuresAndValidNull()
    {
        var result = await OnSta(static () =>
        {
            var nullDataContext = GetPathStatus(null, nameof(PathSource.Value));
            var missingMember = GetPathStatus(new(), nameof(PathSource.Value));
            var missingIntermediate = GetPathStatus(new(), ChildValuePath);
            var nullIntermediate = GetPathStatus(new PathSource(), ChildValuePath);
            var validNull = GetPathStatus(new PathSource { Value = null }, nameof(PathSource.Value));
            return (nullDataContext, missingMember, missingIntermediate, nullIntermediate, validNull);
        });

        await Assert.That(result.nullDataContext).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.missingMember).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.missingIntermediate).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.nullIntermediate).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.validNull).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Checks getter UnsetValue and path errors retain their native fallback status behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusDistinguishesUnsetGetterFromMissingPathWithFallback()
    {
        var result = await OnSta(static () =>
        {
            var unsetWithoutFallback = GetPathStatus(
                new PathSource { Value = DependencyProperty.UnsetValue },
                nameof(PathSource.Value));
            var unsetWithFallback = GetPathStatus(
                new PathSource { Value = DependencyProperty.UnsetValue },
                nameof(PathSource.Value),
                FallbackText);
            var missingWithFallback = GetPathStatus(new(), nameof(PathSource.Value), FallbackText);
            return (unsetWithoutFallback, unsetWithFallback, missingWithFallback);
        });

        await Assert.That(result.unsetWithoutFallback).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.unsetWithFallback).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.missingWithFallback).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>Checks a failed terminal getter retains its observer and follows unavailable-value fallback policy.</summary>
    /// <param name="fallback">Whether an explicit fallback is available.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StatusTracksGetterFailureAndNotificationRecovery(bool fallback)
    {
        var result = await OnSta(() =>
        {
            var source = new FailingGetterSource { ThrowOnGet = true };
            var target = new TextBlock();
            var binding = new Binding(nameof(FailingGetterSource.Value)) { Source = source };
            if (fallback)
            {
                binding.FallbackValue = FallbackText;
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            PumpIdle();
            var failed = expression.Status;
            var failedText = target.Text;
            var hasValidationError = expression.HasValidationError;
            source.ThrowOnGet = false;
            source.Notify();
            PumpIdle();
            var recovered = expression.Status;
            var recoveredText = target.Text;
            source.ThrowOnGet = true;
            source.Notify();
            PumpIdle();
            return (failed, failedText, hasValidationError, recovered, recoveredText,
                restored: expression.Status, restoredText: target.Text,
                sameExpression: ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)));
        });

        var expectedFailure = fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        var expectedText = fallback ? FallbackText : string.Empty;
        await Assert.That(result.failed).IsEqualTo(expectedFailure);
        await Assert.That(result.failedText).IsEqualTo(expectedText);
        await Assert.That(result.hasValidationError).IsFalse();
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.recoveredText).IsEqualTo(RecoveredText);
        await Assert.That(result.restored).IsEqualTo(expectedFailure);
        await Assert.That(result.restoredText).IsEqualTo(expectedText);
        await Assert.That(result.sameExpression).IsTrue();
    }

    /// <summary>Checks native status transitions for converter sentinels and fallback values.</summary>
    /// <param name="textBox">Whether the target is a TextBox instead of a TextBlock.</param>
    /// <param name="unset">Whether the converter returns UnsetValue instead of DoNothing.</param>
    /// <param name="fallback">Whether the binding has an explicit fallback value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task StatusTracksConverterSentinelsAndRecovery(bool textBox, bool unset, bool fallback)
    {
        var result = await OnSta(() => ObserveConverterStatus(textBox, unset, fallback));
        var expectedInitial = !unset && fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        var expectedRestored = unset ? BindingStatus.UpdateTargetError : BindingStatus.Active;
        await Assert.That(result.initial).IsEqualTo(expectedInitial);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.restored).IsEqualTo(expectedRestored);
        await Assert.That(result.detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>Checks automatic conversion failure remains an error when a fallback is supplied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusReportsAutomaticConversionFailureWithFallback()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var binding = new Binding(nameof(Source.Text))
            {
                Source = new Source { Text = "not-a-number" },
                FallbackValue = FallbackOpacity,
            };
            var expression = BindingOperations.SetBinding(target, UIElement.OpacityProperty, binding);
            return (expression.Status, target.Opacity);
        });

        await Assert.That(result.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.Opacity).IsEqualTo(FallbackOpacity);
    }

    /// <summary>Checks default DBNull handling separately from application conversion and fallback.</summary>
    /// <param name="kind">The target type: string, object, nullable number, or number.</param>
    /// <param name="userConverter">Whether an application converter returns DBNull unchanged.</param>
    /// <param name="fallback">Whether an explicit valid fallback is supplied.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false, false)]
    [Arguments(0, false, true)]
    [Arguments(0, true, false)]
    [Arguments(0, true, true)]
    [Arguments(1, false, false)]
    [Arguments(1, false, true)]
    [Arguments(1, true, false)]
    [Arguments(1, true, true)]
    [Arguments(2, false, false)]
    [Arguments(2, false, true)]
    [Arguments(2, true, false)]
    [Arguments(2, true, true)]
    [Arguments(3, false, false)]
    [Arguments(3, false, true)]
    [Arguments(3, true, false)]
    [Arguments(3, true, true)]
    public async Task DatabaseNullConversionTracksTargetTypeConverterAndFallback(int kind, bool userConverter, bool fallback)
    {
        var result = await OnSta(() =>
        {
            var property = DatabaseNullTarget.Properties[kind];
            var target = new DatabaseNullTarget();
            var source = new PathSource { Value = DBNull.Value };
            var binding = new Binding(nameof(PathSource.Value)) { Source = source };
            if (userConverter)
            {
                binding.Converter = new StatusConverter { Result = DBNull.Value };
            }

            var fallbackValue = kind == 0 ? (object)FallbackText : FallbackOpacity;
            if (fallback)
            {
                binding.FallbackValue = fallbackValue;
            }

            var expression = BindingOperations.SetBinding(target, property, binding);
            PumpIdle();
            return (expression.Status, value: target.GetValue(property), expression.HasValidationError);
        });

        var succeeds = userConverter ? kind < NullableNumberKind : kind == NullableNumberKind;
        var expectedStatus = succeeds || (!userConverter && fallback)
            ? BindingStatus.Active
            : BindingStatus.UpdateTargetError;
        var expectedValue = GetDatabaseNullExpectedValue(kind, userConverter, fallback);
        await Assert.That(result.Status).IsEqualTo(expectedStatus);
        await Assert.That(result.value).IsEqualTo(expectedValue);
        await Assert.That(result.HasValidationError).IsFalse();
    }

    /// <summary>Checks a source notification recovers from DBNull and restores its fallback status.</summary>
    /// <param name="fallback">Whether an explicit fallback keeps the unavailable transfer active.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DatabaseNullStatusRecoversAndRestoresOnSourceNotification(bool fallback)
    {
        var result = await OnSta(() =>
        {
            var target = new TextBlock();
            var source = new PathSource { Value = DBNull.Value };
            var binding = new Binding(nameof(PathSource.Value)) { Source = source };
            if (fallback)
            {
                binding.FallbackValue = FallbackText;
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            source.Value = RecoveredText;
            source.Notify(nameof(PathSource.Value));
            PumpIdle();
            var recovered = expression.Status;
            var recoveredText = target.Text;
            source.Value = DBNull.Value;
            source.Notify(nameof(PathSource.Value));
            PumpIdle();
            return (initial, recovered, recoveredText, restored: expression.Status, target.Text);
        });

        var unavailable = fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        await Assert.That(result.initial).IsEqualTo(unavailable);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.recoveredText).IsEqualTo(RecoveredText);
        await Assert.That(result.restored).IsEqualTo(unavailable);
        await Assert.That(result.Text).IsEqualTo(fallback ? FallbackText : string.Empty);
    }

    /// <summary>Checks explicit null replacement takes precedence over DBNull implicit conversion.</summary>
    /// <param name="userConverter">Whether DBNull is returned by an application converter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DatabaseNullUsesExplicitTargetNullValue(bool userConverter)
    {
        var result = await OnSta(() =>
        {
            var target = new TextBlock();
            var binding = new Binding(nameof(PathSource.Value))
            {
                Source = new PathSource { Value = DBNull.Value },
                TargetNullValue = RecoveredText,
                FallbackValue = FallbackText,
            };
            if (userConverter)
            {
                binding.Converter = new StatusConverter { Result = DBNull.Value };
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            return (expression.Status, target.Text);
        });

        await Assert.That(result.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks recovered path status is visible to the converter during notification transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecoveredPathStatusIsActiveInsideConverter()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var source = new PathSource();
            var seen = new List<BindingStatus>();
            var converter = new StatusConverter { Result = "converted" };
            converter.Reading = () => seen.Add(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)!.Status);
            var binding = new Binding(ChildValuePath) { Source = source, Converter = converter };
            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            source.Child = new ChildSource { Value = RecoveredText };
            source.Notify(nameof(PathSource.Child));
            PumpIdle();
            return (initial, final: expression.Status, observed: string.Join(",", seen));
        });

        await Assert.That(result.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.observed).IsEqualTo(nameof(BindingStatus.Active));
        await Assert.That(result.final).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Checks an explicit target refresh exposes Active before getter and converter callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTargetRefreshShowsActiveInsideCallbacksAfterError()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var source = new CallbackSource();
            var converter = new StatusConverter { Result = DependencyProperty.UnsetValue };
            var seen = new List<BindingStatus>();
            void Record() => seen.Add(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)!.Status);
            source.Reading = Record;
            converter.Reading = Record;
            var binding = new Binding(nameof(CallbackSource.Value)) { Source = source, Converter = converter };
            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            converter.Result = RecoveredText;
            expression.UpdateTarget();
            var recovered = expression.Status;
            converter.Result = DependencyProperty.UnsetValue;
            expression.UpdateTarget();
            return (initial, recovered, final: expression.Status, observed: string.Join(",", seen));
        });

        await Assert.That(result.initial).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.final).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.observed).IsEqualTo("Active,Active,Active,Active,Active,Active");
    }

    /// <summary>Checks OneWay path recovery while OneTime retains its initial path error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusRecoversForOneWayButNotOneTimeAfterNullIntermediateChanges()
    {
        var result = await OnSta(static () =>
        {
            var oneWay = ObserveRecovery(BindingMode.OneWay);
            var oneTime = ObserveRecovery(BindingMode.OneTime);
            return (oneWay, oneTime);
        });

        await Assert.That(result.oneWay.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.oneWay.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.oneTime.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.oneTime.recovered).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>Checks source setter exceptions and ConvertBack sentinels against native WPF status transitions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusTracksSourceUpdateFailureSentinelsAndRecovery()
    {
        var result = await OnSta(static () =>
        {
            var setter = ObserveSourceUpdateFailure(SourceUpdateFailure.ThrowSetter);
            var unset = ObserveSourceUpdateFailure(SourceUpdateFailure.Unset);
            var doNothing = ObserveSourceUpdateFailure(SourceUpdateFailure.DoNothing);
            var nested = ObserveNestedSourceUpdateFailure();
            return (setter, unset, doNothing, nested);
        });

        await Assert.That(result.setter.initial).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.setter.failed).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.setter.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.setter.failedTarget).IsEqualTo(ProposedText);
        await Assert.That(result.setter.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.setter.recoveredSource).IsEqualTo(RecoveredText);
        await Assert.That(result.setter.recoveredTarget).IsEqualTo(RecoveredText);
        await Assert.That(result.setter.sameExpression).IsTrue();

        await Assert.That(result.unset.failed).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.unset.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.unset.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.unset.recoveredSource).IsEqualTo(RecoveredText);

        await Assert.That(result.doNothing.failed).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.doNothing.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.doNothing.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.doNothing.recoveredSource).IsEqualTo(RecoveredText);

        await Assert.That(result.nested.nestedUpdate).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.nested.final).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.nested.source).IsEqualTo(ProposedText);
        await Assert.That(result.nested.sameExpression).IsTrue();
    }

    /// <summary>Gets the native DBNull result independently of the observed expression.</summary>
    /// <param name="kind">The target type in the conversion matrix.</param>
    /// <param name="userConverter">Whether an application converter handles the raw value.</param>
    /// <param name="fallback">Whether an explicit fallback is supplied.</param>
    /// <returns>The expected effective target value.</returns>
    private static object? GetDatabaseNullExpectedValue(int kind, bool userConverter, bool fallback) =>
        (kind, userConverter, fallback) switch
        {
            (0, true, _) or (0, false, false) => string.Empty,
            (1, true, _) => DBNull.Value,
            (NullableNumberKind, false, _) or (1, false, false) or (NullableNumberKind, true, false) => null,
            (0, false, true) => FallbackText,
            (_, _, true) => FallbackOpacity,
            _ => 1.0,
        };

    /// <summary>Captures the outer source-setter failure around a successful nested update.</summary>
    /// <returns>The nested and final status, resulting source value, and expression identity.</returns>
    private static (BindingStatus nestedUpdate, BindingStatus final, string source, bool sameExpression) ObserveNestedSourceUpdateFailure()
    {
        var source = new SourceUpdateModel { ThrowOnSet = true };
        var target = new TextBox();
        var binding = new Binding(nameof(SourceUpdateModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            NotifyOnValidationError = true,
        };
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        var nested = false;
        var nestedUpdate = BindingStatus.Unattached;
        target.AddHandler(Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>((_, args) =>
        {
            if (args.Action != ValidationErrorEventAction.Added || nested)
            {
                return;
            }

            nested = true;
            source.ThrowOnSet = false;
            expression.UpdateSource();
            nestedUpdate = expression.Status;
        }));
        target.Text = ProposedText;
        expression.UpdateSource();
        return (
            nestedUpdate,
            expression.Status,
            source.Value,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty)));
    }

    /// <summary>Captures a failed explicit source update followed by a successful update.</summary>
    /// <param name="failure">The source-update failure mode.</param>
    /// <returns>The status and values before and after recovery.</returns>
    private static (
        BindingStatus initial,
        BindingStatus failed,
        string failedSource,
        string failedTarget,
        BindingStatus recovered,
        string recoveredSource,
        string recoveredTarget,
        bool sameExpression) ObserveSourceUpdateFailure(SourceUpdateFailure failure)
    {
        var source = new SourceUpdateModel { ThrowOnSet = failure == SourceUpdateFailure.ThrowSetter };
        var converter = new SourceUpdateConverter { Failure = failure };
        var target = new TextBox();
        var binding = new Binding(nameof(SourceUpdateModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        };
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        var initial = expression.Status;
        target.Text = ProposedText;
        expression.UpdateSource();
        var failed = expression.Status;
        var failedSource = source.Value;
        var failedTarget = target.Text;

        source.ThrowOnSet = false;
        converter.Failure = SourceUpdateFailure.None;
        target.Text = RecoveredText;
        expression.UpdateSource();
        return (
            initial,
            failed,
            failedSource,
            failedTarget,
            expression.Status,
            source.Value,
            target.Text,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty)));
    }

    /// <summary>Creates a binding and returns its status after the initial path evaluation.</summary>
    /// <param name="dataContext">The source context.</param>
    /// <param name="path">The source path.</param>
    /// <param name="fallback">The optional fallback value.</param>
    /// <returns>The binding status.</returns>
    private static BindingStatus GetPathStatus(object? dataContext, string path, object? fallback = null)
    {
        var target = new TextBlock { DataContext = dataContext };
        var binding = new Binding(path);
        if (fallback is not null)
        {
            binding.FallbackValue = fallback;
        }

        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        PumpIdle();
        var status = expression.Status;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        return status;
    }

    /// <summary>Observes initial, recovered, restored, and detached converter status.</summary>
    /// <param name="textBox">Whether to use a TextBox target.</param>
    /// <param name="unset">Whether to use UnsetValue as the sentinel.</param>
    /// <param name="fallback">Whether to supply a fallback value.</param>
    /// <returns>The status observed at each transition.</returns>
    private static (BindingStatus initial, BindingStatus recovered, BindingStatus restored, BindingStatus detached) ObserveConverterStatus(bool textBox, bool unset, bool fallback)
    {
        FrameworkElement target = textBox ? new TextBox() : new TextBlock();
        var property = textBox ? TextBox.TextProperty : TextBlock.TextProperty;
        var sentinel = unset ? DependencyProperty.UnsetValue : Binding.DoNothing;
        var converter = new StatusConverter { Result = sentinel };
        var binding = new Binding(nameof(Source.Text)) { Source = new Source { Text = "source" }, Converter = converter };
        if (fallback)
        {
            binding.FallbackValue = FallbackText;
        }

        var expression = BindingOperations.SetBinding(target, property, binding);
        var initial = expression.Status;
        converter.Result = "converted";
        expression.UpdateTarget();
        var recovered = expression.Status;
        converter.Result = sentinel;
        expression.UpdateTarget();
        var restored = expression.Status;
        BindingOperations.ClearBinding(target, property);
        return (initial, recovered, restored, expression.Status);
    }

    /// <summary>Observes the status before and after a missing intermediate value is supplied.</summary>
    /// <param name="mode">The source binding mode.</param>
    /// <returns>The initial and recovered statuses.</returns>
    private static (BindingStatus initial, BindingStatus recovered) ObserveRecovery(BindingMode mode)
    {
        var source = new PathSource();
        var target = new TextBlock { DataContext = source };
        var binding = new Binding(ChildValuePath) { Mode = mode };
        var expression = BindingOperations.SetBinding(
            target,
            TextBlock.TextProperty,
            binding);
        PumpIdle();
        var initial = expression.Status;
        source.Child = new ChildSource { Value = RecoveredText };
        source.Notify(nameof(PathSource.Child));
        PumpIdle();
        return (initial, expression.Status);
    }

    /// <summary>Processes queued binding work on native WPF; the compatibility backend updates synchronously.</summary>
    private static void PumpIdle()
    {
#if NATIVE_WPF
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
#else
        // The compatibility backend processes binding work synchronously.
#endif
    }

    /// <summary>Runs an action on an STA thread for native WPF, or inline for the compatibility backend.</summary>
    /// <typeparam name="T">The observed result type.</typeparam>
    /// <param name="action">The action to run.</param>
    /// <returns>The resulting observation.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                _ = Dispatcher.CurrentDispatcher;
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true, Name = "Binding status native WPF test" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Provides a simple binding source.</summary>
    private sealed class Source
    {
        /// <summary>Gets or sets the source text value.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Records whether detached validation reaches application code.</summary>
    private sealed class DetachmentRule : ValidationRule
    {
        /// <summary>Gets the number of proposed values checked.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Calls++;
            return new(false, "rejected proposal");
        }
    }

    /// <summary>Records validation stages while allowing the current proposal to recover.</summary>
    /// <param name="step">The validation stage to observe.</param>
    private sealed class PendingValidationRule(ValidationStep step) : ValidationRule(step, false)
    {
        /// <summary>Gets the number of rule invocations.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets whether the proposal is accepted.</summary>
        public bool IsValid { get; set; } = true;

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Calls++;
            return IsValid ? ValidationResult.ValidResult : new(false, "pending proposal");
        }
    }

    /// <summary>Provides a terminal getter that can recover through its retained property notification.</summary>
    private sealed class FailingGetterSource : INotifyPropertyChanged
    {
        /// <summary>Occurs when the failed getter should be read again.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether the source getter fails.</summary>
        public bool ThrowOnGet { get; set; }

        /// <summary>Gets the source value or throws an ordinary application exception.</summary>
        public string Value => ThrowOnGet ? throw new InvalidOperationException("source getter failed") : RecoveredText;

        /// <summary>Requests another read of the source value.</summary>
        public void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
    }

    /// <summary>Provides binding path members and explicit property-change notification.</summary>
    private sealed class PathSource : INotifyPropertyChanged
    {
        /// <summary>Occurs when a source property changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the value returned by the binding getter.</summary>
        public object? Value { get; set; }

        /// <summary>Gets or sets the next object in the binding path.</summary>
        public ChildSource? Child { get; set; }

        /// <summary>Raises <see cref="PropertyChanged"/> for the specified property.</summary>
        /// <param name="propertyName">The changed property name.</param>
        public void Notify(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>Provides the terminal value for the nested binding path.</summary>
    private sealed class ChildSource
    {
        /// <summary>Gets or sets the nested binding value.</summary>
        public string? Value { get; set; }
    }

    /// <summary>Returns an adjustable value to exercise converter status transitions.</summary>
    private sealed class StatusConverter : IValueConverter
    {
        /// <summary>Gets or sets the next converter result.</summary>
        public object? Result { get; set; }

        /// <summary>Gets or sets the callback invoked during conversion.</summary>
        public Action? Reading { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Reading?.Invoke();
            return Result;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Provides a source getter that can observe its owning binding status.</summary>
    private sealed class CallbackSource
    {
        /// <summary>Gets or sets the getter callback.</summary>
        public Action? Reading { get; set; }

        /// <summary>Gets the source value after running the callback.</summary>
        public string Value
        {
            get
            {
                Reading?.Invoke();
                return "source";
            }
        }
    }

    /// <summary>Provides a writable source property that can throw during transfer.</summary>
    private sealed class SourceUpdateModel
    {
        /// <summary>The initial writable source text.</summary>
        public const string InitialValue = "initial";

        /// <summary>Gets or sets whether assigning the source value throws.</summary>
        public bool ThrowOnSet { get; set; }

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get => field;
            set
            {
                if (ThrowOnSet)
                {
                    throw new InvalidOperationException("source setter failed");
                }

                field = value;
            }
        } = InitialValue;
    }

    /// <summary>Supplies distinct dependency-property target types for DBNull conversion.</summary>
    private sealed class DatabaseNullTarget : FrameworkElement
    {
        /// <summary>The string, object, nullable-number and number properties in test argument order.</summary>
        internal static readonly DependencyProperty[] Properties =
        [
            DependencyProperty.Register("Text", typeof(string), typeof(DatabaseNullTarget), new(string.Empty)),
            DependencyProperty.Register("Item", typeof(object), typeof(DatabaseNullTarget), new(null)),
            DependencyProperty.Register("NullableNumber", typeof(double?), typeof(DatabaseNullTarget), new(null)),
            DependencyProperty.Register("Number", typeof(double), typeof(DatabaseNullTarget), new(1.0)),
        ];
    }

    /// <summary>Returns native source-update sentinels for failure and normal values during recovery.</summary>
    private sealed class SourceUpdateConverter : IValueConverter
    {
        /// <summary>Gets or sets the current ConvertBack behavior.</summary>
        public SourceUpdateFailure Failure { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Failure switch
        {
            SourceUpdateFailure.Unset => DependencyProperty.UnsetValue,
            SourceUpdateFailure.DoNothing => Binding.DoNothing,
            _ => value,
        };
    }
}
