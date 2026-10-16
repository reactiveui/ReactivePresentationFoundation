// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Supplies real producers and finite physical-owner controls for nonvisual live bindings.</summary>
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>Defines the InitialValue test control.</summary>
    private const int InitialValue = 7;

    /// <summary>Defines the ChangedValue test control.</summary>
    private const int ChangedValue = 19;

    /// <summary>Defines the NewOwnerValue test control.</summary>
    private const int NewOwnerValue = 23;

    /// <summary>Defines the LaterValue test control.</summary>
    private const int LaterValue = 29;

    /// <summary>Defines the WorkerSeconds test control.</summary>
    private const int WorkerSeconds = 10;

    /// <summary>Defines the CollectionRounds test control.</summary>
    private const int CollectionRounds = 3;

    /// <summary>The exact pair of accepted source refreshes.</summary>
    private const int TwoTransfers = 2;

    /// <summary>The existing maximum source-transfer drain.</summary>
    private const int TransferLimit = 32;

    /// <summary>The provisional uncoerced raw value.</summary>
    private const int ProvisionalValue = 5;

    /// <summary>The once-coerced provisional result.</summary>
    private const int PendingValue = 6;

    /// <summary>The once-coerced changed source result.</summary>
    private const int AcceptedProjection = 20;

    /// <summary>Runs the ValueProperty test operation.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "NonvisualOneWayValue",
        typeof(int),
        typeof(NonvisualOneWayBindingTests),
        new(0));

    /// <summary>Runs the Define test operation.</summary>
    /// <param name="source">The source test input.</param>
    /// <param name="path">The path test input.</param>
    /// <param name="converter">The converter test input.</param>
    /// <returns>The observed test result.</returns>
    private static Binding Define(object source, string path = nameof(NotificationSource.Number), IValueConverter? converter = null) =>
        new(path) { Source = source, Mode = BindingMode.OneWay, Converter = converter };

    /// <summary>Runs the Target test operation.</summary>
    /// <param name="content">The content test input.</param>
    /// <returns>The observed test result.</returns>
    private static DependencyObject Target(bool content) => content ? new FrameworkContentElement() : new DependencyObject();

    /// <summary>Runs the Capture test operation.</summary>
    /// <param name="operation">The operation test input.</param>
    /// <returns>The observed test result.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Supplies the NotificationSource ownership test fixture.</summary>
    private sealed class NotificationSource : INotifyPropertyChanged
    {
        /// <summary>Stores the _changed test state.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _changed += value;
                var callback = Adding;
                Adding = null;
                callback?.Invoke();
            }

            remove
            {
                Removes++;
                RemoveThread = Environment.CurrentManagedThreadId;
                _changed -= value;
                var callback = Removing;
                Removing = null;
                callback?.Invoke();
            }
        }

        /// <summary>Gets or sets the Number test state.</summary>
        public int Number
        {
            get
            {
                Reads++;
                ReadThread = Environment.CurrentManagedThreadId;
                var callback = Reading;
                Reading = null;
                callback?.Invoke();
                return field;
            }

            set
            {
                field = value;
                Raise();
            }
        } = InitialValue;

        /// <summary>Gets or sets the Child test state.</summary>
        public NotificationSource? Child
        {
            get;
            set
            {
                field = value;
                Raise(nameof(Child));
            }
        }

        /// <summary>Gets or sets the Text test state.</summary>
        public string Text
        {
            get;
            set
            {
                field = value;
                Raise(nameof(Text));
            }
        } = string.Empty;

        /// <summary>Gets the Adds test state.</summary>
        internal int Adds { get; private set; }

        /// <summary>Gets the Removes test state.</summary>
        internal int Removes { get; private set; }

        /// <summary>Gets the Reads test state.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the ReadThread test state.</summary>
        internal int ReadThread { get; private set; }

        /// <summary>Gets the RemoveThread test state.</summary>
        internal int RemoveThread { get; private set; }

        /// <summary>Gets the Subscribers test operation.</summary>
        internal int Subscribers => _changed?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the Adding test state.</summary>
        internal Action? Adding { get; set; }

        /// <summary>Gets or sets the Removing test state.</summary>
        internal Action? Removing { get; set; }

        /// <summary>Gets or sets the Reading test state.</summary>
        internal Action? Reading { get; set; }

        /// <summary>Runs the Raise test operation.</summary>
        /// <param name="name">The name test input.</param>
        internal void Raise(string? name = nameof(Number)) => _changed?.Invoke(this, new(name));

        /// <summary>Runs the CaptureHandlers test operation.</summary>
        /// <returns>The observed test result.</returns>
        internal PropertyChangedEventHandler? CaptureHandlers() => _changed;
    }

    /// <summary>Supplies the NumberSource ownership test fixture.</summary>
    private sealed class NumberSource : DependencyObject
    {
        /// <summary>Runs the NumberProperty test operation.</summary>
        public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
            nameof(Number),
            typeof(int),
            typeof(NumberSource),
            new(InitialValue));

        /// <summary>Gets or sets the Number test operation.</summary>
        public int Number { get => (int)GetValue(NumberProperty); set => SetValue(NumberProperty, value); }

        /// <summary>Gets or sets the Subscribing test state.</summary>
        internal Action? Subscribing { get; set; }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            var callback = Subscribing;
            Subscribing = null;
            callback?.Invoke();
        }
    }

    /// <summary>Supplies the FrozenSource ownership test fixture.</summary>
    private sealed class FrozenSource : Freezable
    {
        /// <summary>Runs the NumberProperty test operation.</summary>
        public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
            nameof(Number),
            typeof(int),
            typeof(FrozenSource),
            new(InitialValue));

        /// <summary>Gets or sets the Number test operation.</summary>
        public int Number { get => (int)GetValue(NumberProperty); set => SetValue(NumberProperty, value); }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FrozenSource();
    }

    /// <summary>Supplies the CallbackConverter ownership test fixture.</summary>
    private sealed class CallbackConverter : IValueConverter
    {
        /// <summary>Gets or sets the Converting test state.</summary>
        internal Func<object?, object?>? Converting { get; set; }

        /// <summary>Gets the Calls test state.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            Calls++;
            return Converting is { } converting ? converting(value) : value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            throw new InvalidOperationException("A OneWay binding must never write its source.");
    }

    /// <summary>Supplies the ProjectionTarget ownership test fixture.</summary>
    private sealed class ProjectionTarget : DependencyObject
    {
        /// <summary>Runs the NumberProperty test operation.</summary>
        public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
            "ProjectedNumber",
            typeof(int),
            typeof(ProjectionTarget),
            new(0, null, static (owner, value) =>
            {
                var target = (ProjectionTarget)owner;
                target.Inputs.Add(value);
                return (int)value + 1;
            }));

        /// <summary>Gets the Inputs test state.</summary>
        internal List<object?> Inputs { get; } = [];
    }
}
