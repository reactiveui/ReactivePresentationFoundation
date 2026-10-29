// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible binding validation contracts and source-update behavior.</summary>
public sealed partial class BindingValidationTests
{
    /// <summary>The source value preserved after rejection.</summary>
    private const int InitialAge = 42;

    /// <summary>The inclusive accepted age boundary.</summary>
    private const int MinimumAge = 21;

    /// <summary>The inclusive maximum age.</summary>
    private const int MaximumAge = 130;

    /// <summary>The source width used by aggregation checks.</summary>
    private const double InitialWidth = 100D;

    /// <summary>The source height used by aggregation checks.</summary>
    private const double InitialHeight = 50D;

    /// <summary>The number of independent errors expected on one element.</summary>
    private const int AggregatedErrorCount = 2;

    /// <summary>The number of notification actions after one of two errors is removed.</summary>
    private const int ExpectedDeltaActionCount = 3;

    /// <summary>The model value that triggers a setter failure.</summary>
    private const string RejectedValue = "reject";

    /// <summary>The accepted model value used by source-update checks.</summary>
    private const string AcceptedValue = "accepted";

    /// <summary>The stable initial notification value.</summary>
    private const string ReadyValue = "ready";

    /// <summary>The initial text stored by source models.</summary>
    private const string InitialValue = "initial";

    /// <summary>The reusable manual validation payload.</summary>
    private const string ManualError = "manual";

    /// <summary>The first ordered notification payload.</summary>
    private const string FirstError = "first";

    /// <summary>The second ordered notification payload.</summary>
    private const string SecondError = "second";

    /// <summary>The duplicated notification payload.</summary>
    private const string DuplicateError = "duplicate";

    /// <summary>The reusable entity-level notification payload.</summary>
    private const string ChildEntityError = "child entity error";

    /// <summary>The deterministic mutable-rule payload.</summary>
    private const string MutableFailure = "mutable failure";

    /// <summary>The target-only proposed age.</summary>
    private const int ProposedAge = 57;

    /// <summary>The add/remove events expected during primary-error replacement.</summary>
    private const int ReplacementEventCount = 2;

    /// <summary>Verifies public defaults and stable attached-property values.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ValidationContractsMatchWpfDefaults()
    {
        var binding = new Binding();
        var rule = new RangeRule();
        var target = new TextBox();
        var firstErrors = Validation.GetErrors(target);
        var secondErrors = Validation.GetErrors(target);
        var valid = ValidationResult.ValidResult;
        var equivalent = new ValidationResult(true, null);
        var firstContent = new string('x', 1);
        var secondContent = new string('x', 1);
        var firstInvalid = new ValidationResult(false, firstContent);
        var secondInvalid = new ValidationResult(false, secondContent);

        await Assert.That(binding.ValidatesOnExceptions).IsFalse();
        await Assert.That(binding.ValidatesOnDataErrors).IsFalse();
        await Assert.That(binding.ValidatesOnNotifyDataErrors).IsTrue();
        await Assert.That(binding.NotifyOnValidationError).IsFalse();
        await Assert.That(binding.ValidationRules).IsEmpty();
        await Assert.That(binding.ShouldSerializeValidationRules()).IsFalse();
        await Assert.That(rule.ValidationStep).IsEqualTo(ValidationStep.RawProposedValue);
        await Assert.That(rule.ValidatesOnTargetUpdated).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(firstErrors).IsSameReferenceAs(secondErrors);
        await Assert.That(firstErrors).IsEmpty();
        await Assert.That(Validation.ErrorEvent.Name).IsEqualTo("ValidationError");
        await Assert.That(Validation.GetErrorTemplate(target).TargetType).IsEqualTo(typeof(Control));
        await Assert.That(Validation.ErrorsProperty.ReadOnly).IsTrue();
        await Assert.That(Validation.HasErrorProperty.ReadOnly).IsTrue();
        await Assert.That(((FrameworkPropertyMetadata)Validation.ErrorsProperty.GetMetadata(typeof(TextBox))).IsNotDataBindable).IsTrue();
        await Assert.That(((FrameworkPropertyMetadata)Validation.HasErrorProperty.GetMetadata(typeof(TextBox))).IsNotDataBindable).IsTrue();
        await Assert.That(((FrameworkPropertyMetadata)Validation.ErrorTemplateProperty.GetMetadata(typeof(TextBox))).IsNotDataBindable).IsTrue();
        await Assert.That(() => target.SetBinding(
            Validation.ErrorTemplateProperty,
            new Binding(nameof(Control.Template)) { Source = new TextBox() })).Throws<ArgumentException>();
        await Assert.That(valid.Equals(equivalent)).IsTrue();
        await Assert.That(valid == equivalent).IsTrue();
        await Assert.That(valid != equivalent).IsFalse();
        await Assert.That(firstInvalid.Equals(secondInvalid)).IsFalse();
        await Assert.That(firstInvalid == secondInvalid).IsFalse();
        await Assert.That(valid.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
        await Assert.That(() => new ValidationError(null!, target)).Throws<ArgumentNullException>();
        await Assert.That(() => new ValidationError(rule, null!)).Throws<ArgumentNullException>();
        await Assert.That(typeof(Validation).GetMethod(nameof(Validation.GetErrorTemplate))!
            .GetCustomAttributes(typeof(AttachedPropertyBrowsableForTypeAttribute), false)).HasSingleItem();
        await Assert.That(typeof(Validation).GetMethod(nameof(Validation.GetValidationAdornerSite))!
            .GetCustomAttributes(typeof(AttachedPropertyBrowsableForTypeAttribute), false)).HasSingleItem();
        await Assert.That(typeof(Validation).GetMethod(nameof(Validation.GetValidationAdornerSiteFor))!
            .GetCustomAttributes(typeof(AttachedPropertyBrowsableForTypeAttribute), false)).HasSingleItem();

        const ValidationStep undefinedStep = (ValidationStep)int.MaxValue;
        rule.ValidationStep = undefinedStep;
        await Assert.That(rule.ValidationStep).IsEqualTo(undefinedStep);
    }

    /// <summary>Verifies the public validation-rule collection rejects null entries before binding execution.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ValidationRuleCollectionRejectsNullInsertAndReplacement()
    {
        var binding = new Binding();
        var rule = new RangeRule();

        await Assert.That(() => binding.ValidationRules.Add(null!)).Throws<ArgumentNullException>();
        binding.ValidationRules.Add(rule);
        await Assert.That(() => binding.ValidationRules[0] = null!).Throws<ArgumentNullException>();
        await Assert.That(binding.ValidationRules).HasSingleItem();
        await Assert.That(binding.ValidationRules[0]).IsSameReferenceAs(rule);
    }

    /// <summary>Verifies raw custom rules reject edits, retain target text, and recover with routed notifications.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CustomRuleRejectsAndRecoversWithBubblingEvents()
    {
        var source = new NumericModel { Age = InitialAge };
        var target = new TextBox();
        var parent = new Grid();
        _ = parent.Children.Add(target);
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(parent, (_, args) => actions.Add(args.Action));
        var binding = new Binding(nameof(NumericModel.Age))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new IntegerConverter(),
            NotifyOnValidationError = true,
        };
        binding.ValidationRules.Add(new RangeRule { Minimum = MinimumAge, Maximum = MaximumAge });
        BindingExpressionBase expression = target.SetBinding(TextBox.TextProperty, binding);

        target.SetCurrentValue(TextBox.TextProperty, "17");
        expression.UpdateSource();
        var rejectedSource = source.Age;
        var rejectedText = target.Text;
        var rejectedError = Validation.GetErrors(target)[0];

        target.SetCurrentValue(TextBox.TextProperty, "21");
        expression.UpdateSource();

        await Assert.That(rejectedSource).IsEqualTo(InitialAge);
        await Assert.That(rejectedText).IsEqualTo("17");
        await Assert.That(rejectedError.ErrorContent).IsEqualTo("Age must be between 21 and 130.");
        await Assert.That(source.Age).IsEqualTo(MinimumAge);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
        await Assert.That(actions).IsEquivalentTo([ValidationErrorEventAction.Added, ValidationErrorEventAction.Removed]);
    }

