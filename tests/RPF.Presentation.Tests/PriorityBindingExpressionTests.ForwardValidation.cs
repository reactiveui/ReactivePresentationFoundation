// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <content>Checks forward validation after parent-owned priority publication.</content>
public sealed partial class PriorityBindingExpressionTests
{
    /// <summary>The number of completed forward validations.</summary>
    private const int TwoValidations = 2;

    /// <summary>The LowerValue test value.</summary>
    private const string LowerValue = "lower";

    /// <summary>The UpdatedValue test value.</summary>
    private const string UpdatedValue = "updated";

    /// <summary>The HigherValue test value.</summary>
    private const string HigherValue = "higher";

    /// <summary>The FreshLowerValue test value.</summary>
    private const string FreshLowerValue = "fresh lower";

    /// <summary>Checks initial validation sees the published target and retains the original source snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialPriorityTransferValidatesPublishedTargetAndRawSource()
    {
        var source = new Producer(NumericSourceValue);
        var target = new TextBlock();
        var rawRule = new ForwardRule();
        var sourceRule = new ForwardRule { ValidationStep = ValidationStep.ConvertedProposedValue };
        var child = Child(source);
        child.ConverterCulture = CultureInfo.InvariantCulture;
        child.StringFormat = "value {0:F2}";
        child.ValidationRules.Add(rawRule);
        child.ValidationRules.Add(sourceRule);
        using var expression = target.SetBinding(TextBlock.TextProperty, Priority(child));
        await Assert.That(target.Text).IsEqualTo("value 12.50");
        await Assert.That(rawRule.Values).HasSingleItem();
        await Assert.That(rawRule.Values[0]).IsEqualTo("value 12.50");
        await Assert.That(sourceRule.Values).HasSingleItem();
        await Assert.That(sourceRule.Values[0]).IsEqualTo(NumericSourceValue);
    }

