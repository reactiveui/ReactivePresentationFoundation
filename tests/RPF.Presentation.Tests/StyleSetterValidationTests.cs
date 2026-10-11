// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a two-way binding as the value of a setter validates what it writes back, as a local binding does.</summary>
public sealed class StyleSetterValidationTests
{
    /// <summary>The tag that makes the triggers active.</summary>
    private const string On = "on";

    /// <summary>A name a rule refuses.</summary>
    private const string Bad = "bad";

    /// <summary>A name every rule accepts.</summary>
    private const string Good = "good";

    /// <summary>The content of the error of a rule.</summary>
    private const string Refused = "refused";

    /// <summary>Where the setter is.</summary>
    public enum Layer
    {
        /// <summary>A setter of a style.</summary>
        Setter,

        /// <summary>A setter of a trigger of a style.</summary>
        StyleTrigger,

        /// <summary>A setter of a trigger of a control template.</summary>
        TemplateTrigger,
    }

    /// <summary>Verifies a rule that refuses the proposed value stops the write and marks the element, and a later valid write clears the error.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Layer.Setter)]
    [Arguments(Layer.StyleTrigger)]
    [Arguments(Layer.TemplateTrigger)]
    public async Task RuleRefusesTheProposedValueAndALaterValidWriteClearsTheError(Layer layer)
    {
        var binding = CreateBinding();
        binding.ValidationRules.Add(new RefuseRule(Bad, ValidationStep.RawProposedValue));
        var source = new ValidatingItem { Name = Good };
        var box = Create(layer, binding, source);

        box.SetCurrentValue(TextBox.TextProperty, Bad);
        var refused = (Validation.GetHasError(box), Validation.GetErrors(box).Count, source.Name);
        var content = Validation.GetErrors(box)[0].ErrorContent;
        box.SetCurrentValue(TextBox.TextProperty, "better");
        var accepted = (Validation.GetHasError(box), Validation.GetErrors(box).Count, source.Name);

        await Assert.That(refused).IsEqualTo((true, 1, Good));
        await Assert.That(content).IsEqualTo(Refused);
        await Assert.That(accepted).IsEqualTo((false, 0, "better"));
    }

    /// <summary>Verifies each rule runs at its step: on the converted value before the write, which a refusal prevents, and on the value after the write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RulesRunAtTheirValidationStep()
    {
        var converted = new RefuseRule(Bad.ToUpperInvariant(), ValidationStep.ConvertedProposedValue);
        var binding = CreateBinding();
        binding.Converter = new Upper();
        binding.ValidationRules.Add(converted);
        var updated = new RefuseRule(Good.ToUpperInvariant(), ValidationStep.UpdatedValue);
        binding.ValidationRules.Add(updated);
        var source = new ValidatingItem { Name = "start" };
        var box = Create(Layer.Setter, binding, source);

        box.SetCurrentValue(TextBox.TextProperty, Bad);
        var beforeWrite = (Validation.GetHasError(box), source.Name, updated.Calls);
        var seen = converted.Seen;
        box.SetCurrentValue(TextBox.TextProperty, Good);
        var afterWrite = (source.Name, updated.Calls);

        await Assert.That(beforeWrite).IsEqualTo((true, "start", 0));
        await Assert.That(seen).IsEqualTo(Bad.ToUpperInvariant());
        await Assert.That(afterWrite).IsEqualTo((Good.ToUpperInvariant(), 1));
    }

