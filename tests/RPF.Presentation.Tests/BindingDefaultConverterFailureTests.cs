// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks failure and reverse conversion during default converter preparation.</summary>
[NotInParallel]
public sealed class BindingDefaultConverterFailureTests
{
    /// <summary>Records converter setup and source access.</summary>
    private static readonly List<string> Trace = [];

    /// <summary>A failed capability query retains the visual expression without retrying setup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedSetupRetainsExpressionAndDoesNotRetry()
    {
        Trace.Clear();
        var source = new FailureSource();
        var target = new FailureTarget();
        var failure = await Assert.That(() => target.SetBinding(FailureTarget.ValueProperty, new Binding(nameof(FailureSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        })).Throws<SecurityException>();

        await Assert.That(failure!.Message).IsEqualTo("capability");
        await Assert.That(string.Join(",", Trace)).IsEqualTo("can-to");
        var expression = BindingOperations.GetBindingExpression(target, FailureTarget.ValueProperty)!;
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.ReadLocalValue(FailureTarget.ValueProperty)).IsSameReferenceAs(expression);
        await Assert.That(target.Value.Text).IsEqualTo("default");

        Trace.Clear();
        source.Notify();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        target.InvalidateProperty(FailureTarget.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo("default");

        Trace.Clear();
        expression.UpdateTarget();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        target.SetCurrentValue(FailureTarget.ValueProperty, new FailureTargetValue("edited"));
        expression.UpdateSource();
        await Assert.That(source.Writes).IsEqualTo(0);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateSourceError);
    }

    /// <summary>A source converter that supports both directions writes the converted target value back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWaySourceConverterConvertsBack()
    {
        Trace.Clear();
        var source = new TwoWaySource();
        var target = new TwoWayTarget();
        using var expression = target.SetBinding(TwoWayTarget.ValueProperty, new Binding(nameof(TwoWaySource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(target.Value?.Text).IsEqualTo("forward:initial");
        target.SetCurrentValue(TwoWayTarget.ValueProperty, new TwoWayTargetValue("edited"));
        expression.UpdateSource();
        await Assert.That(source.Value.Text).IsEqualTo("reverse:edited");
        await Assert.That(source.Writes).IsEqualTo(1);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A source value with a failing capability query.</summary>
    [TypeConverter(typeof(FailingConverter))]
    public sealed class FailureValue
    {
        /// <summary>Gets the value marker.</summary>
        public string Text => "source";
    }

    /// <summary>Throws while the binding selects its default converter.</summary>
    public sealed class FailingConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            Trace.Add("can-to");
            throw new SecurityException("capability");
        }
    }

    /// <summary>A value for the failed binding's target.</summary>
    /// <param name="text">The value marker.</param>
    public sealed class FailureTargetValue(string text)
    {
        /// <summary>Gets the value marker.</summary>
        public string Text { get; } = text;
    }

    /// <summary>A source value with a converter supporting both directions.</summary>
    /// <param name="text">The value marker.</param>
    [TypeConverter(typeof(TwoWayConverter))]
    public sealed class TwoWayValue(string text)
    {
        /// <summary>Gets the value marker.</summary>
        public string Text { get; } = text;
    }

    /// <summary>A target value for the two-way converter.</summary>
    /// <param name="text">The value marker.</param>
    public sealed class TwoWayTargetValue(string text)
    {
        /// <summary>Gets the value marker.</summary>
        public string Text { get; } = text;
    }

    /// <summary>Converts the source value to and from the target type.</summary>
    public sealed class TwoWayConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(TwoWayTargetValue);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(TwoWayTargetValue);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            new TwoWayTargetValue($"forward:{((TwoWayValue)value!).Text}");

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            new TwoWayValue($"reverse:{((TwoWayTargetValue)value).Text}");
    }

    /// <summary>A notifying source with observable reads and writes.</summary>
    private sealed class FailureSource : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value.</summary>
        public FailureValue Value
        {
            get
            {
                Trace.Add("get");
                return field;
            }

            set
            {
                field = value;
                Writes++;
            }
        } = new();

        /// <summary>Gets the number of source writes.</summary>
        internal int Writes { get; private set; }

        /// <summary>Raises a property notification.</summary>
        internal void Notify() => PropertyChanged?.Invoke(this, new(nameof(Value)));
    }

    /// <summary>A visual target with a non-null metadata default.</summary>
    private sealed class FailureTarget : FrameworkElement
    {
        /// <summary>Identifies the value property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(FailureTargetValue),
            typeof(FailureTarget),
            new(new FailureTargetValue("default")));

        /// <summary>Gets the current value.</summary>
        public FailureTargetValue Value => (FailureTargetValue)GetValue(ValueProperty);
    }

    /// <summary>A writable source for two-way conversion.</summary>
    private sealed class TwoWaySource
    {
        /// <summary>Gets or sets the source value.</summary>
        public TwoWayValue Value
        {
            get;
            set
            {
                field = value;
                Writes++;
            }
        } = new("initial");

        /// <summary>Gets the number of writes.</summary>
        internal int Writes { get; private set; }
    }

    /// <summary>A visual target for two-way conversion.</summary>
    private sealed class TwoWayTarget : FrameworkElement
    {
        /// <summary>Identifies the value property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(TwoWayTargetValue), typeof(TwoWayTarget));

        /// <summary>Gets the current value.</summary>
        public TwoWayTargetValue? Value => (TwoWayTargetValue?)GetValue(ValueProperty);
    }
}