    /// <summary>Checks recovered candidates validate once after becoming active and ordinary updates do not repeat validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecoveredPriorityCandidateAndOrdinaryUpdatesEachValidateOnce()
    {
        var higher = new Producer(DependencyProperty.UnsetValue);
        var lower = new Producer(LowerValue);
        var rule = new ForwardRule { Reject = true };
        var child = Child(higher);
        child.ValidationRules.Add(rule);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(child, Child(lower)));
        var initialCount = rule.Values.Count;
        higher.Value = RecoveredValue;
        var recoveredCount = rule.Values.Count;
        var recoveredError = Validation.GetHasError(target);
        rule.Reject = false;
        higher.Value = UpdatedValue;
        await Assert.That(initialCount).IsEqualTo(0);
        await Assert.That(recoveredCount).IsEqualTo(1);
        await Assert.That(recoveredError).IsTrue();
        await Assert.That(rule.Values.Count).IsEqualTo(TwoValidations);
        await Assert.That(rule.Values[0]).IsEqualTo(RecoveredValue);
        await Assert.That(rule.Values[1]).IsEqualTo(UpdatedValue);
        await Assert.That(target.Text).IsEqualTo(UpdatedValue);
        await Assert.That(expression.HasValidationError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Checks a lower child's first activation and later reactivation both validate its newly published value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DormantPriorityCandidateValidatesOnEveryActivation()
    {
        var higher = new Producer(HigherValue);
        var lower = new Producer(LowerValue);
        var rule = new ForwardRule { Reject = true };
        var child = Child(lower);
        child.ValidationRules.Add(rule);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(higher), child));
        var dormantCount = rule.Values.Count;
        higher.Value = DependencyProperty.UnsetValue;
        var activeError = Validation.GetHasError(target);
        higher.Value = "higher again";
        var dormantError = Validation.GetHasError(target);
        lower.Value = FreshLowerValue;
        higher.Value = DependencyProperty.UnsetValue;
        await Assert.That(dormantCount).IsEqualTo(0);
        await Assert.That(activeError).IsTrue();
        await Assert.That(dormantError).IsFalse();
        await Assert.That(rule.Values.Count).IsEqualTo(TwoValidations);
        await Assert.That(rule.Values[0]).IsEqualTo(LowerValue);
        await Assert.That(rule.Values[1]).IsEqualTo(FreshLowerValue);
        await Assert.That(expression.HasValidationError).IsTrue();
        await Assert.That(target.Text).IsEqualTo(FreshLowerValue);
    }

    /// <summary>Checks implicit synchronous validation runs for initial selection and a recovered higher child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PriorityCandidatesApplyImplicitDataErrorsAfterPublication()
    {
        var higher = new ForwardDataErrorSource(DependencyProperty.UnsetValue);
        var lower = new ForwardDataErrorSource(LowerValue);
        var target = new TextBlock();
        higher.OnQuery = () => higher.PublishedValue = target.Text;
        lower.OnQuery = () => lower.PublishedValue = target.Text;
        var highChild = new Binding(nameof(ForwardDataErrorSource.Value)) { Source = higher, Mode = BindingMode.OneWay, ValidatesOnDataErrors = true };
        var lowChild = new Binding(nameof(ForwardDataErrorSource.Value)) { Source = lower, Mode = BindingMode.OneWay, ValidatesOnDataErrors = true };
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(highChild, lowChild));
        var initialError = Validation.GetHasError(target);
        var initialLowerQueries = lower.QueryCount;
        higher.Value = RecoveredValue;
        await Assert.That(initialError).IsTrue();
        await Assert.That(initialLowerQueries).IsEqualTo(1);
        await Assert.That(lower.PublishedValue).IsEqualTo(LowerValue);
        await Assert.That(higher.QueryCount).IsEqualTo(1);
        await Assert.That(higher.PublishedValue).IsEqualTo(RecoveredValue);
        await Assert.That(expression.HasValidationError).IsTrue();
        await Assert.That(Validation.GetErrors(target)).HasSingleItem();
        await Assert.That(Validation.GetErrors(target)[0].BindingInError).IsSameReferenceAs(expression.BindingExpressions[0]);
    }

    /// <summary>Checks a failed higher child's DoNothing event preserves the lower selection without republishing it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedHigherChildDoNothingRetainsTheLowerActiveCandidate()
    {
        var higher = new Producer(DependencyProperty.UnsetValue);
        var lower = new Producer(LowerValue);
        var rule = new ForwardRule();
        var child = Child(lower);
        child.ValidationRules.Add(rule);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(higher), child));
        var active = expression.ActiveBindingExpression;
        higher.Value = Binding.DoNothing;
        var retained = target.Text;
        var retainedActive = expression.ActiveBindingExpression;
        lower.Value = "lower updated";
        await Assert.That(retained).IsEqualTo(LowerValue);
        await Assert.That(retainedActive).IsSameReferenceAs(active);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(active);
        await Assert.That(target.Text).IsEqualTo("lower updated");
        await Assert.That(lower.ListenerCount).IsEqualTo(1);
        await Assert.That(rule.Values.Count).IsEqualTo(TwoValidations);
    }

    /// <summary>Checks a rule that changes priority selection cannot publish the superseded child's failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PriorityValidationReentryCannotPublishTheRetiredCandidateError()
    {
        var higher = new Producer(DependencyProperty.UnsetValue);
        var lower = new Producer(LowerValue);
        var rule = new ForwardRule { Reject = true, Callback = () => higher.Value = HigherValue };
        var child = Child(lower);
        child.ValidationRules.Add(rule);
        var target = new TextBlock();
        using var expression = (PriorityBindingExpression)target.SetBinding(TextBlock.TextProperty, Priority(Child(higher), child));
        await Assert.That(target.Text).IsEqualTo(HigherValue);
        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(expression.BindingExpressions[1].HasValidationError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(rule.Values).HasSingleItem();
    }

    /// <summary>Records source-to-target rule arguments and optional reentrant application work.</summary>
    private sealed class ForwardRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="ForwardRule"/> class.</summary>
        internal ForwardRule() => ValidatesOnTargetUpdated = true;

        /// <summary>Gets the values supplied by completed target transfers.</summary>
        internal List<object?> Values { get; } = [];

        /// <summary>Gets or sets whether the rule rejects its input.</summary>
        internal bool Reject { get; set; }

        /// <summary>Gets or sets the application callback run during validation.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Values.Add(value);
            Callback?.Invoke();
            return Reject ? new(false, "forward rejected") : ValidationResult.ValidResult;
        }
    }

    /// <summary>Supplies dynamic values and synchronous errors for selected-child validation.</summary>
    /// <param name="initialValue">The initial value, including the unavailable sentinel.</param>
    private sealed class ForwardDataErrorSource(object? initialValue) : INotifyPropertyChanged, IDataErrorInfo
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value and notifies its real binding observer.</summary>
        public object? Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = initialValue;

        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <summary>Gets the number of property error queries.</summary>
        internal int QueryCount { get; private set; }

        /// <summary>Gets or sets the target value observed during the property error query.</summary>
        internal string? PublishedValue { get; set; }

        /// <summary>Gets or sets application work invoked by the synchronous error query.</summary>
        internal Action? OnQuery { get; set; }

        /// <inheritdoc/>
        public string this[string columnName]
        {
            get
            {
                QueryCount++;
                OnQuery?.Invoke();
                return "source error";
            }
        }
    }
}
