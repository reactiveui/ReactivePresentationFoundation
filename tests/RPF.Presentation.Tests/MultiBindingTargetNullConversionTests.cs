// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data;
using System.Data.SqlTypes;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks effective target-null values in aggregate bindings.</summary>
[NotInParallel]
public sealed class MultiBindingTargetNullConversionTests
{
    /// <summary>The converted integer replacement.</summary>
    private const int Replacement = 42;

    /// <summary>A different target value used before reverse transfer.</summary>
    private const int OtherValue = 17;

    /// <summary>The number of independently converted replacements.</summary>
    private const int ReplacementCount = 2;

    /// <summary>The parent replacement text.</summary>
    private const string ParentText = "parent";

    /// <summary>The child replacement text.</summary>
    private const string ChildText = "child";

    /// <summary>An invalid replacement text.</summary>
    private const string InvalidText = "invalid";

    /// <summary>The initial SQL or data-row value.</summary>
    private const string InitialText = "value";

    /// <summary>Records conversion and source access order.</summary>
    private static readonly List<string> Trace = [];

    /// <summary>Records replacement conversion cultures.</summary>
    private static readonly List<CultureInfo?> Cultures = [];

    /// <summary>Records replacement conversion contexts.</summary>
    private static readonly List<ITypeDescriptorContext?> Contexts = [];

    /// <summary>The aggregate replacement is converted to the target property's type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentReplacementIsConvertedForIntegerTarget()
    {
        var converter = new AggregateConverter { ReturnNull = true };
        var binding = CreateBinding(converter, new());
        binding.TargetNullValue = "42";
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, binding);

