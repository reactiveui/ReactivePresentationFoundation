// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's default converter for an object-declared source property.</summary>
[NotInParallel]
public sealed class BindingObjectSourceDefaultConverterTests
{
    /// <summary>The first input marker.</summary>
    private const string First = "first";

    /// <summary>The second input marker.</summary>
    private const string Second = "second";

    /// <summary>The converted input marker.</summary>
    private const string Converted = "converted";

    /// <summary>The fallback for formatting failures.</summary>
    private const string FormatFallback = "format fallback";

    /// <summary>The reverse conversion failure message.</summary>
    private const string ReverseFailure = "reverse conversion";

    /// <summary>The initial input marker.</summary>
    private const string Initial = "initial";

    /// <summary>Records source reads and converter calls.</summary>
    private static readonly List<string> Trace = [];

    /// <summary>The target converter is called after the getter without capability queries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertsAfterReadingWithoutCapabilityQueries()
    {
        Trace.Clear();
        var source = new Source(new Input(First));
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:first");
        await Assert.That(target.Value?.Text).IsEqualTo(First);

        Trace.Clear();
        source.Change(new Input(Second));
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:second");
        await Assert.That(target.Value?.Text).IsEqualTo(Second);
    }

    /// <summary>Null and already assignable values pass through without invoking the converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndAssignableValuesPassThrough()
    {
        Trace.Clear();
        var source = new Source(null);
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get");
        await Assert.That(target.Value).IsNull();

        var value = new TargetValue("already target");
        Trace.Clear();
        source.Change(value);
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get");
        await Assert.That(target.Value).IsSameReferenceAs(value);

        Trace.Clear();
        source.Change(new Input(Converted));
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:converted");
        await Assert.That(target.Value?.Text).IsEqualTo(Converted);
    }

    /// <summary>A two-way transfer writes the target object itself to the object source property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertBackPassesTargetValueToObjectSource()
    {
        Trace.Clear();
        var source = new Source(new Input(Initial));
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:initial");
        var edited = new TargetValue("edited");
        Trace.Clear();
        target.SetCurrentValue(Target.ValueProperty, edited);
        expression.UpdateSource();

        await Assert.That(source.Current).IsSameReferenceAs(edited);
        await Assert.That(Trace.Exists(static entry => entry.StartsWith("can-", StringComparison.Ordinal) || entry.StartsWith("convert", StringComparison.Ordinal))).IsFalse();
    }

    /// <summary>An object target passes values forward and uses the source converter only when necessary on writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectTargetUsesSourceConverterOnlyForIncompatibleWrites()
    {
        Trace.Clear();
        var initial = new TargetValue(Initial);
        var source = new TypedSource(initial);
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding(nameof(TypedSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get");
        await Assert.That(target.Value).IsSameReferenceAs(initial);

        Trace.Clear();
        target.SetCurrentValue(ObjectTarget.ValueProperty, new Input(Converted));
        expression.UpdateSource();
        await Assert.That(ConverterTrace()).IsEqualTo("convert:converted");
        await Assert.That(source.Current?.Text).IsEqualTo(Converted);

        var assignable = new TargetValue("assignable");
        Trace.Clear();
        target.SetCurrentValue(ObjectTarget.ValueProperty, assignable);
        expression.UpdateSource();
        await Assert.That(ConverterTrace()).IsEqualTo(string.Empty);
        await Assert.That(source.Current).IsSameReferenceAs(assignable);

        Trace.Clear();
        target.SetCurrentValue(ObjectTarget.ValueProperty, null);
        expression.UpdateSource();
        await Assert.That(ConverterTrace()).IsEqualTo(string.Empty);
        await Assert.That(source.Current).IsNull();
    }

    /// <summary>A conversion failure uses the fallback and a subsequent value can be converted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionFailureRecoversOnNextSourceValue()
    {
        Trace.Clear();
        var fallback = new TargetValue("fallback");
        var source = new Source(new Input("failure"));
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            FallbackValue = fallback,
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:failure");
        await Assert.That(target.Value).IsSameReferenceAs(fallback);
        Trace.Clear();
        source.Change(new Input("recovered"));
        await Assert.That(string.Join(",", Trace)).IsEqualTo("get,convert:recovered");
        await Assert.That(target.Value?.Text).IsEqualTo("recovered");
    }

    /// <summary>A formatting failure during object-to-string transfer uses the binding fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectToStringFormattingFailureUsesFallback()
    {
        var source = new Source(new ThrowingFormattable());
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            FallbackValue = FormatFallback,
        });

        await Assert.That(target.Text).IsEqualTo(FormatFallback);
    }

