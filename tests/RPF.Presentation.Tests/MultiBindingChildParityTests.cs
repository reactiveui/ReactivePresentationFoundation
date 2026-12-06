// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the parts of a multi-binding that WPF takes from its child expressions.</summary>
public sealed class MultiBindingChildParityTests
{
    /// <summary>The name of the first person.</summary>
    private const string First = "first";

    /// <summary>The name of the second person.</summary>
    private const string Second = "second";

    /// <summary>The extent of the layout of the items host.</summary>
    private const double LayoutExtent = 200;

    /// <summary>The name of the property all test sources share.</summary>
    private const string NameProperty = "Name";

    /// <summary>The name the source reports a data error for.</summary>
    private const string InvalidName = "invalid";

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a previous-data child decides with the data context of its predecessor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreviousDataChildJoinsTheGroupWhenThePredecessorSharesTheDataContext()
    {
        var first = new Person(First);
        var (group, expression) = Create(first, first, new(Second), false);

        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions.Contains(expression)).IsTrue();
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a previous-data child whose predecessor has another data context keeps the multi-binding ungrouped.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreviousDataChildWithAnotherDataContextKeepsTheMultiBindingUngrouped()
    {
        var second = new Person(Second);
        var (group, expression) = Create(second, new(First), second, false);

        await Assert.That(expression.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a previous-data child without a predecessor does not decide, so a later child does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PreviousDataChildWithoutPredecessorLetsALaterChildDecide()
    {
        var first = new Person(First);
        var (group, expression) = Create(first, first, new(Second), true);

        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
    }

    /// <summary>Covers MultiBindingChildExpression.RunStageRules: an explicit DataErrorValidationRule of a child is the rule in error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitDataErrorRuleOfAChildIsTheRuleInError()
    {
        var source = new Person(InvalidName);
        var rule = new DataErrorValidationRule();
        var definition = new MultiBinding { Converter = new JoinConverter(), Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        definition.Bindings.Add(new Binding(NameProperty) { Source = new Person("other"), Mode = BindingMode.TwoWay });
        var invalid = new Binding(NameProperty) { Source = source, Mode = BindingMode.TwoWay };
        invalid.ValidationRules.Add(rule);
        definition.Bindings.Add(invalid);
        var target = new TextBox();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        target.Text = $"other|{InvalidName}";

        expression.UpdateSource();

        var error = expression.BindingExpressions[1].ValidationError;
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.RuleInError).IsSameReferenceAs(rule);
        await Assert.That(error.BindingInError).IsSameReferenceAs(expression.BindingExpressions[1]);
        await Assert.That(expression.BindingExpressions[0].HasError).IsFalse();
    }

    /// <summary>Covers MultiBindingChildExpression.GetValue: the converter of a child runs when its source changes, not when another child changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildConverterDoesNotRunAgainForTheChangeOfAnotherChild()
    {
        var converter = new CountingConverter();
        var first = new Person("a");
        var second = new Person("b");
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(NameProperty) { Source = first, Converter = converter });
        definition.Bindings.Add(new Binding(NameProperty) { Source = second });
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var initial = converter.Calls;

        second.Name = "c";
        var afterOtherChild = converter.Calls;
        first.Name = "d";

        await Assert.That(initial).IsGreaterThan(0);
        await Assert.That(afterOtherChild).IsEqualTo(initial);
        await Assert.That(converter.Calls).IsEqualTo(initial + 1);
        await Assert.That(target.Text).IsEqualTo("d|c");
    }

    /// <summary>Builds an items control with an implicit group whose items are their own containers, and binds a text box of one of them to a multi-binding with a previous-data child first.</summary>
    /// <param name="ownerData">The data context of the items control and the owner of the group.</param>
    /// <param name="firstData">The data context of the first item.</param>
    /// <param name="secondData">The data context of the second item.</param>
    /// <param name="targetInFirst">Whether the text box is in the first item, which has no predecessor, otherwise in the second.</param>
    /// <returns>The group and the expression.</returns>
    private static (BindingGroup Group, MultiBindingExpression Expression) Create(Person ownerData, Person firstData, Person secondData, bool targetInFirst)
    {
        var group = new BindingGroup();
        var target = new TextBox();
        var first = new Border { DataContext = firstData };
        var second = new Border { DataContext = secondData };
        (targetInFirst ? first : second).Child = target;
        var owner = new ItemsControl { BindingGroup = group, DataContext = ownerData, ItemsSource = new object[] { first, second } };
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var definition = new MultiBinding { Converter = new JoinConverter(), Mode = BindingMode.TwoWay };
        definition.Bindings.Add(new Binding(NameProperty) { RelativeSource = RelativeSource.PreviousData, Mode = BindingMode.TwoWay });
        definition.Bindings.Add(new Binding(NameProperty) { Mode = BindingMode.TwoWay });
        var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);
        _ = Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.DataBind, new Action(static () => { }));
        owner.Measure(new(LayoutExtent, LayoutExtent));
        return (group, expression);
    }

    /// <summary>Holds a name, reports changes of it and reports a data error for one name.</summary>
    /// <param name="initial">The first name.</param>
    private sealed class Person(string initial) : INotifyPropertyChanged, IDataErrorInfo
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the name.</summary>
        public string Name
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        } = initial;

        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <inheritdoc/>
        public string this[string columnName] => columnName == nameof(Name) && Name == InvalidName ? InvalidName : string.Empty;
    }

    /// <summary>Joins two values with a bar and splits them back.</summary>
    private sealed class JoinConverter : IMultiValueConverter
    {
        /// <summary>The number of parts of a joined value.</summary>
        private const int Parts = 2;

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', Parts);
            return parts.Length == Parts ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }

    /// <summary>Counts how often it converts.</summary>
    private sealed class CountingConverter : IValueConverter
    {
        /// <summary>Gets the number of conversions to the target.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Calls++;
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }
}
