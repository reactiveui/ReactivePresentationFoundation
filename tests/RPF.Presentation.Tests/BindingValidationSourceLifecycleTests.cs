// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible binding validation contracts and source-update behavior.</summary>
public sealed partial class BindingValidationTests
{
    /// <summary>The number of data-error queries expected from explicit and implicit rules.</summary>
    private const int ExplicitAndImplicitQueryCount = 2;

    /// <summary>A source value accepted by the synchronous data-error provider.</summary>
    private const string ValidDataErrorValue = "valid";

    /// <summary>Verifies implicit data-error replacement preserves WPF event ordering without transient recovery.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DataErrorRevalidationReplacesIdentityInWpfEventOrder()
    {
        var source = new DataErrorModel { Name = ValidDataErrorValue };
        var target = new TextBox { Text = ValidDataErrorValue };
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(DataErrorModel.Name))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = ValidDataErrorValue,
            ValidatesOnDataErrors = true,
            NotifyOnValidationError = true,
        });

        target.SetCurrentValue(TextBox.TextProperty, "x");
        expression.UpdateSource();
        var originalError = expression.ValidationError;
        target.SetCurrentValue(TextBox.TextProperty, "xx");
        expression.UpdateSource();

        await Assert.That(source.Name).IsEqualTo("xx");
        await Assert.That(expression.ValidationError).IsNotSameReferenceAs(originalError);
        await Assert.That(actions).IsEquivalentTo([
            ValidationErrorEventAction.Added,
            ValidationErrorEventAction.Added,
            ValidationErrorEventAction.Removed]);
    }

    /// <summary>Verifies a TwoWay source write validates its synchronous data error once after retransferring the accepted value.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task TwoWayDataErrorWritePublishesSingleEventPair()
    {
        var source = new DataErrorModel { Name = ValidDataErrorValue };
        var target = new TextBox();
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(DataErrorModel.Name))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnDataErrors = true,
            NotifyOnValidationError = true,
        });

        target.SetCurrentValue(TextBox.TextProperty, "x");
        expression.UpdateSource();
        target.SetCurrentValue(TextBox.TextProperty, ValidDataErrorValue);
        expression.UpdateSource();

        await Assert.That(source.Name).IsEqualTo(ValidDataErrorValue);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(actions).IsEquivalentTo([
            ValidationErrorEventAction.Added,
            ValidationErrorEventAction.Removed]);
    }

    /// <summary>Verifies a passing explicit data-error rule does not suppress the implicit convenience rule.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PassingExplicitDataErrorRuleAlsoRunsImplicitRule()
    {
        var source = new CountingDataErrorModel { Value = ValidDataErrorValue };
        var target = new TextBox();
        var binding = new Binding(nameof(CountingDataErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnDataErrors = true,
        };
        binding.ValidationRules.Add(new DataErrorValidationRule { ValidatesOnTargetUpdated = false });
        var expression = target.SetBinding(TextBox.TextProperty, binding);
        var queriesBeforeUpdate = source.QueryCount;
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);

        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
        await Assert.That(source.QueryCount - queriesBeforeUpdate).IsEqualTo(ExplicitAndImplicitQueryCount);
        await Assert.That(expression.HasError).IsFalse();
    }

    /// <summary>Verifies a reentrant validation error published by a successful rule survives final cleanup.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SuccessfulRulePreservesReentrantValidationError()
    {
        var source = new CountingDataErrorModel { Value = InitialValue };
        var target = new TextBox();
        var rule = new ReentrantMarkInvalidRule();
        var binding = new Binding(nameof(CountingDataErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(rule);
        var expression = target.SetBinding(TextBox.TextProperty, binding);
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);

        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
        await Assert.That(expression.ValidationError).IsSameReferenceAs(rule.PublishedError);
        await Assert.That(expression.ValidationError!.ErrorContent).IsEqualTo(ManualError);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
    }

    /// <summary>Verifies an accepted source value matching the in-progress target skips target-updated validation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AcceptedChangedSourceWriteSkipsForwardValidation()
    {
        var source = new CountingDataErrorModel { Value = InitialValue };
        var target = new TextBox();
        var rule = new CountingRule(ValidationStep.RawProposedValue, true);
        var binding = new Binding(nameof(CountingDataErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(rule);
        var expression = target.SetBinding(TextBox.TextProperty, binding);
        var initialInvocations = rule.InvocationCount;
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);

        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
        await Assert.That(target.Text).IsEqualTo(AcceptedValue);
        await Assert.That(rule.InvocationCount - initialInvocations).IsEqualTo(1);
    }

    /// <summary>Publishes a replacement error reentrantly while otherwise accepting the proposed value.</summary>
    private sealed class ReentrantMarkInvalidRule() : ValidationRule(ValidationStep.UpdatedValue, false)
    {
        /// <summary>Gets the error published during the latest validation call.</summary>
        internal ValidationError? PublishedError { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo, BindingExpressionBase owner)
        {
            PublishedError = new(this, owner, ManualError, null);
            Validation.MarkInvalid(owner, PublishedError);
            return ValidationResult.ValidResult;
        }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => ValidationResult.ValidResult;
    }
}