    /// <summary>Verifies setter exceptions become filterable validation errors and clear after a valid write.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExceptionValidationCapturesSetterFailureAndRecovers()
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            UpdateSourceExceptionFilter = static (_, error) => $"filtered: {error.Message}",
        };
        var expression = (BindingExpression)target.SetBinding(TextBox.TextProperty, binding);

        target.SetCurrentValue(TextBox.TextProperty, RejectedValue);
        expression.UpdateSource();
        var error = expression.ValidationError;
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);
        expression.UpdateSource();

        await Assert.That(error).IsNotNull();
        await Assert.That(error!.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(error.ErrorContent).IsEqualTo("filtered: rejected by model");
        await Assert.That(error.Exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
        await Assert.That(expression.HasValidationError).IsFalse();
    }

    /// <summary>Verifies noncritical setter failures are contained and filters remain independently active.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SourceSetterExceptionPolicyMatchesWpf()
    {
        var suppressedSource = new ThrowingModel();
        var suppressedTarget = new TextBox();
        var suppressedExpression = (BindingExpression)suppressedTarget.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = suppressedSource,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        RejectSourceWrite(suppressedTarget, suppressedExpression);

        var filteredSource = new ThrowingModel();
        var filteredTarget = new TextBox();
        var filteredBinding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = filteredSource,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            UpdateSourceExceptionFilter = static (owner, error) =>
                new ValidationError(new ExceptionValidationRule(), owner, $"filter-only: {error.Message}", error),
        };
        var filteredExpression = filteredTarget.SetBinding(TextBox.TextProperty, filteredBinding);
        RejectSourceWrite(filteredTarget, filteredExpression);

        var criticalTarget = new TextBox();
        var criticalExpression = (BindingExpression)criticalTarget.SetBinding(TextBox.TextProperty, new Binding(nameof(SecurityThrowingModel.Value))
        {
            Source = new SecurityThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
        });
        criticalTarget.SetCurrentValue(TextBox.TextProperty, "candidate");

        await Assert.That(suppressedSource.Value).IsEqualTo(InitialValue);
        await Assert.That(suppressedTarget.Text).IsEqualTo(RejectedValue);
        await Assert.That(suppressedExpression.HasError).IsFalse();
        await Assert.That(suppressedExpression.IsDirty).IsFalse();
        await Assert.That(filteredExpression.ValidationError).IsNotNull();
        await Assert.That(filteredExpression.ValidationError!.ErrorContent).IsEqualTo("filter-only: rejected by model");
        await Assert.That(() => criticalExpression.UpdateSource()).Throws<TargetInvocationException>();
        await Assert.That(criticalTarget.Text).IsEqualTo(InitialValue);
        await Assert.That(criticalExpression.HasError).IsFalse();
        await Assert.That(criticalExpression.IsDirty).IsFalse();
    }

    /// <summary>Verifies a successful source write retransfers the accepted or coerced value before post-write validation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SourceSetterCoercionRetransfersAcceptedValue()
    {
        var source = new CoercingModel();
        var target = new TextBox();
        var binding = new Binding(nameof(CoercingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(new RejectValueRule("ACCEPTED", ValidationStep.RawProposedValue, true));
        var expression = (BindingExpression)target.SetBinding(TextBox.TextProperty, binding);
        target.SetCurrentValue(TextBox.TextProperty, "  accepted  ");

        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo("ACCEPTED");
        await Assert.That(target.Text).IsEqualTo(source.Value);
        await Assert.That(expression.IsDirty).IsFalse();
        await Assert.That(expression.ValidationError).IsNotNull();
        await Assert.That(expression.ValidationError!.ErrorContent).IsEqualTo("rejected effective value");
    }

    /// <summary>Verifies an unchanged post-write value does not repeat forward validation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task UnchangedSourceWriteSkipsForwardRetransferValidation()
    {
        var source = new ThrowingModel { Value = AcceptedValue };
        var target = new TextBox();
        var rule = new CountingRule(ValidationStep.RawProposedValue, true);
        var binding = new Binding(nameof(ThrowingModel.Value))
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

        await Assert.That(rule.InvocationCount).IsEqualTo(initialInvocations + 1);
        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
    }

    /// <summary>Verifies IDataErrorInfo runs after source publication and clears on correction.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DataErrorValidationPublishesSourceAndTracksRecovery()
    {
        var source = new DataErrorModel { Name = "valid" };
        var target = new TextBox();
        var binding = new Binding(nameof(DataErrorModel.Name))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnDataErrors = true,
        };
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        target.SetCurrentValue(TextBox.TextProperty, "x");
        expression.UpdateSource();
        var invalidSource = source.Name;
        var error = expression.ValidationError;
        target.SetCurrentValue(TextBox.TextProperty, "fixed");
        expression.UpdateSource();

        await Assert.That(invalidSource).IsEqualTo("x");
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.RuleInError).IsTypeOf<DataErrorValidationRule>();
        await Assert.That(error.ErrorContent).IsEqualTo("Name requires at least three characters.");
        await Assert.That(source.Name).IsEqualTo("fixed");
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Verifies an explicit data-error rule remains independent of the convenience flag.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitDataErrorRuleRunsAsAStagedRule()
    {
        var source = new CountingDataErrorModel { Value = "valid" };
        var target = new TextBox();
        var rule = new DataErrorValidationRule();
        var binding = new Binding(nameof(CountingDataErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidatesOnDataErrors = true;
        binding.ValidationRules.Add(rule);
        var expression = (BindingExpression)target.SetBinding(TextBox.TextProperty, binding);
        var initialQueries = source.QueryCount;

        target.SetCurrentValue(TextBox.TextProperty, "x");
        expression.UpdateSource();
        var direct = rule.Validate(expression, CultureInfo.InvariantCulture);

        await Assert.That(source.Value).IsEqualTo("x");
        await Assert.That(initialQueries).IsEqualTo(1);
        await Assert.That(expression.ValidationError).IsNotNull();
        await Assert.That(expression.ValidationError!.RuleInError).IsSameReferenceAs(rule);
        await Assert.That(direct.IsValid).IsFalse();
        await Assert.That(expression.ResolvedSource).IsSameReferenceAs(source);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo(nameof(CountingDataErrorModel.Value));
        await Assert.That(() => rule.Validate(new(), CultureInfo.InvariantCulture)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies target-update opt-out and an empty source property avoid data-error lookup.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitDataErrorRuleHonorsTargetUpdateAndEmptyPath()
    {
        var optedOutSource = new CountingDataErrorModel { Value = "x" };
        var optedOutTarget = new TextBox();
        var optedOutBinding = new Binding(nameof(CountingDataErrorModel.Value)) { Source = optedOutSource };
        optedOutBinding.ValidationRules.Add(new DataErrorValidationRule { ValidatesOnTargetUpdated = false });
        var optedOutExpression = optedOutTarget.SetBinding(TextBox.TextProperty, optedOutBinding);
        optedOutExpression.UpdateTarget();

        var selfSource = new CountingDataErrorModel { Value = "x" };
        var selfTarget = new ContentControl();
        var selfBinding = new Binding { Source = selfSource };
        selfBinding.ValidationRules.Add(new DataErrorValidationRule());
        var selfExpression = selfTarget.SetBinding(ContentControl.ContentProperty, selfBinding);

        await Assert.That(optedOutSource.QueryCount).IsEqualTo(0);
        await Assert.That(optedOutExpression.HasError).IsFalse();
        await Assert.That(selfSource.QueryCount).IsEqualTo(0);
        await Assert.That(selfExpression.HasError).IsFalse();
    }

    /// <summary>Verifies target validation receives WPF's raw target and unconverted source stage values.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task TargetUpdatedRulesReceiveStageSpecificValues()
    {
        var raw = new CapturingRule(ValidationStep.RawProposedValue, true);
        var converted = new CapturingRule(ValidationStep.ConvertedProposedValue, true);
        var binding = new Binding(nameof(NumericModel.Age))
        {
            Source = new NumericModel { Age = InitialAge },
            Converter = new PrefixConverter(),
        };
        binding.ValidationRules.Add(raw);
        binding.ValidationRules.Add(converted);
        var target = new TextBox();
        _ = target.SetBinding(TextBox.TextProperty, binding);

        await Assert.That(target.Text).IsEqualTo($"source:{InitialAge}");
        await Assert.That(raw.Value).IsEqualTo($"source:{InitialAge}");
        await Assert.That(converted.Value).IsEqualTo(InitialAge);
    }

    /// <summary>Verifies target-side validation can recover without publishing to the source.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ValidateWithoutUpdateRunsDirtyTargetStagesAndPreservesCleanManualError()
    {
        var source = new NumericModel { Age = InitialAge };
        var raw = new MutableRule(ValidationStep.RawProposedValue) { IsValid = false };
        var converted = new CapturingRule(ValidationStep.ConvertedProposedValue);
        var binding = new Binding(nameof(NumericModel.Age))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new IntegerConverter(),
        };
        binding.ValidationRules.Add(raw);
        binding.ValidationRules.Add(converted);
        var target = new TextBox();
        var expression = (BindingExpression)target.SetBinding(TextBox.TextProperty, binding);
        target.SetCurrentValue(TextBox.TextProperty, ProposedAge.ToString(CultureInfo.InvariantCulture));

        var rejected = expression.ValidateWithoutUpdate();
        raw.IsValid = true;
        var accepted = expression.ValidateWithoutUpdate();

        var cleanTarget = new TextBox();
        var cleanExpression = (BindingExpression)cleanTarget.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = new ThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        var manualError = new ValidationError(new AlwaysInvalidRule(ManualError), cleanExpression, ManualError, null);
        Validation.MarkInvalid(cleanExpression, manualError);
        var cleanRecovery = cleanExpression.ValidateWithoutUpdate();

        await Assert.That(rejected).IsFalse();
        await Assert.That(accepted).IsTrue();
        await Assert.That(raw.Value).IsEqualTo(ProposedAge.ToString(CultureInfo.InvariantCulture));
        await Assert.That(converted.Value).IsEqualTo(ProposedAge);
        await Assert.That(source.Age).IsEqualTo(InitialAge);
        await Assert.That(expression.IsDirty).IsTrue();
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(cleanRecovery).IsTrue();
        await Assert.That(cleanExpression.IsDirty).IsFalse();
        await Assert.That(cleanExpression.ValidationError).IsSameReferenceAs(manualError);
        await Assert.That(Validation.GetHasError(cleanTarget)).IsTrue();
        await Assert.That(Validation.GetErrors(cleanTarget)).Contains(manualError);
    }

    /// <summary>Verifies a recovered stage retires its old error even when a later conversion aborts the update.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RecoveredRawErrorClearsBeforeLaterUpdateAbort()
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var rule = new MutableRule(ValidationStep.RawProposedValue) { IsValid = false };
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new ConvertBackResultConverter(Binding.DoNothing),
        };
        binding.ValidationRules.Add(rule);
        var expression = target.SetBinding(TextBox.TextProperty, binding);
        target.SetCurrentValue(TextBox.TextProperty, RejectedValue);
        expression.UpdateSource();
        rule.IsValid = true;
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);

        expression.UpdateSource();

        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(expression.IsDirty).IsFalse();
        await Assert.That(source.Value).IsEqualTo(InitialValue);
        await Assert.That(target.Text).IsEqualTo(AcceptedValue);
    }

    /// <summary>Verifies target-only validation retires a recovered raw error before ConvertBack propagates.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ValidateWithoutUpdateClearsRecoveredRawErrorBeforeConversionFailure()
    {
        var target = new TextBox();
        var rule = new MutableRule(ValidationStep.RawProposedValue) { IsValid = false };
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = new ThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new ThrowingConvertBackConverter(),
        };
        binding.ValidationRules.Add(rule);
        var expression = target.SetBinding(TextBox.TextProperty, binding);
        target.SetCurrentValue(TextBox.TextProperty, RejectedValue);
        _ = expression.ValidateWithoutUpdate();
        rule.IsValid = true;
        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);

        await Assert.That(() => expression.ValidateWithoutUpdate()).Throws<InvalidOperationException>();
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(expression.IsDirty).IsTrue();
    }

    /// <summary>Verifies asynchronous source error changes update attached validation state without a value transfer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NotifyDataErrorsRefreshAttachedState()
    {
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
        });

        source.SetError("remote conflict");
        var reported = expression.ValidationErrors![0];
        source.SetError(null);

        await Assert.That(reported).IsNotNull();
        await Assert.That(reported.ErrorContent).IsEqualTo("remote conflict");
        await Assert.That(reported.RuleInError).IsTypeOf<NotifyDataErrorValidationRule>();
        await Assert.That(expression.ValidationError).IsNull();
        await Assert.That(source.HasErrors).IsFalse();
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(expression.ValidationErrors).IsNull();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies foreign-thread notification bursts coalesce into one target-dispatcher query.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BackgroundNotifyDataErrorBurstIsCoalesced()
    {
        const int burstCount = 32;
        var source = new NotifyErrorModel { Value = ReadyValue };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
        });
        source.SetErrorsSilently("burst error");
        var queryCount = source.QueryCount;

        var notificationThread = new Thread(() =>
        {
            for (var index = 0; index < burstCount; index++)
            {
                source.RaiseErrorsChanged();
            }
        });
        notificationThread.Start();
        notificationThread.Join();
        var beforePump = expression.ValidationErrors;
        target.Dispatcher.Pump();

        await Assert.That(beforePump).IsNull();
        await Assert.That(source.QueryCount).IsEqualTo(queryCount + 1);
        await Assert.That(expression.ValidationErrors).HasSingleItem();
    }

    /// <summary>Verifies attached error state aggregates independent bindings on one target.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MultipleBindingErrorsAggregateUntilLastClear()
    {
        var source = new SizeModel { Width = InitialWidth, Height = InitialHeight };
        var target = new Border();
        var widthBinding = new Binding(nameof(SizeModel.Width)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        var heightBinding = new Binding(nameof(SizeModel.Height)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        widthBinding.ValidationRules.Add(new AlwaysInvalidRule("width invalid"));
        heightBinding.ValidationRules.Add(new AlwaysInvalidRule("height invalid"));
        var width = target.SetBinding(FrameworkElement.WidthProperty, widthBinding);
        var height = target.SetBinding(FrameworkElement.HeightProperty, heightBinding);

        width.UpdateSource();
        height.UpdateSource();
        var both = Validation.GetErrors(target).Count;
        Validation.ClearInvalid(width);
        var one = Validation.GetErrors(target).Count;
        Validation.ClearInvalid(height);

        await Assert.That(both).IsEqualTo(AggregatedErrorCount);
        await Assert.That(one).IsEqualTo(1);
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies attached errors publish populated views and preserve retired snapshots.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AttachedErrorPublicationMatchesWpfOrdering()
    {
        var target = new ValidationObservingTextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = new ThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        var rule = new AlwaysInvalidRule(ManualError);
        var first = new ValidationError(rule, expression, FirstError, null);
        Validation.MarkInvalid(expression, first);
        var retiredView = Validation.GetErrors(target);
        var errorsCountAtPublication = target.ErrorsCountAtPublication;
        var hasErrorAtPublication = target.HasErrorAtErrorsPublication;
        Validation.ClearInvalid(expression);
        var retainedCount = retiredView.Count;

        var second = new ValidationError(rule, expression, SecondError, null);
        Validation.MarkInvalid(expression, second);
        var currentView = Validation.GetErrors(target);

        await Assert.That(errorsCountAtPublication).IsEqualTo(1);
        await Assert.That(hasErrorAtPublication).IsFalse();
        await Assert.That(retainedCount).IsEqualTo(1);
        await Assert.That(retiredView[0]).IsSameReferenceAs(first);
        await Assert.That(currentView).IsNotSameReferenceAs(retiredView);
        await Assert.That(currentView[0]).IsSameReferenceAs(second);
    }

    /// <summary>Verifies reentrant clearing during first error publication leaves no ghost state.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReentrantErrorsPublicationCannotLeaveGhostState()
    {
        var target = new ValidationObservingTextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = new ThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        target.ErrorsPublished = () => Validation.ClearInvalid(expression);

        Validation.MarkInvalid(expression, new(new AlwaysInvalidRule(ManualError), expression, "reentrant", null));

        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies replacing a primary error adds before removing without a valid-state transition.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReplacingErrorAddsBeforeRemovingOldError()
    {
        var target = new ValidationObservingTextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = new ThrowingModel(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            NotifyOnValidationError = true,
        });
        var actions = new List<ValidationErrorEventAction>();
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        var rule = new AlwaysInvalidRule(ManualError);
        Validation.MarkInvalid(expression, new(rule, expression, FirstError, null));
        actions.Clear();
        target.HasErrorTransitions.Clear();

        Validation.MarkInvalid(expression, new(rule, expression, SecondError, null));

        await Assert.That(actions.Count).IsEqualTo(ReplacementEventCount);
        await Assert.That(actions[0]).IsEqualTo(ValidationErrorEventAction.Added);
        await Assert.That(actions[1]).IsEqualTo(ValidationErrorEventAction.Removed);
        await Assert.That(target.HasErrorTransitions).IsEmpty();
        await Assert.That(Validation.GetHasError(target)).IsTrue();
    }

    /// <summary>Verifies alternate adorner-site relationships remain reciprocal through replacement and clearing.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ValidationAdornerSitesRemainReciprocal()
    {
        var validated = new TextBox();
        var firstSite = new Border();
        var secondSite = new Border();
        Validation.SetValidationAdornerSite(validated, firstSite);
        var firstReciprocal = Validation.GetValidationAdornerSiteFor(firstSite);
        Validation.SetValidationAdornerSite(validated, secondSite);

        await Assert.That(firstReciprocal).IsSameReferenceAs(validated);
        await Assert.That(Validation.GetValidationAdornerSiteFor(firstSite)).IsNull();
        await Assert.That(Validation.GetValidationAdornerSite(validated)).IsSameReferenceAs(secondSite);
        await Assert.That(Validation.GetValidationAdornerSiteFor(secondSite)).IsSameReferenceAs(validated);

        Validation.SetValidationAdornerSiteFor(firstSite, validated);

        await Assert.That(Validation.GetValidationAdornerSite(validated)).IsSameReferenceAs(firstSite);
        await Assert.That(Validation.GetValidationAdornerSiteFor(secondSite)).IsNull();
        Validation.SetValidationAdornerSiteFor(firstSite, null);
        await Assert.That(Validation.GetValidationAdornerSite(validated)).IsNull();
    }

    /// <summary>Verifies disposing an invalid expression removes its attached state.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DisposingExpressionRemovesValidationError()
    {
        var source = new TextBlock { Text = "source" };
        var target = new TextBox();
        var binding = new Binding(nameof(TextBlock.Text)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        binding.ValidationRules.Add(new AlwaysInvalidRule("invalid"));
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        expression.UpdateSource();
        var invalid = Validation.GetHasError(target);
        expression.Dispose();

        await Assert.That(invalid).IsTrue();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies the two post-write validation steps receive their owning expression.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task UpdatedAndCommittedRulesReceiveBindingOwner()
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var updated = new CapturingRule(ValidationStep.UpdatedValue);
        var committed = new CapturingRule(ValidationStep.CommittedValue);
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(updated);
        binding.ValidationRules.Add(committed);
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        target.SetCurrentValue(TextBox.TextProperty, AcceptedValue);
        expression.UpdateSource();

        await Assert.That(updated.Value).IsSameReferenceAs(expression);
        await Assert.That(committed.Value).IsSameReferenceAs(expression);
        await Assert.That(source.Value).IsEqualTo(AcceptedValue);
    }

    /// <summary>Verifies absent, suppressing, and supplied exception-filter results remain distinct.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExceptionFiltersMatchWpfResultSemantics()
    {
        var absent = CreateThrowingBinding();
        RejectSourceWrite(absent.Target, absent.Expression);
        var absentError = absent.Expression.ValidationError;

        var suppressed = CreateThrowingBinding(static (_, _) => null);
        RejectSourceWrite(suppressed.Target, suppressed.Expression);

        ValidationError? suppliedError = null;
        var supplied = CreateThrowingBinding((owner, error) =>
            suppliedError = new(new ExceptionValidationRule(), owner, "supplied error", error));
        RejectSourceWrite(supplied.Target, supplied.Expression);

        await Assert.That(absentError).IsNotNull();
        await Assert.That(absentError!.ErrorContent).IsEqualTo("rejected by model");
        await Assert.That(suppressed.Expression.HasValidationError).IsFalse();
        await Assert.That(Validation.GetErrors(suppressed.Target)).IsEmpty();
        await Assert.That(suppliedError).IsNotNull();
        await Assert.That(supplied.Expression.ValidationError).IsSameReferenceAs(suppliedError);
    }

    /// <summary>Verifies a rule that retires its binding cannot publish a stale failure afterward.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReentrantRuleCannotPublishAfterBindingClear()
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.ValidationRules.Add(new CallbackRule(() => BindingOperations.ClearBinding(target, TextBox.TextProperty)));
        var expression = target.SetBinding(TextBox.TextProperty, binding);

        target.SetCurrentValue(TextBox.TextProperty, "candidate");
        expression.UpdateSource();

        await Assert.That(BindingOperations.GetBindingExpression(target, TextBox.TextProperty)).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
        await Assert.That(source.Value).IsEqualTo(InitialValue);
    }

    /// <summary>Verifies a removed-error handler cannot let an outer replacement publish a ghost error.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ReentrantRemovedHandlerCannotPublishReplacementError()
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            NotifyOnValidationError = true,
        });
        var rule = new AlwaysInvalidRule(ManualError);
        Validation.MarkInvalid(expression, new(rule, expression, FirstError, null));
        Validation.AddErrorHandler(target, (_, args) =>
        {
            if (args.Action != ValidationErrorEventAction.Removed)
            {
                return;
            }

            BindingOperations.ClearBinding(target, TextBox.TextProperty);
        });

        Validation.MarkInvalid(expression, new(rule, expression, "replacement", null));

        await Assert.That(BindingOperations.GetBindingExpression(target, TextBox.TextProperty)).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Verifies raw nonvisual retirement clears attached validation state.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ClearingNonvisualBindingRemovesValidationState()
    {
        var source = new ThrowingModel();
        var target = new NonvisualTarget();
        var expression = BindingOperations.SetBinding(target, NonvisualTarget.ValueProperty, new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        Validation.MarkInvalid(expression, new(new AlwaysInvalidRule(ManualError), expression, "nonvisual", null));

        BindingOperations.ClearBinding(target, NonvisualTarget.ValueProperty);

        await Assert.That(BindingOperations.GetBindingExpression(target, NonvisualTarget.ValueProperty)).IsNull();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Creates one exception-validating binding with an optional configured filter.</summary>
    /// <param name="filter">The filter to configure, or null to leave the property absent.</param>
    /// <returns>The source, target, and attached expression.</returns>
    private static (ThrowingModel Source, TextBox Target, BindingExpressionBase Expression) CreateThrowingBinding(
        UpdateSourceExceptionFilterCallback? filter = null)
    {
        var source = new ThrowingModel();
        var target = new TextBox();
        var binding = new Binding(nameof(ThrowingModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
        };
        if (filter is not null)
        {
            binding.UpdateSourceExceptionFilter = filter;
        }

        return (source, target, target.SetBinding(TextBox.TextProperty, binding));
    }

    /// <summary>Attempts the sentinel model write that is expected to throw.</summary>
    /// <param name="target">The bound target.</param>
    /// <param name="expression">The source-writing expression.</param>
    private static void RejectSourceWrite(TextBox target, BindingExpressionBase expression)
    {
        target.SetCurrentValue(TextBox.TextProperty, RejectedValue);
        expression.UpdateSource();
    }

    /// <summary>Creates a target whose only external retention should be weak.</summary>
    /// <param name="source">The intentionally long-lived notification source.</param>
    /// <returns>A weak reference to the abandoned target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<TextBox> CreateAbandonedTarget(NotifyErrorModel source)
    {
        var target = new TextBox();
        _ = target.SetBinding(TextBox.TextProperty, new Binding(nameof(NotifyErrorModel.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });
        return new(target);
    }

    /// <summary>Forces bounded full collections until the weak target retires or the attempts are exhausted.</summary>
    /// <param name="target">The target expected to become unreachable.</param>
    /// <typeparam name="T">The weakly referenced object type.</typeparam>
    private static void CollectGarbage<T>(WeakReference<T> target)
        where T : class
    {
        const int maximumAttempts = 10;
        for (var attempt = 0; attempt < maximumAttempts; attempt++)
        {
            _ = GC.GetTotalMemory(true);
            GC.WaitForPendingFinalizers();
            _ = IsTargetAlive(target);
        }
    }

    /// <summary>Limits the JIT lifetime of the temporary strong target returned by a weak-reference probe.</summary>
    /// <param name="target">The weak target reference.</param>
    /// <returns>Whether the target remains alive.</returns>
    /// <typeparam name="T">The weakly referenced object type.</typeparam>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsTargetAlive<T>(WeakReference<T> target)
        where T : class => target.TryGetTarget(out _);

    /// <summary>Validates a numeric text range before conversion.</summary>
    private sealed class RangeRule : ValidationRule
    {
        /// <summary>Gets or sets the inclusive minimum.</summary>
        internal int Minimum { get; set; }

        /// <summary>Gets or sets the inclusive maximum.</summary>
        internal int Maximum { get; set; } = 100;

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) =>
            int.TryParse(value as string, NumberStyles.Integer, cultureInfo, out var number) && number >= Minimum && number <= Maximum
                ? ValidationResult.ValidResult
                : new(false, $"Age must be between {Minimum} and {Maximum}.");
    }

    /// <summary>Always rejects the proposed value with deterministic content.</summary>
    /// <param name="message">The deterministic error content.</param>
    private sealed class AlwaysInvalidRule(string message) : ValidationRule
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => new(false, message);
    }

    /// <summary>Captures the value supplied to one staged validation rule.</summary>
    private sealed class CapturingRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="CapturingRule"/> class.</summary>
        /// <param name="step">The stage to observe.</param>
        /// <param name="validatesOnTargetUpdated">Whether source-to-target transfers should run the rule.</param>
        internal CapturingRule(ValidationStep step, bool validatesOnTargetUpdated = false)
            : base(step, validatesOnTargetUpdated)
        {
        }

        /// <summary>Gets the most recently supplied value.</summary>
        internal object? Value { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Value = value;
            return ValidationResult.ValidResult;
        }
    }

    /// <summary>Records its input and allows the test to switch between acceptance and rejection.</summary>
    private sealed class MutableRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="MutableRule"/> class.</summary>
        /// <param name="step">The stage to observe.</param>
        /// <param name="validatesOnTargetUpdated">Whether source-to-target transfers should run the rule.</param>
        internal MutableRule(ValidationStep step, bool validatesOnTargetUpdated = false)
            : base(step, validatesOnTargetUpdated)
        {
        }

        /// <summary>Gets or sets whether validation succeeds.</summary>
        internal bool IsValid { get; set; } = true;

        /// <summary>Gets the most recently supplied value.</summary>
        internal object? Value { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Value = value;
            return IsValid ? ValidationResult.ValidResult : new(false, MutableFailure);
        }
    }

    /// <summary>Rejects one stage-specific value while accepting the source proposal that produces it.</summary>
    private sealed class RejectValueRule : ValidationRule
    {
        /// <summary>The value rejected by the rule.</summary>
        private readonly object? _rejectedValue;

        /// <summary>Initializes a new instance of the <see cref="RejectValueRule"/> class.</summary>
        /// <param name="rejectedValue">The value to reject.</param>
        /// <param name="step">The stage at which the rule participates.</param>
        /// <param name="validatesOnTargetUpdated">Whether source-to-target transfers should run the rule.</param>
        internal RejectValueRule(object? rejectedValue, ValidationStep step, bool validatesOnTargetUpdated)
            : base(step, validatesOnTargetUpdated) => _rejectedValue = rejectedValue;

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => Equals(value, _rejectedValue)
            ? new(false, "rejected effective value")
            : ValidationResult.ValidResult;
    }

    /// <summary>Counts each applicable source- and target-validation pass.</summary>
    private sealed class CountingRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="CountingRule"/> class.</summary>
        /// <param name="step">The stage at which the rule participates.</param>
        /// <param name="validatesOnTargetUpdated">Whether source-to-target transfers should run the rule.</param>
        internal CountingRule(ValidationStep step, bool validatesOnTargetUpdated)
            : base(step, validatesOnTargetUpdated)
        {
        }

        /// <summary>Gets the number of completed validations.</summary>
        internal int InvocationCount { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            InvocationCount++;
            return ValidationResult.ValidResult;
        }
    }

    /// <summary>Runs a reentrant callback before returning a deterministic failure.</summary>
    /// <param name="callback">The application callback.</param>
    private sealed class CallbackRule(Action callback) : ValidationRule
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            callback();
            return new(false, "retired failure");
        }
    }

    /// <summary>Converts numeric source values to and from text.</summary>
    private sealed class IntegerConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value?.ToString();

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            int.Parse((string)value!, NumberStyles.Integer, culture);
    }

    /// <summary>Distinguishes raw target text from the unconverted numeric source.</summary>
    private sealed class PrefixConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => $"source:{value}";

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Returns one configured source-update sentinel while preserving forward values.</summary>
    /// <param name="result">The configured ConvertBack result.</param>
    private sealed class ConvertBackResultConverter(object? result) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => result;
    }

    /// <summary>Propagates an application ConvertBack failure like WPF.</summary>
    private sealed class ThrowingConvertBackConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new InvalidOperationException("conversion failed");
    }

    /// <summary>Provides a numeric source.</summary>
    private sealed class NumericModel
    {
        /// <summary>Gets or sets the accepted age.</summary>
        public int Age { get; set; }
    }

    /// <summary>Rejects one sentinel source value.</summary>
    private sealed class ThrowingModel
    {
        /// <summary>Gets or sets the accepted value.</summary>
        public string Value
        {
            get;
            set
            {
                if (value == RejectedValue)
                {
                    throw new TargetInvocationException(new InvalidOperationException("rejected by model"));
                }

                field = value;
            }
        } = InitialValue;
    }

    /// <summary>Normalizes accepted source values so the binding must retransfer the effective value.</summary>
    private sealed class CoercingModel
    {
        /// <summary>Gets or sets the normalized value.</summary>
        public string Value
        {
            get;
            set => field = value.Trim().ToUpperInvariant();
        } = InitialValue;
    }

    /// <summary>Throws a critical exception from a reflected source setter.</summary>
    private sealed class SecurityThrowingModel
    {
        /// <summary>Gets or sets the value that can never be updated.</summary>
        public string Value
        {
            get => InitialValue;
            set => throw new SecurityException("critical source failure");
        }
    }

    /// <summary>Reports synchronous property validation.</summary>
    private sealed class DataErrorModel : IDataErrorInfo
    {
        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <summary>Gets or sets the editable name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <inheritdoc/>
        public string this[string columnName] => columnName == nameof(Name) && Name.Length < 3
            ? "Name requires at least three characters."
            : string.Empty;
    }

    /// <summary>Counts synchronous validation lookups for explicit-rule routing checks.</summary>
    private sealed class CountingDataErrorModel : IDataErrorInfo
    {
        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <summary>Gets or sets the bound value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets the number of property queries.</summary>
        internal int QueryCount { get; private set; }

        /// <inheritdoc/>
        public string this[string columnName]
        {
            get
            {
                QueryCount++;
                return columnName == nameof(Value) && Value.Length < 3 ? "Value is too short." : string.Empty;
            }
        }
    }

    /// <summary>Reports asynchronous validation changes.</summary>
    private sealed class NotifyErrorModel : INotifyDataErrorInfo
    {
        /// <summary>The current error payloads.</summary>
        private string[] _errors = [];

        /// <summary>The explicitly managed event handlers.</summary>
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;

        /// <summary>The number of completed provider queries.</summary>
        private int _queryCount;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged
        {
            add
            {
                _errorsChanged += value;
                SubscriberCount++;
            }

            remove
            {
                _errorsChanged -= value;
                SubscriberCount--;
                var callback = OnRemove;
                OnRemove = null;
                callback?.Invoke();
            }
        }

        /// <inheritdoc/>
        public bool HasErrors => _errors.Length != 0;

        /// <summary>Gets or sets the bound value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets the number of active notification subscribers.</summary>
        internal int SubscriberCount { get; private set; }

        /// <summary>Gets the number of completed provider queries.</summary>
        internal int QueryCount => System.Threading.Volatile.Read(ref _queryCount);

        /// <summary>Gets or sets a one-shot callback invoked after a handler is removed.</summary>
        internal Action? OnRemove { get; set; }

        /// <summary>Gets or sets whether error enumeration should fail.</summary>
        internal bool ThrowOnGetErrors { get; set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName)
        {
            _ = System.Threading.Interlocked.Increment(ref _queryCount);
            return ThrowOnGetErrors ? new ThrowingEnumerable() : _errors;
        }

        /// <summary>Changes the source-side error independently of its value.</summary>
        /// <param name="error">The new error or null.</param>
        internal void SetError(string? error) => SetErrors(error is null ? [] : [error]);

        /// <summary>Replaces every source-side error independently of its value.</summary>
        /// <param name="errors">The complete current error set.</param>
        internal void SetErrors(params string[] errors)
        {
            _errors = errors;
            RaiseErrorsChanged();
        }

        /// <summary>Replaces every error without raising a change notification.</summary>
        /// <param name="errors">The complete current error set.</param>
        internal void SetErrorsSilently(params string[] errors) => _errors = errors;

        /// <summary>Raises an error-set notification without changing its contents.</summary>
        /// <param name="propertyName">The property whose errors changed.</param>
        internal void RaiseErrorsChanged(string? propertyName = nameof(Value)) => _errorsChanged?.Invoke(this, new(propertyName));
    }

    /// <summary>Reports entity-level errors from the current value of another binding.</summary>
    private sealed class NotifyValueHolder : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound child value.</summary>
        public NotifyErrorModel Child
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Child)));
            }
        } = new() { Value = "child" };
    }

    /// <summary>Throws from synchronous data-error lookup to verify WPF-compatible containment.</summary>
    private sealed class ThrowingDataErrorModel : IDataErrorInfo
    {
        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <summary>Gets or sets the bound value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <inheritdoc/>
        public string this[string columnName] => throw new InvalidOperationException("faulty indexer");
    }

    /// <summary>Throws while enumerating notification errors.</summary>
    private sealed class ThrowingEnumerable : IEnumerable
    {
        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => throw new InvalidOperationException("concurrent errors");
    }

    /// <summary>Provides a dependency-property target without any visual lifetime.</summary>
    private sealed class NonvisualTarget : DependencyObject
    {
        /// <summary>Identifies the bindable value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(string),
            typeof(NonvisualTarget),
            new(string.Empty));

        /// <summary>Gets or sets the bound value.</summary>
        internal string Value
        {
            get => (string?)GetValue(ValueProperty) ?? string.Empty;
            set => SetValue(ValueProperty, value);
        }
    }

    /// <summary>Observes attached validation property publication from inside the dependency-property callback.</summary>
    private sealed class ValidationObservingTextBox : TextBox
    {
        /// <summary>Gets the error count observed when the collection property was first published.</summary>
        internal int ErrorsCountAtPublication { get; private set; }

        /// <summary>Gets whether the boolean error property was already true when the collection was published.</summary>
        internal bool HasErrorAtErrorsPublication { get; private set; }

        /// <summary>Gets error-state transitions observed by the target.</summary>
        internal List<bool> HasErrorTransitions { get; } = [];

        /// <summary>Gets or sets a callback invoked during errors-property publication.</summary>
        internal Action? ErrorsPublished { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (ReferenceEquals(e.Property, Validation.ErrorsProperty))
            {
                ErrorsCountAtPublication = Validation.GetErrors(this).Count;
                HasErrorAtErrorsPublication = Validation.GetHasError(this);
                ErrorsPublished?.Invoke();
            }
            else if (ReferenceEquals(e.Property, Validation.HasErrorProperty))
            {
                HasErrorTransitions.Add((bool)e.NewValue!);
            }

            base.OnPropertyChanged(e);
        }
    }

    /// <summary>Provides two independently bound dimensions.</summary>
    private sealed class SizeModel
    {
        /// <summary>Gets or sets the width.</summary>
        public double Width { get; set; }

        /// <summary>Gets or sets the height.</summary>
        public double Height { get; set; }
    }
}
