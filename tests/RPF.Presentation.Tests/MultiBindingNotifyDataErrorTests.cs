// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the children of a multi-binding observe the INotifyDataErrorInfo errors of their sources as the children of WPF do.</summary>
public sealed class MultiBindingNotifyDataErrorTests
{
    /// <summary>The error reported for the last name.</summary>
    private const string LastNameError = "last name is wrong";

    /// <summary>The error reported for the first name.</summary>
    private const string FirstNameError = "first name is wrong";

    /// <summary>The error reported for the whole entity.</summary>
    private const string EntityError = "entity is wrong";

    /// <summary>The number of children, each of which subscribes on its own.</summary>
    private const int ChildCount = 2;

    /// <summary>Covers the child expression: an error of a child source appears on the target and disappears when it is cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ErrorOfAChildSourceAppearsAndClears()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, CreateDefinition(source));

        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);
        var errors = Validation.GetErrors(target);
        var count = errors.Count;
        var error = errors[0];
        var hasError = Validation.GetHasError(target);
        var childHasError = expression.BindingExpressions[1].HasValidationError;
        source.SetErrors(nameof(PersonErrors.LastName));

        await Assert.That(count).IsEqualTo(1);
        await Assert.That(error.ErrorContent).IsEqualTo(LastNameError);
        await Assert.That(error.RuleInError).IsTypeOf<NotifyDataErrorValidationRule>();
        await Assert.That(error.BindingInError).IsSameReferenceAs(expression.BindingExpressions[1]);
        await Assert.That(hasError).IsTrue();
        await Assert.That(childHasError).IsTrue();
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(expression.BindingExpressions[1].HasValidationError).IsFalse();
    }

    /// <summary>Covers the child expression: errors that exist before the binding is created are read with the first transfer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ErrorsThatExistBeforeTheBindingAreRead()
    {
        var source = new PersonErrors();
        source.SetErrors(nameof(PersonErrors.FirstName), FirstNameError);
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateDefinition(source));

        var errors = Validation.GetErrors(target);

        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0].ErrorContent).IsEqualTo(FirstNameError);
        await Assert.That(errors[0].BindingInError).IsSameReferenceAs(((MultiBindingExpression)expression).BindingExpressions[0]);
    }

    /// <summary>Covers the child expression: the errors of two children are kept apart and cleared independently.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ErrorsOfEachChildAreKeptApart()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateDefinition(source));

        source.SetErrors(nameof(PersonErrors.FirstName), FirstNameError);
        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);
        var both = Validation.GetErrors(target).Count;
        source.SetErrors(nameof(PersonErrors.FirstName));
        var remaining = Validation.GetErrors(target);

        await Assert.That(both).IsEqualTo(ChildCount);
        await Assert.That(remaining.Count).IsEqualTo(1);
        await Assert.That(remaining[0].ErrorContent).IsEqualTo(LastNameError);
    }

    /// <summary>Covers the child expression: an error reported for the whole value of the source is read together with the property error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ErrorsOfTheValueAreIncluded()
    {
        var holder = new ValueHolder();
        var target = new TextBlock();
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(nameof(ValueHolder.Value)) { Source = holder });
        definition.Bindings.Add(new Binding(nameof(ValueHolder.Name)) { Source = holder });
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);

        holder.Value.SetErrors(string.Empty, EntityError);

        await Assert.That(Validation.GetErrors(target).Count).IsEqualTo(1);
        await Assert.That(Validation.GetErrors(target)[0].ErrorContent).IsEqualTo(EntityError);
        await Assert.That(holder.Value.SubscriberCount).IsEqualTo(1);
    }

    /// <summary>Covers the multi-binding switch: turning ValidatesOnNotifyDataErrors off keeps the children from subscribing and from reporting.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingSwitchSilencesTheChildren()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        var definition = CreateDefinition(source);
        definition.ValidatesOnNotifyDataErrors = false;
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);

        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);

        await Assert.That(source.SubscriberCount).IsEqualTo(0);
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Covers the multi-binding switch: an explicit NotifyDataErrorValidationRule of the multi-binding does not override a disabled switch, as for a single binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitNotifyRuleOfTheMultiBindingDoesNotOverrideTheSwitch()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        var definition = CreateDefinition(source);
        definition.ValidatesOnNotifyDataErrors = false;
        definition.ValidationRules.Add(new NotifyDataErrorValidationRule());
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);

        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);

        await Assert.That(source.SubscriberCount).IsEqualTo(0);
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Covers the child expression: a child that turns its own switch off is silent while the other child still reports.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildSwitchSilencesOnlyThatChild()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        var definition = CreateDefinition(source);
        ((Binding)definition.Bindings[1]).ValidatesOnNotifyDataErrors = false;
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);

        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);
        var silent = Validation.GetErrors(target).Count;
        source.SetErrors(nameof(PersonErrors.FirstName), FirstNameError);

        await Assert.That(silent).IsEqualTo(0);
        await Assert.That(Validation.GetErrors(target).Count).IsEqualTo(1);
        await Assert.That(Validation.GetErrors(target)[0].ErrorContent).IsEqualTo(FirstNameError);
    }

    /// <summary>Covers the child expression: a notification raised on another thread is applied on the dispatcher of the target, once for a burst.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ForeignThreadNotificationIsAppliedOnTheTargetDispatcher()
    {
        const int burst = 16;
        var source = new PersonErrors();
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateDefinition(source));
        source.SetErrorsSilently(nameof(PersonErrors.LastName), LastNameError);

        var thread = new Thread(() =>
        {
            for (var index = 0; index < burst; index++)
            {
                source.RaiseErrorsChanged(nameof(PersonErrors.LastName));
            }
        });
        thread.Start();
        thread.Join();
        var before = Validation.GetErrors(target).Count;
        target.Dispatcher.Pump();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(Validation.GetErrors(target).Count).IsEqualTo(1);
    }

    /// <summary>Covers the child expression: the subscription follows a change of the data context and the old source is released.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubscriptionFollowsTheDataContext()
    {
        var first = new PersonErrors();
        var second = new PersonErrors();
        var target = new TextBlock { DataContext = first };
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(nameof(PersonErrors.FirstName)));
        definition.Bindings.Add(new Binding(nameof(PersonErrors.LastName)));
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        first.SetErrors(nameof(PersonErrors.LastName), LastNameError);
        var firstCount = Validation.GetErrors(target).Count;

        target.DataContext = second;
        var afterSwitch = Validation.GetErrors(target).Count;
        second.SetErrors(nameof(PersonErrors.FirstName), FirstNameError);

        await Assert.That(firstCount).IsEqualTo(1);
        await Assert.That(afterSwitch).IsEqualTo(0);
        await Assert.That(first.SubscriberCount).IsEqualTo(0);
        await Assert.That(second.SubscriberCount).IsEqualTo(ChildCount);
        await Assert.That(Validation.GetErrors(target).Count).IsEqualTo(1);
    }

    /// <summary>Covers the child expression: clearing the binding releases the subscriptions and removes the errors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClearingTheBindingReleasesTheSubscriptions()
    {
        var source = new PersonErrors();
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, CreateDefinition(source));
        source.SetErrors(nameof(PersonErrors.LastName), LastNameError);
        var subscribed = source.SubscriberCount;

        BindingOperations.ClearBinding(target, TextBlock.TextProperty);

        await Assert.That(subscribed).IsEqualTo(ChildCount);
        await Assert.That(source.SubscriberCount).IsEqualTo(0);
        await Assert.That(Validation.GetErrors(target)).IsEmpty();
    }

    /// <summary>Creates a multi-binding over both names of the source.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(PersonErrors source)
    {
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(nameof(PersonErrors.FirstName)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(PersonErrors.LastName)) { Source = source });
        return definition;
    }

    /// <summary>Joins the values with a space.</summary>
    private sealed class JoinConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]} {values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => [value];
    }

    /// <summary>Holds a notifying value and a name.</summary>
    private sealed class ValueHolder
    {
        /// <summary>Gets the value that reports its own errors.</summary>
        public PersonErrors Value { get; } = new();

        /// <summary>Gets the name.</summary>
        public string Name { get; } = "name";
    }

    /// <summary>A source whose properties report errors through INotifyDataErrorInfo.</summary>
    private sealed class PersonErrors : INotifyPropertyChanged, INotifyDataErrorInfo
    {
        /// <summary>The errors by property name.</summary>
        private readonly Dictionary<string, string[]> _errors = [];

        /// <summary>The explicitly managed handlers.</summary>
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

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
            }
        }

        /// <summary>Gets the first name.</summary>
        public string FirstName => "Ada";

        /// <summary>Gets the last name.</summary>
        public string LastName => "Lovelace";

        /// <inheritdoc/>
        public bool HasErrors => _errors.Count != 0;

        /// <summary>Gets the number of active subscriptions.</summary>
        internal int SubscriberCount { get; private set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName) =>
            _errors.TryGetValue(propertyName ?? string.Empty, out var errors) ? errors : Array.Empty<string>();

        /// <summary>Replaces the errors of one property and raises the notification.</summary>
        /// <param name="propertyName">The property, or empty for the entity.</param>
        /// <param name="errors">The complete current errors of the property.</param>
        internal void SetErrors(string propertyName, params string[] errors)
        {
            SetErrorsSilently(propertyName, errors);
            RaiseErrorsChanged(propertyName);
        }

        /// <summary>Replaces the errors of one property without a notification.</summary>
        /// <param name="propertyName">The property, or empty for the entity.</param>
        /// <param name="errors">The complete current errors of the property.</param>
        internal void SetErrorsSilently(string propertyName, params string[] errors)
        {
            if (errors.Length == 0)
            {
                _ = _errors.Remove(propertyName);
            }
            else
            {
                _errors[propertyName] = errors;
            }
        }

        /// <summary>Raises the notification for one property.</summary>
        /// <param name="propertyName">The property, or empty for the entity.</param>
        internal void RaiseErrorsChanged(string propertyName) => _errorsChanged?.Invoke(this, new(propertyName));
    }
}