        await Assert.That(target.Value).IsEqualTo(Replacement);
        expression.UpdateTarget();
        await Assert.That(target.Value).IsEqualTo(Replacement);
    }

    /// <summary>Each configured replacement is converted with invariant culture before source access and reused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentAndChildReplacementsAreConvertedIndependentlyAndCached()
    {
        Trace.Clear();
        Cultures.Clear();
        Contexts.Clear();
        var source = new Source();
        var converter = new AggregateConverter { ReturnNull = true };
        var binding = CreateBinding(converter, source);
        binding.TargetNullValue = ParentText;
        binding.ConverterCulture = CultureInfo.GetCultureInfo("fr-FR");
        ((Binding)binding.Bindings[0]).TargetNullValue = ChildText;
        var target = new ConvertedTarget();
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, binding);

        await Assert.That(Trace.IndexOf("convert:parent") >= 0).IsTrue();
        await Assert.That(Trace.IndexOf("convert:child") >= 0).IsTrue();
        await Assert.That(Trace.IndexOf("convert:parent") < Trace.IndexOf("get")).IsTrue();
        await Assert.That(Trace.IndexOf("convert:child") < Trace.IndexOf("get")).IsTrue();
        await Assert.That(Cultures.Count).IsEqualTo(ReplacementCount);
        foreach (var culture in Cultures)
        {
            await Assert.That(culture).IsEqualTo(CultureInfo.InvariantCulture);
        }

        foreach (var context in Contexts)
        {
            await Assert.That(context).IsNull();
        }

        await Assert.That(target.Value?.Text).IsEqualTo(ParentText);
        await Assert.That(((ConvertedValue?)converter.LastValues[0])?.Text).IsEqualTo(ChildText);

        expression.UpdateTarget();
        await Assert.That(Cultures.Count).IsEqualTo(ReplacementCount);
        await Assert.That(target.Value?.Text).IsEqualTo(ParentText);
    }

    /// <summary>An invalid replacement is ignored when a nullable target receives null.</summary>
    /// <param name="child">Whether the invalid replacement belongs to the child.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidReplacementIsIgnored(bool child)
    {
        Trace.Clear();
        Cultures.Clear();
        Contexts.Clear();
        AggregateConverter converter = new() { ReturnNull = !child };
        var binding = CreateBinding(converter, new());
        if (child)
        {
            ((Binding)binding.Bindings[0]).TargetNullValue = InvalidText;
        }
        else
        {
            binding.TargetNullValue = InvalidText;
        }

        var target = new ConvertedTarget();
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, binding);
        await Assert.That(target.Value).IsNull();
        if (child)
        {
            await Assert.That(converter.LastValues[0]).IsNull();
        }

        expression.UpdateTarget();
        await Assert.That(target.Value).IsNull();
        await Assert.That(Cultures.Count).IsEqualTo(1);
    }

    /// <summary>The converted parent replacement becomes null before aggregate reverse conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentReplacementBecomesNullBeforeConvertBack()
    {
        AggregateConverter converter = new() { ReturnNull = true };
        var binding = CreateBinding(converter, new());
        binding.TargetNullValue = "42";
        binding.Mode = BindingMode.TwoWay;
        binding.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        var target = new NumberTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(NumberTarget.ValueProperty, binding);

        await Assert.That(target.Value).IsEqualTo(Replacement);
        target.SetCurrentValue(NumberTarget.ValueProperty, OtherValue);
        target.SetCurrentValue(NumberTarget.ValueProperty, Replacement);
        expression.UpdateSource();
        await Assert.That(converter.ReverseCalls).IsEqualTo(1);
        await Assert.That(converter.ReverseValue).IsNull();
    }

    /// <summary>A child replacement is normalized before its reverse converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildReplacementBecomesNullBeforeConvertBack()
    {
        var childConverter = new ChildConverter();
        var aggregate = new AggregateConverter { ReturnNull = true, ReverseResult = Replacement };
        var source = new EditableSource { Value = OtherValue };
        var binding = new MultiBinding
        {
            Converter = aggregate,
            TargetNullValue = "42",
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        };
        binding.Bindings.Add(new Binding(nameof(EditableSource.Value)) { Source = source, Converter = childConverter, TargetNullValue = "42", Mode = BindingMode.TwoWay });
        var target = new NumberTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(NumberTarget.ValueProperty, binding);

        expression.UpdateSource();
        await Assert.That(aggregate.ReverseValue).IsNull();
        await Assert.That(childConverter.ReverseCalls).IsEqualTo(1);
        await Assert.That(childConverter.ReverseValue).IsNull();
        await Assert.That(source.Value).IsNull();
    }

    /// <summary>A child replacement writes the source type's SQL null.</summary>
    /// <param name="useConverter">Whether the child has an application converter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildReplacementWritesSqlNull(bool useConverter)
    {
        var childConverter = new ChildConverter();
        var aggregate = new AggregateConverter { ReverseResult = ChildText };
        var source = new SqlSource { Value = new(InitialText) };
        var binding = new MultiBinding { Converter = aggregate, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        binding.Bindings.Add(new Binding(nameof(SqlSource.Value))
        {
            Source = source,
            Converter = useConverter ? childConverter : null,
            TargetNullValue = ChildText,
            Mode = BindingMode.TwoWay,
        });
        var target = new ObjectTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(ObjectTarget.ValueProperty, binding);

        expression.UpdateSource();
        await Assert.That(source.Value.IsNull).IsTrue();
        if (!useConverter)
        {
            return;
        }

        await Assert.That(childConverter.ReverseValue).IsNull();
    }

    /// <summary>A child replacement writes the appropriate null to a DataRowView column.</summary>
    /// <param name="sqlColumn">Whether the column uses a SQL type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildReplacementWritesDataRowNull(bool sqlColumn)
    {
        const string column = "Name";
        using var table = new DataTable();
        _ = table.Columns.Add(column, sqlColumn ? typeof(SqlString) : typeof(string));
        _ = table.Rows.Add(sqlColumn ? (object)new SqlString(InitialText) : InitialText);
        var row = table.DefaultView[0];
        var aggregate = new AggregateConverter { ReverseResult = ChildText };
        var binding = new MultiBinding { Converter = aggregate, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        binding.Bindings.Add(new Binding("[Name]") { Source = row, TargetNullValue = ChildText, Mode = BindingMode.TwoWay });
        var target = new ObjectTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(ObjectTarget.ValueProperty, binding);

        expression.UpdateSource();
        if (sqlColumn)
        {
            await Assert.That(((SqlString)row[column]).IsNull).IsTrue();
            return;
        }

        await Assert.That(row[column]).IsEqualTo(DBNull.Value);
    }

    /// <summary>Reentrant equality does not start a nested source update.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantReplacementEqualityDoesNotRepeatReverseConversion()
    {
        var aggregate = new AggregateConverter { ReturnNull = true };
        var binding = CreateBinding(aggregate, new());
        binding.Mode = BindingMode.TwoWay;
        binding.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        binding.TargetNullValue = new ComparableValue();
        var target = new ObjectTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(ObjectTarget.ValueProperty, binding);
        var proposed = new ComparableValue { OnEquals = expression.UpdateSource };
        target.SetCurrentValue(ObjectTarget.ValueProperty, proposed);

        expression.UpdateSource();
        await Assert.That(proposed.Comparisons).IsEqualTo(1);
        await Assert.That(aggregate.ReverseCalls).IsEqualTo(1);
        await Assert.That(aggregate.ReverseValue).IsNull();
    }

    /// <summary>Detachment during equality prevents invoking the old converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachmentDuringReplacementEqualityStopsReverseConversion()
    {
        var aggregate = new AggregateConverter { ReturnNull = true };
        var binding = CreateBinding(aggregate, new());
        binding.Mode = BindingMode.TwoWay;
        binding.UpdateSourceTrigger = UpdateSourceTrigger.Explicit;
        binding.TargetNullValue = new ComparableValue();
        var target = new ObjectTarget();
        using var expression = (MultiBindingExpression)target.SetBinding(ObjectTarget.ValueProperty, binding);
        var proposed = new ComparableValue { OnEquals = () => BindingOperations.ClearBinding(target, ObjectTarget.ValueProperty) };
        target.SetCurrentValue(ObjectTarget.ValueProperty, proposed);

        expression.UpdateSource();
        await Assert.That(aggregate.ReverseCalls).IsEqualTo(0);
    }

    /// <summary>Detachment during child equality prevents invoking its reverse converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachmentDuringChildEqualityStopsChildReverseConversion()
    {
        var target = new ObjectTarget();
        var proposed = new ComparableValue { OnEquals = () => BindingOperations.ClearBinding(target, ObjectTarget.ValueProperty) };
        var aggregate = new AggregateConverter { ReturnNull = true, ReverseResult = proposed };
        var childConverter = new ChildConverter();
        var binding = new MultiBinding { Converter = aggregate, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        binding.Bindings.Add(new Binding(nameof(EditableSource.Value))
        {
            Source = new EditableSource(),
            Mode = BindingMode.TwoWay,
            TargetNullValue = new ComparableValue(),
            Converter = childConverter,
        });
        using var expression = (MultiBindingExpression)target.SetBinding(ObjectTarget.ValueProperty, binding);

        expression.UpdateSource();
        await Assert.That(aggregate.ReverseCalls).IsEqualTo(1);
        await Assert.That(childConverter.ReverseCalls).IsEqualTo(0);
    }

    /// <summary>A null child fallback remains null instead of becoming its target-null replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildNullFallbackIsNotReplaced()
    {
        var converter = new AggregateConverter();
        var binding = new MultiBinding { Converter = converter };
        binding.Bindings.Add(new Binding("Missing") { Source = new Source(), FallbackValue = null, TargetNullValue = ChildText });
        var target = new ConvertedTarget();
        using var expression = target.SetBinding(ConvertedTarget.ValueProperty, binding);

        await Assert.That(converter.LastValues.Length).IsEqualTo(1);
        await Assert.That(converter.LastValues[0]).IsNull();
        await Assert.That(target.Value).IsNull();
    }

    /// <summary>Creates an aggregate binding with one source.</summary>
    /// <param name="converter">The aggregate converter.</param>
    /// <param name="source">The source object.</param>
    /// <returns>The aggregate definition.</returns>
    private static MultiBinding CreateBinding(AggregateConverter converter, Source source)
    {
        var binding = new MultiBinding { Converter = converter };
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = source });
        return binding;
    }

    /// <summary>A target value created by its type converter.</summary>
    /// <param name="text">The replacement text.</param>
    [TypeConverter(typeof(ConvertedValueConverter))]
    public sealed class ConvertedValue(string text)
    {
        /// <summary>Gets the replacement text.</summary>
        public string Text { get; } = text;
    }

    /// <summary>Records replacement conversion and rejects an invalid marker.</summary>
    public sealed class ConvertedValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var text = (string)value;
            Trace.Add($"convert:{text}");
            Cultures.Add(culture);
            Contexts.Add(context);
            return text == InvalidText ? throw new FormatException("Invalid replacement.") : new ConvertedValue(text);
        }
    }

    /// <summary>Provides a nullable source value.</summary>
    private sealed class Source
    {
        /// <summary>Gets the source value.</summary>
        public object? Value
        {
            get
            {
                Trace.Add("get");
                return null;
            }
        }
    }

    /// <summary>Provides a writable nullable source.</summary>
    private sealed class EditableSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Provides a writable SQL string source.</summary>
    private sealed class SqlSource
    {
        /// <summary>Gets or sets the SQL value.</summary>
        public SqlString Value { get; set; }
    }

    /// <summary>Records child reverse conversion.</summary>
    private sealed class ChildConverter : IValueConverter
    {
        /// <summary>Gets the number of reverse conversions.</summary>
        public int ReverseCalls { get; private set; }

        /// <summary>Gets the last reverse input.</summary>
        public object? ReverseValue { get; private set; }

        /// <inheritdoc />
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ReverseCalls++;
            ReverseValue = value;
            return value;
        }
    }

    /// <summary>Provides a target with a convertible reference property.</summary>
    private sealed class ConvertedTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(ConvertedValue), typeof(ConvertedTarget));

        /// <summary>Gets the target value.</summary>
        public ConvertedValue? Value => (ConvertedValue?)GetValue(ValueProperty);
    }

    /// <summary>Provides an integer target.</summary>
    private sealed class NumberTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(NumberTarget));

        /// <summary>Gets the target value.</summary>
        public int Value => (int)GetValue(ValueProperty);
    }

    /// <summary>Provides an object target for equality callbacks.</summary>
    private sealed class ObjectTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(ObjectTarget));
    }

    /// <summary>Invokes an application callback while checking a proposed value.</summary>
    private sealed class ComparableValue
    {
        /// <summary>Gets or sets the callback.</summary>
        public Action? OnEquals { get; init; }

        /// <summary>Gets the number of equality checks.</summary>
        public int Comparisons { get; private set; }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            Comparisons++;
            if (Comparisons == 1)
            {
                OnEquals?.Invoke();
            }

            return obj is ComparableValue;
        }

        /// <inheritdoc />
        public override int GetHashCode() => 0;
    }

    /// <summary>Records aggregate conversion inputs.</summary>
    private sealed class AggregateConverter : IMultiValueConverter
    {
        /// <summary>Gets whether conversion returns null.</summary>
        public bool ReturnNull { get; init; }

        /// <summary>Gets the value offered to the child on reverse transfer.</summary>
        public object? ReverseResult { get; init; } = Binding.DoNothing;

        /// <summary>Gets the most recent child values.</summary>
        public object[] LastValues { get; private set; } = [];

        /// <summary>Gets the number of reverse calls.</summary>
        public int ReverseCalls { get; private set; }

        /// <summary>Gets the last reverse input.</summary>
        public object? ReverseValue { get; private set; }

        /// <inheritdoc />
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            LastValues = [.. values];
            return ReturnNull ? null! : values[0];
        }

        /// <inheritdoc />
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            ReverseCalls++;
            ReverseValue = value;
            return [ReverseResult!];
        }
    }
}
