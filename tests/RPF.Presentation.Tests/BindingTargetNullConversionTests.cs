// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks conversion and reuse of a binding's effective target-null value.</summary>
[NotInParallel]
public sealed class BindingTargetNullConversionTests
{
    /// <summary>The numeric replacement represented as a string in the binding.</summary>
    private const int Replacement = 42;

    /// <summary>The fallback used when null cannot be assigned to an integer target.</summary>
    private const int Fallback = 17;

    /// <summary>The text used by the replacement converter.</summary>
    private const string Marker = "marker";

    /// <summary>The trace of replacement conversion and source reads.</summary>
    private static readonly List<string> Trace = [];

    /// <summary>The context observed when converting the replacement.</summary>
    private static ITypeDescriptorContext? _conversionContext;

    /// <summary>The culture observed when converting the replacement.</summary>
    private static CultureInfo? _conversionCulture;

    /// <summary>Optional callback used to exercise reentrant attachment.</summary>
    private static Action? _duringConversion;

    /// <summary>Reentrant update requests do not read the source before replacement conversion finishes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantUpdateWaitsForReplacementConversion()
    {
        Trace.Clear();
        var target = new ConvertedTarget();
        SetConversionCallback(() => target.GetBindingExpression(ConvertedTarget.ValueProperty)!.UpdateTarget());
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = new Source(),
            TargetNullValue = Marker,
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("convert:marker,get");
        await Assert.That(target.Value?.Text).IsEqualTo(Marker);
    }

    /// <summary>Converts the replacement before the source getter and caches it across transfers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementUsesInvariantTargetConverterOnceBeforeGetter()
    {
        Trace.Clear();
        var source = new Source();
        var target = new ConvertedTarget();
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            TargetNullValue = Marker,
            ConverterCulture = CultureInfo.GetCultureInfo("fr-FR"),
        });

        await Assert.That(string.Join(",", Trace)).IsEqualTo("convert:marker,get");
        await Assert.That(_conversionContext).IsNull();
        await Assert.That(_conversionCulture).IsEqualTo(CultureInfo.InvariantCulture);
        await Assert.That(target.Value?.Text).IsEqualTo(Marker);

        source.Refresh();
        expression.UpdateTarget();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("convert:marker,get,get,get");
        await Assert.That(target.Value?.Text).IsEqualTo(Marker);
    }

    /// <summary>An invalid replacement is ignored and an ordinary null reaches a nullable target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidReplacementLeavesNullableTargetNull()
    {
        Trace.Clear();
        var source = new Source();
        var target = new ConvertedTarget();
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            TargetNullValue = "invalid",
        });

        await Assert.That(target.Value).IsNull();
        source.Refresh();
        await Assert.That(target.Value).IsNull();
        await Assert.That(string.Join(",", Trace)).IsEqualTo("convert:invalid,get,get");
    }

    /// <summary>An invalid replacement leaves a non-nullable target to use its fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidReplacementUsesFallbackForIntegerTarget()
    {
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = new Source(),
            TargetNullValue = "not a number",
            FallbackValue = Fallback,
        });

        await Assert.That(target.Value).IsEqualTo(Fallback);
    }

    /// <summary>A typed value equal to the converted replacement becomes null before ConvertBack.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedReplacementBecomesNullBeforeConvertBack()
    {
        var source = new EditableSource();
        var target = new NumberTarget();
        var converter = new ReverseConverter();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, new Binding(nameof(EditableSource.Value))
        {
            Source = source,
            Converter = converter,
            TargetNullValue = "42",
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(target.Value).IsEqualTo(Replacement);
        target.SetCurrentValue(NumberTarget.ValueProperty, Fallback);
        target.SetCurrentValue(NumberTarget.ValueProperty, Replacement);
        expression.UpdateSource();
        await Assert.That(converter.Calls).IsEqualTo(1);
        await Assert.That(converter.Value).IsNull();
        await Assert.That(source.Value).IsNull();
    }

    /// <summary>Priority children inherit the converted parent replacement unless they override it.</summary>
    /// <param name="childOverride">Whether the child supplies its own replacement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PriorityChildUsesEffectiveReplacement(bool childOverride)
    {
        var child = new Binding(nameof(Source.Value)) { Source = new Source() };
        if (childOverride)
        {
            child.TargetNullValue = "17";
        }

        var priority = new PriorityBinding { TargetNullValue = "42" };
        priority.Bindings.Add(child);
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, priority);

        await Assert.That(target.Value).IsEqualTo(childOverride ? Fallback : Replacement);
    }

    /// <summary>Registers an optional conversion callback.</summary>
    /// <param name="callback">The callback to invoke once.</param>
    private static void SetConversionCallback(Action? callback) => _duringConversion = callback;

    /// <summary>A target value which can be constructed from a replacement string.</summary>
    /// <param name="text">The converted text.</param>
    [TypeConverter(typeof(ConvertedValueConverter))]
    public sealed class ConvertedValue(string text)
    {
        /// <summary>Gets the converted text.</summary>
        public string Text { get; } = text;
    }

    /// <summary>Records target-null conversion inputs and rejects an invalid marker.</summary>
    public sealed class ConvertedValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var text = (string)value;
            Trace.Add($"convert:{text}");
            var callback = _duringConversion;
            SetConversionCallback(null);
            callback?.Invoke();
            _conversionContext = context;
            _conversionCulture = culture;
            return text == "invalid" ? throw new FormatException("Invalid replacement.") : new ConvertedValue(text);
        }
    }

    /// <summary>Exposes a null value and records each source read.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the source value.</summary>
        public object? Value
        {
            get
            {
                Trace.Add("get");
                return null;
            }
        }

        /// <summary>Requests another transfer.</summary>
        public void Refresh() => PropertyChanged?.Invoke(this, new(nameof(Value)));
    }

    /// <summary>Provides a nullable source for reverse updates.</summary>
    private sealed class EditableSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Provides a typed reference target.</summary>
    private sealed class ConvertedTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(ConvertedValue), typeof(ConvertedTarget));

        /// <summary>Gets the target value.</summary>
        public ConvertedValue? Value => (ConvertedValue?)GetValue(ValueProperty);
    }

    /// <summary>Provides a non-nullable integer target.</summary>
    private sealed class NumberTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(NumberTarget));

        /// <summary>Gets the target value.</summary>
        public int Value => (int)GetValue(ValueProperty);
    }

    /// <summary>Records the value supplied to reverse conversion.</summary>
    private sealed class ReverseConverter : IValueConverter
    {
        /// <summary>Gets the number of reverse conversions.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last reverse input.</summary>
        public object? Value { get; private set; }

        /// <inheritdoc />
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Calls++;
            Value = value;
            return value;
        }
    }
}