    /// <summary>Verifies an exception of the source setter becomes a validation error when the binding validates on exceptions.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Layer.Setter)]
    [Arguments(Layer.StyleTrigger)]
    [Arguments(Layer.TemplateTrigger)]
    public async Task ExceptionOfTheSourceBecomesAnError(Layer layer)
    {
        var binding = CreateBinding();
        binding.ValidatesOnExceptions = true;
        var source = new ValidatingItem { Name = Good };
        var box = Create(layer, binding, source);

        box.SetCurrentValue(TextBox.TextProperty, ValidatingItem.Throws);
        var error = Validation.GetErrors(box).Count == 1 ? Validation.GetErrors(box)[0] : null;
        var failed = (Validation.GetHasError(box), error?.Exception?.GetType(), source.Name);
        box.SetCurrentValue(TextBox.TextProperty, "fine");
        var recovered = (Validation.GetHasError(box), source.Name);

        await Assert.That(failed).IsEqualTo((true, typeof(InvalidOperationException), Good));
        await Assert.That(error?.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(recovered).IsEqualTo((false, "fine"));
    }

    /// <summary>Verifies a data error the source reports after the write marks the element, and the next valid write clears it.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Layer.Setter)]
    [Arguments(Layer.StyleTrigger)]
    [Arguments(Layer.TemplateTrigger)]
    public async Task DataErrorOfTheSourceBecomesAnError(Layer layer)
    {
        var binding = CreateBinding();
        binding.ValidatesOnDataErrors = true;
        var source = new ValidatingItem { Name = Good };
        var box = Create(layer, binding, source);

        box.SetCurrentValue(TextBox.TextProperty, ValidatingItem.Reports);
        var failed = (Validation.GetHasError(box), source.Name);
        var content = Validation.GetErrors(box).Count == 1 ? Validation.GetErrors(box)[0].ErrorContent : null;
        box.SetCurrentValue(TextBox.TextProperty, Good);
        var recovered = (Validation.GetHasError(box), source.Name);

        await Assert.That(failed).IsEqualTo((true, ValidatingItem.Reports));
        await Assert.That(content).IsEqualTo(ValidatingItem.DataError);
        await Assert.That(recovered).IsEqualTo((false, Good));
    }

    /// <summary>Verifies the errors a source notifies for the property mark the element while they last.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Layer.Setter)]
    [Arguments(Layer.StyleTrigger)]
    [Arguments(Layer.TemplateTrigger)]
    public async Task NotifiedErrorsOfTheSourceMarkTheElement(Layer layer)
    {
        var binding = CreateBinding();
        binding.ValidatesOnNotifyDataErrors = true;
        var source = new ValidatingItem { Name = Good };
        var box = Create(layer, binding, source);

        box.SetCurrentValue(TextBox.TextProperty, ValidatingItem.Notifies);
        var failed = (Validation.GetHasError(box), source.Name);
        var content = Validation.GetErrors(box).Count == 1 ? Validation.GetErrors(box)[0].ErrorContent : null;
        box.SetCurrentValue(TextBox.TextProperty, Good);
        var recovered = (Validation.GetHasError(box), source.Name);

        await Assert.That(failed).IsEqualTo((true, ValidatingItem.Notifies));
        await Assert.That(content).IsEqualTo(ValidatingItem.NotifiedError);
        await Assert.That(recovered).IsEqualTo((false, Good));
    }

    /// <summary>Verifies the error event is raised when an error is added and removed, only for a binding that notifies on validation errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorEventIsRaisedForABindingThatNotifies()
    {
        var notifying = CreateBinding();
        notifying.NotifyOnValidationError = true;
        notifying.ValidationRules.Add(new RefuseRule(Bad, ValidationStep.RawProposedValue));
        var silent = CreateBinding();
        silent.ValidationRules.Add(new RefuseRule(Bad, ValidationStep.RawProposedValue));
        var notified = Create(Layer.Setter, notifying, new());
        var quiet = Create(Layer.Setter, silent, new());
        List<ValidationErrorEventAction> notifiedActions = [];
        List<ValidationErrorEventAction> quietActions = [];
        Validation.AddErrorHandler(notified, (_, e) => notifiedActions.Add(e.Action));
        Validation.AddErrorHandler(quiet, (_, e) => quietActions.Add(e.Action));

        notified.SetCurrentValue(TextBox.TextProperty, Bad);
        quiet.SetCurrentValue(TextBox.TextProperty, Bad);
        notified.SetCurrentValue(TextBox.TextProperty, Good);
        quiet.SetCurrentValue(TextBox.TextProperty, Good);

        await Assert.That(notifiedActions).IsEquivalentTo([ValidationErrorEventAction.Added, ValidationErrorEventAction.Removed]);
        await Assert.That(quietActions.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the error goes away with the trigger that stops being active.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Layer.StyleTrigger)]
    [Arguments(Layer.TemplateTrigger)]
    public async Task ErrorGoesAwayWithTheTrigger(Layer layer)
    {
        var binding = CreateBinding();
        binding.ValidationRules.Add(new RefuseRule(Bad, ValidationStep.RawProposedValue));
        var box = Create(layer, binding, new ValidatingItem { Name = Good });

        box.SetCurrentValue(TextBox.TextProperty, Bad);
        var whileActive = Validation.GetHasError(box);
        box.Tag = null;
        var afterwards = Validation.GetHasError(box);

        await Assert.That((whileActive, afterwards)).IsEqualTo((true, false));
    }

    /// <summary>Creates a two-way binding to the name that writes at once.</summary>
    /// <returns>The binding.</returns>
    private static Binding CreateBinding() =>
        new(nameof(ValidatingItem.Name)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };

    /// <summary>Creates a text box whose text is set by a binding in a setter of a layer.</summary>
    /// <param name="layer">Where the setter is.</param>
    /// <param name="binding">The binding.</param>
    /// <param name="source">The data context.</param>
    /// <returns>The text box, with the setter in effect.</returns>
    private static TextBox Create(Layer layer, Binding binding, ValidatingItem source)
    {
        if (layer == Layer.Setter)
        {
            var style = new Style(typeof(TextBox));
            style.Setters.Add(new Setter(TextBox.TextProperty, binding));
            return new() { DataContext = source, Style = style };
        }

        var trigger = new Trigger { Property = FrameworkElement.TagProperty, Value = On };
        trigger.Setters.Add(new Setter(TextBox.TextProperty, binding));
        if (layer == Layer.StyleTrigger)
        {
            var style = new Style(typeof(TextBox));
            style.Triggers.Add(trigger);
            return new() { DataContext = source, Style = style, Tag = On };
        }

        var template = new ControlTemplate(typeof(TextBox)) { Factory = static _ => new Border() };
        template.Triggers.Add(trigger);
        var box = new TextBox { DataContext = source, Template = template, Tag = On };
        _ = box.ApplyTemplate();
        return box;
    }

    /// <summary>A rule that refuses one value at one step.</summary>
    /// <param name="refused">The refused value.</param>
    /// <param name="step">The step the rule runs at.</param>
    private sealed class RefuseRule(string refused, ValidationStep step) : ValidationRule(step, false)
    {
        /// <summary>Gets the value the rule saw last.</summary>
        internal object? Seen { get; private set; }

        /// <summary>Gets the number of times the rule ran.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Seen = value;
            Calls++;
            return Equals(value, refused) ? new(false, Refused) : ValidationResult.ValidResult;
        }
    }

    /// <summary>Converts text to upper case on the way to the source and leaves it alone on the way back.</summary>
    private sealed class Upper : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => ((string?)value)?.ToUpperInvariant();
    }
}
