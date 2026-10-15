// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises metadata admission through real canonical and named binding entry points.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>Rejected attachment cannot read or subscribe its source, change the target or install an expression.</summary>
    /// <param name="named">Whether to use the existing named binding entry point.</param>
    /// <param name="readOnly">Whether the target is read-only rather than explicitly non-bindable.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RejectedBindingHasNoSourceOrTargetEffects(bool named, bool readOnly)
    {
        var target = new BindingTarget();
        var source = new CountedSource();
        var retained = new object();
        var property = readOnly ? BindingTarget.ReadOnlyValueProperty : BindingTarget.BlockedValueProperty;
        var name = readOnly ? nameof(BindingTarget.ReadOnlyValue) : nameof(BindingTarget.BlockedValue);
        target.SetInitialValue(property, retained);
        var binding = new Binding(nameof(CountedSource.Value)) { Source = source };
        var failure = Capture(() =>
        {
            if (named)
            {
                _ = target.SetBinding(name, binding);
                return;
            }

            _ = target.SetBinding(property, binding);
        });
        var targetUnchanged = ReferenceEquals(target.GetValue(property), retained) && target.GetBindingExpression(property) is null;
        var reads = source.Reads;
        var listeners = source.Listeners;
        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(targetUnchanged).IsTrue();
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(listeners).IsEqualTo(0);
    }

    /// <summary>An ordinary writable property still transfers real source notifications and retires the actual listener.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task AllowedBindingStillTransfersAndRetiresItsSourceListener()
    {
        var source = new CountedSource();
        var target = new BindingTarget();
        var initial = source.Value;
        var expression = target.SetBinding(BindingTarget.AllowedValueProperty, new Binding(nameof(CountedSource.Value)) { Source = source });
        var attached = ReferenceEquals(target.AllowedValue, initial) && source.Reads > 0 && source.Listeners == 1;
        var next = new object();
        source.Value = next;
        var updated = ReferenceEquals(target.AllowedValue, next);
        expression.Dispose();
        var retired = source.Listeners;
        await Assert.That(attached && updated).IsTrue();
        await Assert.That(retired).IsEqualTo(0);
    }

    /// <summary>Exposes real property identities for canonical and named entry-point resolution.</summary>
    private sealed class BindingTarget : FrameworkElement
    {
        /// <summary>The explicitly non-bindable target.</summary>
        public static readonly DependencyProperty BlockedValueProperty = DependencyProperty.Register(
            nameof(BlockedValue),
            typeof(object),
            typeof(BindingTarget),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.NotDataBindable));

        /// <summary>The writable positive-control target.</summary>
        public static readonly DependencyProperty AllowedValueProperty = DependencyProperty.Register(
            nameof(AllowedValue),
            typeof(object),
            typeof(BindingTarget),
            new FrameworkPropertyMetadata());

        /// <summary>The real public read-only target identity.</summary>
        public static readonly DependencyProperty ReadOnlyValueProperty;

        /// <summary>The genuine mutation authority used only for initial setup.</summary>
        private static readonly DependencyPropertyKey ReadOnlyValueKey = DependencyProperty.RegisterReadOnly(
            nameof(ReadOnlyValue),
            typeof(object),
            typeof(BindingTarget),
            new FrameworkPropertyMetadata());

        /// <summary>Publishes the exact identity associated with the retained authorization key.</summary>
        static BindingTarget() => ReadOnlyValueProperty = ReadOnlyValueKey.DependencyProperty;

        /// <summary>Gets the non-bindable target value.</summary>
        public object? BlockedValue => GetValue(BlockedValueProperty);

        /// <summary>Gets the writable target value.</summary>
        public object? AllowedValue => GetValue(AllowedValueProperty);

        /// <summary>Gets the read-only target value.</summary>
        public object? ReadOnlyValue => GetValue(ReadOnlyValueProperty);

        /// <summary>Initializes a literal using the actual appropriate public write API.</summary>
        /// <param name="property">The selected real property.</param>
        /// <param name="value">The literal that rejected attachment must preserve.</param>
        internal void SetInitialValue(DependencyProperty property, object value)
        {
            if (ReferenceEquals(property, ReadOnlyValueProperty))
            {
                SetValue(ReadOnlyValueKey, value);
                return;
            }

            SetValue(property, value);
        }
    }

    /// <summary>Counts real property reads and physical INPC registrations.</summary>
    private sealed class CountedSource : INotifyPropertyChanged
    {
        /// <summary>Stores only actual registered listeners.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <summary>Tracks actual registration and physical removal.</summary>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _changed += value;
                Listeners++;
            }

            remove
            {
                _changed -= value;
                Listeners--;
            }
        }

        /// <summary>Gets or sets a real observed value.</summary>
        public object Value
        {
            get
            {
                Reads++;
                return field;
            }

            set
            {
                field = value;
                _changed?.Invoke(this, new(nameof(Value)));
            }
        } = new();

        /// <summary>Gets the actual observed getter count.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the actual listener count.</summary>
        internal int Listeners { get; private set; }
    }
}