    /// <summary>A reverse converter failure reaches the exception filter and validation rule.</summary>
    /// <param name="unsupported">Whether the converter throws a not-supported exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ObjectTargetReverseConversionFailureIsValidated(bool unsupported)
    {
        Exception failure = unsupported ? new NotSupportedException(ReverseFailure) : new InvalidOperationException(ReverseFailure);
        Exception? filtered = null;
        var initial = new TargetValue(Initial);
        var source = new TypedSource(initial);
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding(nameof(TypedSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            UpdateSourceExceptionFilter = (_, error) =>
            {
                filtered = error;
                return error;
            },
        });

        target.SetCurrentValue(ObjectTarget.ValueProperty, new ThrowingInput(failure));
        expression.UpdateSource();

        await Assert.That(filtered).IsSameReferenceAs(failure);
        await Assert.That(expression.ValidationError).IsNotNull();
        await Assert.That(expression.ValidationError!.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(expression.ValidationError.Exception).IsSameReferenceAs(failure);
        await Assert.That(source.Current).IsSameReferenceAs(initial);
    }

    /// <summary>The first target converter remains in use after its type descriptor changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetConverterIsCachedAfterFirstConversion()
    {
        var source = new Source(new Input(First));
        var target = new CacheTarget();
        using var expression = target.SetBinding(CacheTarget.ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
        await Assert.That(target.Value?.Text).IsEqualTo("original:first");

        var provider = TypeDescriptor.AddAttributes(typeof(CacheValue), new TypeConverterAttribute(typeof(ReplacementConverter)));
        try
        {
            source.Change(new Input(Second));
            await Assert.That(target.Value?.Text).IsEqualTo("original:second");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(CacheValue));
        }
    }

    /// <summary>Returns converter calls while ignoring source reads after an update.</summary>
    /// <returns>The converter trace.</returns>
    private static string ConverterTrace()
    {
        var calls = new List<string>();
        foreach (var entry in Trace)
        {
            if (entry != "get")
            {
                calls.Add(entry);
            }
        }

        return string.Join(",", calls);
    }

    /// <summary>Records capability queries and actual target conversion.</summary>
    public sealed class TargetValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            Trace.Add("can-from");
            return false;
        }

        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            Trace.Add("can-to");
            return false;
        }

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is ThrowingInput throwing)
            {
                throw throwing.Exception;
            }

            var input = (Input)value;
            Trace.Add($"convert:{input.Text}");
            if (input.Text == "failure")
            {
                throw new NotSupportedException("conversion failed");
            }

            return new TargetValue(input.Text);
        }
    }

    /// <summary>Converts inputs with the original marker.</summary>
    public sealed class CacheConverter : TypeConverter
    {
        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new CacheValue($"original:{((Input)value).Text}");
    }

    /// <summary>Would be used if the retained converter were replaced.</summary>
    public sealed class ReplacementConverter : TypeConverter
    {
        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new CacheValue($"replacement:{((Input)value).Text}");
    }

    /// <summary>Throws from the formatting path used by string formatting.</summary>
    private sealed class ThrowingFormattable : IFormattable
    {
        /// <inheritdoc />
        public string ToString(string? format, IFormatProvider? formatProvider) => throw new InvalidOperationException("formatting failed");
    }

    /// <summary>Provides an object-declared, notifying property and records reads.</summary>
    /// <param name="initial">The initial value.</param>
    private sealed class Source(object? initial) : INotifyPropertyChanged
    {
        /// <summary>The current value.</summary>
        private object? _value = initial;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound value.</summary>
        public object? Value
        {
            get
            {
                Trace.Add("get");
                return _value;
            }

            set => _value = value;
        }

        /// <summary>Gets the backing value without recording a binding read.</summary>
        public object? Current => _value;

        /// <summary>Changes the value and raises a property notification.</summary>
        /// <param name="value">The new value.</param>
        public void Change(object? value)
        {
            _value = value;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Provides the typed target dependency property.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the bound property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(TargetValue), typeof(Target));

        /// <summary>Gets the current target value.</summary>
        public TargetValue? Value => (TargetValue?)GetValue(ValueProperty);
    }

    /// <summary>Provides a typed source property for the object target.</summary>
    /// <param name="initial">The initial value.</param>
    private sealed class TypedSource(TargetValue initial)
    {
        /// <summary>The current value.</summary>
        private TargetValue? _value = initial;

        /// <summary>Gets or sets the bound value.</summary>
        public TargetValue? Value
        {
            get
            {
                Trace.Add("get");
                return _value;
            }

            set => _value = value;
        }

        /// <summary>Gets the value without recording a read.</summary>
        public TargetValue? Current => _value;
    }

    /// <summary>Provides the object-typed target dependency property.</summary>
    private sealed class ObjectTarget : FrameworkElement
    {
        /// <summary>Identifies the bound property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(ObjectTarget));

        /// <summary>Gets the current target value.</summary>
        public object? Value => GetValue(ValueProperty);
    }

    /// <summary>Provides the target property for the converter retention test.</summary>
    private sealed class CacheTarget : FrameworkElement
    {
        /// <summary>Identifies the bound property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(CacheValue), typeof(CacheTarget));

        /// <summary>Gets the current target value.</summary>
        public CacheValue? Value => (CacheValue?)GetValue(ValueProperty);
    }

    /// <summary>A value converted to the target type.</summary>
    /// <param name="Text">The value marker.</param>
    public sealed record Input(string Text);

    /// <summary>A target value with a converter that does not advertise the conversion.</summary>
    /// <param name="Text">The value marker.</param>
    [TypeConverter(typeof(TargetValueConverter))]
    public sealed record TargetValue(string Text);

    /// <summary>A separate target type for testing converter retention.</summary>
    /// <param name="Text">The conversion marker.</param>
    [TypeConverter(typeof(CacheConverter))]
    public sealed record CacheValue(string Text);

    /// <summary>Provides the exact exception to throw during reverse conversion.</summary>
    /// <param name="Exception">The exception to throw.</param>
    private sealed record ThrowingInput(Exception Exception);
}
