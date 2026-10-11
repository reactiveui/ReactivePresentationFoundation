// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the validation and notification switches of a multi-binding against MultiBindingExpression, BindingExpressionBase and BindingExpression.</summary>
public sealed class MultiBindingValidationTests
{
    /// <summary>The first name the source starts with.</summary>
    private const string InitialFirst = "Ada";

    /// <summary>The last name the source starts with.</summary>
    private const string InitialLast = "Lovelace";

    /// <summary>The last name whose setter throws.</summary>
    private const string FailingLast = "bad";

    /// <summary>The last name for which the source reports a data error.</summary>
    private const string InvalidLast = "invalid";

    /// <summary>The first name of an edit.</summary>
    private const string EditedFirst = "Grace";

    /// <summary>The number of parts of an edited name.</summary>
    private const int NameParts = 2;

    /// <summary>The filter content that replaces the exception message.</summary>
    private const string FilteredContent = "filtered";

    /// <summary>Covers BindingExpressionBase constructor and BindingExpression.UpdateSource: the multi-binding switch makes a child setter failure an error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingValidatesOnExceptionsReachesTheChildren()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";
        var child = expression.BindingExpressions[1];

        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(child.ValidationError!.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(child.ValidationError!.Exception).IsTypeOf<InvalidOperationException>();
        await Assert.That(expression.HasError).IsTrue();
        await Assert.That(expression.HasValidationError).IsTrue();
        await Assert.That(expression.ValidationError).IsSameReferenceAs(child.ValidationError);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
    }

    /// <summary>Covers BindingExpression.UpdateSource: without an exception switch a child setter failure is not an error and the other children are written.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SetterFailureWithoutAnExceptionSwitchIsNotAnError()
    {
        var source = new PersonSource();
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, CreateDefinition(source));

