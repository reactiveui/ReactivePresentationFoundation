// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the WPF release path that treats an unset current proposal as a local clear.</summary>
[NotInParallel]
public sealed class DependencyPropertyRecoveryPublicationParityUnsetCurrentTests
{
    /// <summary>The default property value.</summary>
    private const string DefaultValue = "default";

    /// <summary>The initially assigned value.</summary>
    private const string LocalValue = "local";

    /// <summary>The value proposed before the clear.</summary>
    private const string CurrentValue = "current";

    /// <summary>The binding source's replacement value.</summary>
    private const string UpdatedValue = "updated";

    /// <summary>The deadline for the foreign-thread attempt.</summary>
    private const int JoinSeconds = 5;

    /// <summary>An unset proposal clears the local/current value without invoking the value validator.</summary>
    /// <param name="objectProperty">Whether the property type accepts arbitrary objects.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsetClearsLocalAndCurrentBeforeValueValidation(bool objectProperty)
    {
        var property = objectProperty ? Owner.ObjectProperty : Owner.TextProperty;
        var owner = new Owner();
        owner.SetValue(property, LocalValue);
        owner.SetCurrentValue(property, CurrentValue);
        Owner.ValidationCalls = 0;
        owner.Changes.Clear();

        owner.SetCurrentValue(property, DependencyProperty.UnsetValue);
        var validationCalls = Owner.ValidationCalls;
        var effective = owner.GetValue(property);
        var local = owner.ReadLocalValue(property);
        var changed = string.Join(",", owner.Changes);

        await Assert.That(validationCalls).IsEqualTo(0);
        await Assert.That(effective).IsEqualTo(DefaultValue);
        await Assert.That(ReferenceEquals(local, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(changed).IsEqualTo(DefaultValue);
    }

    /// <summary>A clear removes a one-way binding and later source changes cannot restore its value.</summary>
    /// <param name="frameworkOwner">Whether the binding belongs to a framework element.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsetDetachesBindingInsteadOfRetainingCurrentExpression(bool frameworkOwner)
    {
        DependencyObject owner = frameworkOwner ? new FrameworkElement() : new Owner();
        var model = new Source();
        _ = BindingOperations.SetBinding(owner, Owner.BindingProperty, new Binding(nameof(Source.Value)) { Source = model, Mode = BindingMode.OneWay });
        owner.SetCurrentValue(Owner.BindingProperty, CurrentValue);
        Owner.ValidationCalls = 0;
        owner.SetCurrentValue(Owner.BindingProperty, DependencyProperty.UnsetValue);
        var validationCalls = Owner.ValidationCalls;
        var detached = BindingOperations.GetBindingExpression(owner, Owner.BindingProperty) is null;
        var local = owner.ReadLocalValue(Owner.BindingProperty);
        model.Value = UpdatedValue;
        var effective = owner.GetValue(Owner.BindingProperty);

        await Assert.That(validationCalls).IsEqualTo(0);
        await Assert.That(detached).IsTrue();
        await Assert.That(ReferenceEquals(local, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(effective).IsEqualTo(DefaultValue);
    }

    /// <summary>Read-only and frozen owners reject the sentinel without altering their values.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task UnsetStillRespectsReadOnlyAndFrozenGuards()
    {
        var owner = new Owner();
        owner.SetReadOnly(LocalValue);
        var frozen = new FrozenOwner();
        frozen.SetValue(FrozenOwner.ValueProperty, LocalValue);
        frozen.Freeze();
        var readOnlyFailure = CaptureFailure(() => owner.SetCurrentValue(Owner.ReadOnlyProperty, DependencyProperty.UnsetValue));
        var frozenFailure = CaptureFailure(() => frozen.SetCurrentValue(FrozenOwner.ValueProperty, DependencyProperty.UnsetValue));
        var readOnlyValue = owner.GetValue(Owner.ReadOnlyProperty);
        var frozenValue = frozen.GetValue(FrozenOwner.ValueProperty);

        await Assert.That(readOnlyFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(frozenFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(readOnlyValue).IsEqualTo(LocalValue);
        await Assert.That(frozenValue).IsEqualTo(LocalValue);
    }

    /// <summary>The owner-thread check precedes argument and read-only property checks.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ForeignThreadCannotClearOrValidateProperty()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, LocalValue);
        Exception? writeFailure = null;
        Exception? nullPropertyFailure = null;
        var thread = new Thread(() =>
        {
            writeFailure = CaptureFailure(() => owner.SetCurrentValue(Owner.TextProperty, DependencyProperty.UnsetValue));
            nullPropertyFailure = CaptureFailure(() => owner.SetCurrentValue(null!, DependencyProperty.UnsetValue));
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));
        var local = owner.ReadLocalValue(Owner.TextProperty);

        await Assert.That(joined).IsTrue();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(nullPropertyFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(local).IsEqualTo(LocalValue);
    }

    /// <summary>Captures the original exception for later assertion.</summary>
    /// <param name="action">The synchronous operation.</param>
    /// <returns>The exception, if one was raised.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Supplies validated properties and records effective-value changes.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies a string-typed local value.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "RecoveryUnsetText",
            typeof(string),
            typeof(Owner),
            new(DefaultValue, Changed),
            Validate);

        /// <summary>Identifies an object-typed local value.</summary>
        internal static readonly DependencyProperty ObjectProperty = DependencyProperty.Register(
            "RecoveryUnsetObject",
            typeof(object),
            typeof(Owner),
            new(DefaultValue, Changed),
            Validate);

        /// <summary>Identifies a property whose binding can also target a framework element.</summary>
        internal static readonly DependencyProperty BindingProperty = DependencyProperty.RegisterAttached(
            "RecoveryUnsetBinding",
            typeof(string),
            typeof(Owner),
            new(DefaultValue),
            Validate);

        /// <summary>Identifies the read-only control property.</summary>
        internal static readonly DependencyProperty ReadOnlyProperty;

        /// <summary>Authorizes writes to the read-only control property.</summary>
        private static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly(
            "RecoveryUnsetReadOnly",
            typeof(string),
            typeof(Owner),
            new(DefaultValue));

        /// <summary>Publishes the registered read-only property.</summary>
        static Owner() => ReadOnlyProperty = ReadOnlyKey.DependencyProperty;

        /// <summary>Gets or sets the number of value-validation calls.</summary>
        internal static int ValidationCalls { get; set; }

        /// <summary>Gets the effective property changes.</summary>
        internal List<object?> Changes { get; } = [];

        /// <summary>Sets the read-only control using its authorized key.</summary>
        /// <param name="value">The local value.</param>
        internal void SetReadOnly(string value) => SetValue(ReadOnlyKey, value);

        /// <summary>Counts validation independently of type validation.</summary>
        /// <param name="value">The validated value.</param>
        /// <returns>Whether the supplied ordinary value is accepted.</returns>
        private static bool Validate(object value)
        {
            ValidationCalls++;
            return value is string;
        }

        /// <summary>Records the resulting value after a property change.</summary>
        /// <param name="owner">The property owner.</param>
        /// <param name="args">The value change.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args) =>
            ((Owner)owner).Changes.Add(args.NewValue);
    }

    /// <summary>Provides a freezable owner to check the sealed mutation guard.</summary>
    private sealed class FrozenOwner : Freezable
    {
        /// <summary>Identifies the value frozen with this owner.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "RecoveryUnsetFrozen",
            typeof(string),
            typeof(FrozenOwner),
            new(DefaultValue));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FrozenOwner();
    }

    /// <summary>Provides mutable source values for the one-way binding.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the observable source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = LocalValue;
    }
}
