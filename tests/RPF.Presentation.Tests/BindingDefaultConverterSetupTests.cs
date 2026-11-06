// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks when a binding prepares and reuses its default converter.</summary>
[NotInParallel]
public sealed class BindingDefaultConverterSetupTests
{
    /// <summary>Records converter and getter calls.</summary>
    private static readonly List<string> Trace = [];

    /// <summary>The target converter is selected before reading the property and reused on change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetConverterIsPreparedBeforeGetterAndReused()
    {
        Trace.Clear();
        var source = new Source();
        var target = new Target();

        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("source-to,source-from,target-to,target-from,get,convert:first");
        await Assert.That(target.Value?.Text).IsEqualTo("first");

        Trace.Clear();
        source.Change("second");

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:second");
        await Assert.That(target.Value?.Text).IsEqualTo("second");
    }

    /// <summary>A critical first getter failure leaves the converter prepared for a later read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalGetterFailureRetainsPreparedConverter()
    {
        Trace.Clear();
        var source = new FailingSource();
        var target = new FailingTarget();

        await Assert.That(() => target.SetBinding(FailingTarget.ValueProperty, new Binding(nameof(FailingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        })).Throws<TargetInvocationException>();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("failure-to,failure-from,get-failure");
        var expression = BindingOperations.GetBindingExpression(target, FailingTarget.ValueProperty)!;
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);

        Trace.Clear();
        source.Recover();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get-failure,convert-failure");
        await Assert.That(target.Value).IsNull();
        target.InvalidateProperty(FailingTarget.ValueProperty);
        await Assert.That(target.Value?.Text).IsEqualTo("recovered");
    }

    /// <summary>A source value whose converter cannot perform either direction.</summary>
    [TypeConverter(typeof(SourceValueConverter))]
    public sealed class SourceValue
    {
        /// <summary>Initializes a new instance of the <see cref="SourceValue"/> class.</summary>
        /// <param name="text">The value marker.</param>
        public SourceValue(string text) => Text = text;

        /// <summary>Gets the value marker.</summary>
        public string Text { get; }
    }

    /// <summary>Records the source converter capability queries.</summary>
    public sealed class SourceValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            Trace.Add("source-to");
            return false;
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            Trace.Add("source-from");
            return false;
        }
    }

    /// <summary>A target value with a converter for the source value.</summary>
    [TypeConverter(typeof(TargetValueConverter))]
    public sealed class TargetValue
    {
        /// <summary>Initializes a new instance of the <see cref="TargetValue"/> class.</summary>
        /// <param name="text">The value marker.</param>
        public TargetValue(string text) => Text = text;

        /// <summary>Gets the value marker.</summary>
        public string Text { get; }
    }

    /// <summary>Records selection and conversion using the target converter.</summary>
    public sealed class TargetValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            Trace.Add("target-to");
            return destinationType == typeof(SourceValue);
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            Trace.Add("target-from");
            return sourceType == typeof(SourceValue);
        }

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var source = (SourceValue)value;
            Trace.Add($"convert:{source.Text}");
            return new TargetValue(source.Text);
        }
    }

    /// <summary>A source value with an observable default converter.</summary>
    [TypeConverter(typeof(FailureValueConverter))]
    public sealed class FailureValue
    {
        /// <summary>Gets a marker for the successful value.</summary>
        public string Text => "source";
    }

    /// <summary>Provides the converted value for the failure-path target.</summary>
    public sealed class RecoveredValue
    {
        /// <summary>Gets the recovered marker.</summary>
        public string Text => "recovered";
    }

    /// <summary>Records default converter selection and conversion.</summary>
    public sealed class FailureValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            Trace.Add("failure-to");
            return destinationType == typeof(RecoveredValue);
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            Trace.Add("failure-from");
            return sourceType == typeof(RecoveredValue);
        }

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            Trace.Add("convert-failure");
            return new RecoveredValue();
        }
    }

    /// <summary>Exposes a notifying source property and records each read.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>The current source value.</summary>
        private SourceValue _value = new("first");

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the value being bound.</summary>
        public SourceValue Value
        {
            get
            {
                Trace.Add("get");
                return _value;
            }
        }

        /// <summary>Changes the value and raises the matching notification.</summary>
        /// <param name="text">The new marker.</param>
        public void Change(string text)
        {
            _value = new(text);
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Exposes a typed dependency property for the binding target.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the value property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(TargetValue), typeof(Target));

        /// <summary>Gets the bound value.</summary>
        public TargetValue? Value => (TargetValue?)GetValue(ValueProperty);
    }

    /// <summary>Fails the first property read, then notifies a successful read.</summary>
    private sealed class FailingSource : INotifyPropertyChanged
    {
        /// <summary>Whether the getter should fail.</summary>
        private bool _throws = true;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the value or fails while the source is unavailable.</summary>
        public FailureValue Value
        {
            get
            {
                Trace.Add("get-failure");
                return _throws ? throw new SecurityException("getter") : new();
            }
        }

        /// <summary>Allows successful reads and raises a property notification.</summary>
        public void Recover()
        {
            _throws = false;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Provides the failure-path target property.</summary>
    private sealed class FailingTarget : FrameworkElement
    {
        /// <summary>Identifies the value property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(RecoveredValue), typeof(FailingTarget));

        /// <summary>Gets the bound value.</summary>
        public RecoveredValue? Value => (RecoveredValue?)GetValue(ValueProperty);
    }
}