        target.Text = $"{EditedFirst}|{FailingLast}";

        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
    }

    /// <summary>Covers BindingExpressionBase constructor: an ExceptionValidationRule of the multi-binding also turns child failures into errors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExceptionValidationRuleOfTheMultiBindingReachesTheChildren()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidationRules.Add(new ExceptionValidationRule());
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";

        await Assert.That(expression.BindingExpressions[1].HasError).IsTrue();
    }

    /// <summary>Covers BindingExpression.ProcessException and CallDoFilterException: the filter of the multi-binding supplies the error content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingFilterReplacesTheErrorContent()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        object? seenExpression = null;
        Exception? seenException = null;
        definition.UpdateSourceExceptionFilter = (expression, exception) =>
        {
            seenExpression = expression;
            seenException = exception;
            return FilteredContent;
        };
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";
        var child = expression.BindingExpressions[1];

        await Assert.That(seenExpression).IsSameReferenceAs(child);
        await Assert.That(seenException).IsTypeOf<InvalidOperationException>();
        await Assert.That(child.ValidationError!.ErrorContent).IsEqualTo(FilteredContent);
    }

    /// <summary>Covers BindingExpression.ProcessException: a filter that returns null suppresses the error, a returned ValidationError is used as is.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingFilterCanSuppressOrSupplyTheError()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        var suppress = true;
        ValidationError? supplied = null;
        definition.UpdateSourceExceptionFilter = (expression, exception) =>
        {
            if (suppress)
            {
                return null;
            }

            supplied = new(new ExceptionValidationRule(), expression, "supplied", exception);
            return supplied;
        };
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";
        var suppressed = expression.HasError;
        suppress = false;
        target.Text = $"{EditedFirst}|{FailingLast}{FailingLast}";
        target.Text = $"{EditedFirst}|{FailingLast}";

        await Assert.That(suppressed).IsFalse();
        await Assert.That(expression.BindingExpressions[1].ValidationError).IsSameReferenceAs(supplied);
    }

    /// <summary>Covers BindingExpression.ProcessException: a filter of the child binding wins over the filter of the multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildFilterWinsOverMultiBindingFilter()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        var multiCalls = 0;
        definition.UpdateSourceExceptionFilter = (_, _) =>
        {
            multiCalls++;
            return "multi";
        };
        ((Binding)definition.Bindings[1]).UpdateSourceExceptionFilter = static (_, _) => "child";
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";

        await Assert.That(multiCalls).IsEqualTo(0);
        await Assert.That(expression.BindingExpressions[1].ValidationError!.ErrorContent).IsEqualTo("child");
    }

    /// <summary>Covers BindingExpression.ConvertProposedValue: a failing child converter is an error of the child through the filter of the multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildConverterFailureIsProcessedLikeASetterFailure()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        ((Binding)definition.Bindings[1]).Converter = new ThrowingConverter();
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InitialLast}";

        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
        await Assert.That(expression.BindingExpressions[1].ValidationError!.RuleInError).IsTypeOf<ExceptionValidationRule>();
    }

    /// <summary>Covers BindingExpressionBase.AddValidationError: the Validation.Error event of the multi-binding's own rule errors follows its NotifyOnValidationError switch.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NotifyOnValidationErrorRaisesTheErrorEventForTheMultiBinding()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.NotifyOnValidationError = true;
        var rule = new LastNameRule();
        definition.ValidationRules.Add(rule);
        var target = new TextBox();
        List<ValidationErrorEventAction> actions = [];
        Validation.AddErrorHandler(target, (_, args) => actions.Add(args.Action));
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";
        target.Text = $"{EditedFirst}|{InitialLast}";

        await Assert.That(actions.Count).IsEqualTo(NameParts);
        await Assert.That(actions[0]).IsEqualTo(ValidationErrorEventAction.Added);
        await Assert.That(actions[1]).IsEqualTo(ValidationErrorEventAction.Removed);
        await Assert.That(expression.HasError).IsFalse();
    }

    /// <summary>Covers BindingExpressionBase.AddValidationError: without NotifyOnValidationError the error is added silently.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WithoutNotifyOnValidationErrorNoEventIsRaised()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidationRules.Add(new LastNameRule());
        var target = new TextBox();
        var events = 0;
        Validation.AddErrorHandler(target, (_, _) => events++);
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";

        await Assert.That(events).IsEqualTo(0);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
    }

    /// <summary>Covers BindingExpressionBase.AddValidationError: a child error raises the event by the NotifyOnValidationError switch of the child binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildErrorsRaiseTheEventByTheChildSwitch()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnExceptions = true;
        ((Binding)definition.Bindings[1]).NotifyOnValidationError = true;
        var events = 0;
        var target = new TextBox();
        Validation.AddErrorHandler(target, (_, _) => events++);
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{FailingLast}";

        await Assert.That(events).IsEqualTo(1);
    }

    /// <summary>Covers MultiBindingExpression.OnTargetUpdated and OnSourceUpdated: the transfer events follow the switches of the multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NotifyOnTargetAndSourceUpdatedRaiseTheTransferEvents()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.NotifyOnTargetUpdated = true;
        definition.NotifyOnSourceUpdated = true;
        var targetUpdates = 0;
        var sourceUpdates = 0;
        var target = new TextBox();
        target.AddHandler(Binding.TargetUpdatedEvent, new EventHandler<DataTransferEventArgs>((_, _) => targetUpdates++));
        target.AddHandler(Binding.SourceUpdatedEvent, new EventHandler<DataTransferEventArgs>((_, _) => sourceUpdates++));
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        var afterAttach = targetUpdates;

        target.Text = $"{EditedFirst}|{InitialLast}";

        var afterEdit = targetUpdates;
        source.LastName = "Byron";
        source.RaiseLastNameChanged();

        await Assert.That(afterAttach).IsGreaterThan(0);
        await Assert.That(sourceUpdates).IsEqualTo(1);
        await Assert.That(afterEdit).IsEqualTo(afterAttach);
        await Assert.That(targetUpdates).IsGreaterThan(afterEdit);
        await Assert.That(target.Text).IsEqualTo($"{EditedFirst}|Byron");
    }

    /// <summary>Covers MultiBindingExpression.OnTargetUpdated: no event is raised when the switches are off.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TransferEventsStaySilentByDefault()
    {
        var source = new PersonSource();
        var events = 0;
        var target = new TextBox();
        target.AddHandler(Binding.TargetUpdatedEvent, new EventHandler<DataTransferEventArgs>((_, _) => events++));
        target.AddHandler(Binding.SourceUpdatedEvent, new EventHandler<DataTransferEventArgs>((_, _) => events++));
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, CreateDefinition(source));

        target.Text = $"{EditedFirst}|{InitialLast}";

        await Assert.That(events).IsEqualTo(0);
    }

    /// <summary>Covers BindingExpression.Validate: the data error of a child whose binding validates on data errors is an error of that child.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildValidatesOnDataErrors()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        ((Binding)definition.Bindings[1]).ValidatesOnDataErrors = true;
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";
        var child = expression.BindingExpressions[1];
        var hadError = child.ValidationError;
        target.Text = $"{EditedFirst}|{InitialLast}";

        await Assert.That(hadError!.RuleInError).IsTypeOf<DataErrorValidationRule>();
        await Assert.That(hadError.ErrorContent).IsEqualTo(InvalidLast);
        await Assert.That(child.HasError).IsFalse();
        await Assert.That(expression.HasError).IsFalse();
    }

    /// <summary>Covers BindingExpression.Validate: ValidatesOnDataErrors of the multi-binding alone does not make the children check data errors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingDataErrorSwitchDoesNotReachTheChildren()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidatesOnDataErrors = true;
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";

        await Assert.That(expression.HasError).IsFalse();
    }

    /// <summary>Covers BindingExpressionBase.Validate: the rules of a child run at the converted step and keep the child from writing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildRulesRunAndBlockOnlyTheirChild()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        ((Binding)definition.Bindings[1]).ValidationRules.Add(new LastNameRule());
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";

        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(source.LastName).IsEqualTo(InitialLast);
        await Assert.That(expression.BindingExpressions[1].HasError).IsTrue();
        await Assert.That(expression.BindingExpressions[0].HasError).IsFalse();
        await Assert.That(expression.HasError).IsTrue();
    }

    /// <summary>Covers MultiBindingExpression.ValidateAndConvertProposedValue: ValidateWithoutUpdate runs the raw and converted rules of the children and writes nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ValidateWithoutUpdateChecksTheChildrenAndWritesNothing()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        ((Binding)definition.Bindings[1]).ValidationRules.Add(new LastNameRule());
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        target.Text = $"{EditedFirst}|{InvalidLast}";
        var rejected = expression.ValidateWithoutUpdate();
        var childHadError = expression.BindingExpressions[1].HasError;
        target.Text = $"{EditedFirst}|{InitialLast}";
        var accepted = expression.ValidateWithoutUpdate();

        await Assert.That(rejected).IsFalse();
        await Assert.That(childHadError).IsTrue();
        await Assert.That(accepted).IsTrue();
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
    }

    /// <summary>Creates a two-way aggregate over both name properties that writes at every change.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(PersonSource source)
    {
        var definition = new MultiBinding
        {
            Converter = new NameConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source });
        return definition;
    }

    /// <summary>Holds a first name and a last name; the last name setter rejects one value and the data error check another.</summary>
    private sealed class PersonSource : INotifyPropertyChanged, IDataErrorInfo
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = InitialFirst;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName
        {
            get;
            set
            {
                if (value == FailingLast)
                {
                    throw new InvalidOperationException("The last name is not accepted.");
                }

                field = value;
            }
        } = InitialLast;

        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <inheritdoc/>
        public string this[string columnName] => columnName == nameof(LastName) && LastName == InvalidLast ? InvalidLast : string.Empty;

        /// <summary>Notifies that the last name changed.</summary>
        public void RaiseLastNameChanged() => PropertyChanged?.Invoke(this, new(nameof(LastName)));
    }

    /// <summary>Joins and splits a name with a bar.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', NameParts);
            return parts.Length == NameParts ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }

    /// <summary>Throws on every reverse conversion.</summary>
    private sealed class ThrowingConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new FormatException("The value cannot be converted back.");
    }

    /// <summary>Rejects the invalid last name.</summary>
    private sealed class LastNameRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="LastNameRule"/> class.</summary>
        internal LastNameRule()
            : base(ValidationStep.ConvertedProposedValue, false)
        {
        }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo) => value switch
        {
            string text when text == InvalidLast => new(false, "rejected"),
            object[] values when values.Length > 1 && Equals(values[1], InvalidLast) => new(false, "rejected"),
            _ => ValidationResult.ValidResult,
        };
    }
}
