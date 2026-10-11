// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies what a multi-binding does with an explicit DataErrorValidationRule or NotifyDataErrorValidationRule in its ValidationRules, as upstream does.</summary>
public sealed class MultiBindingExplicitRuleTests
{
    /// <summary>The last name the source reports a data error for.</summary>
    private const string InvalidLast = "invalid";

    /// <summary>The first name of an edit.</summary>
    private const string EditedFirst = "Grace";

    /// <summary>Covers MultiBindingExpression.UpdateSource: a DataErrorValidationRule of the multi-binding receives the multi-binding expression and rejects it, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DataErrorRuleOfTheMultiBindingRejectsTheMultiBindingExpression()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidationRules.Add(new DataErrorValidationRule());
        var target = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        target.Text = $"{EditedFirst}|Lovelace";

        await Assert.That(expression.UpdateSource).Throws<InvalidOperationException>();
    }

    /// <summary>Covers MultiBindingExpression.UpdateSource: a NotifyDataErrorValidationRule in the rules of the multi-binding accepts every value, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NotifyDataErrorRuleOfTheMultiBindingAcceptsEveryValue()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        definition.ValidationRules.Add(new NotifyDataErrorValidationRule());
        var target = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, definition);
        target.Text = $"{EditedFirst}|{InvalidLast}";

        expression.UpdateSource();

        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Covers the child expression: an explicit DataErrorValidationRule in the rules of a child reports the data error of that child only.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DataErrorRuleOfAChildReportsOnlyThatChild()
    {
        var source = new PersonSource();
        var definition = CreateDefinition(source);
        ((Binding)definition.Bindings[1]).ValidationRules.Add(new DataErrorValidationRule());
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        target.Text = $"{EditedFirst}|{InvalidLast}";

        expression.UpdateSource();

        await Assert.That(expression.BindingExpressions[1].HasError).IsTrue();
        await Assert.That(expression.BindingExpressions[0].HasError).IsFalse();
        await Assert.That(expression.HasError).IsTrue();
    }

    /// <summary>Creates a two-way aggregate over both name properties that writes on request.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(PersonSource source)
    {
        var definition = new MultiBinding
        {
            Converter = new NameConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source });
        return definition;
    }

    /// <summary>Holds a first name and a last name and reports a data error for one last name.</summary>
    private sealed class PersonSource : INotifyPropertyChanged, IDataErrorInfo
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = "Ada";

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = "Lovelace";

        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <inheritdoc/>
        public string this[string columnName] => columnName == nameof(LastName) && LastName == InvalidLast ? InvalidLast : string.Empty;
    }

    /// <summary>Joins and splits a name with a bar.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <summary>The number of parts of a name.</summary>
        private const int NameParts = 2;

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', NameParts);
            return parts.Length == NameParts ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }
}
