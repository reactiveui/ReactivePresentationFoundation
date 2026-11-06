// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data;
using System.Data.SqlTypes;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF-compatible SQL null handling during binding transfers.</summary>
public sealed class BindingSqlNullTransferTests
{
    /// <summary>Identifies a CLR null converter result.</summary>
    private const int ClrNull = 0;

    /// <summary>Identifies a database null converter result.</summary>
    private const int DatabaseNull = 1;

    /// <summary>Identifies an incompatible SQL null converter result.</summary>
    private const int OtherSqlNull = 2;

    /// <summary>The expected number of calls after both edits.</summary>
    private const int TwoCalls = 2;

    /// <summary>The replacement for null target values.</summary>
    private const string NullReplacement = "replacement";

    /// <summary>The replacement used by the formatting test.</summary>
    private const string Missing = "missing";

    /// <summary>The format used by the formatting test.</summary>
    private const string PrefixFormat = "prefix {0}";

    /// <summary>The SQL column name used by the DataRowView test.</summary>
    private const string ColumnName = "Name";

    /// <summary>The initial source value.</summary>
    private const string Initial = "initial";

    /// <summary>The edited target value.</summary>
    private const string Edited = "edited";

    /// <summary>A non-null SQL integer value.</summary>
    private const int Number = 42;

    /// <summary>SQL null from either the source or user converter applies the target replacement.</summary>
    /// <param name="useNumber">Whether to use SqlInt32 rather than SqlString.</param>
    /// <param name="converted">Whether an explicit converter returns the SQL value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SqlNullUsesTargetNullValue(bool useNumber, bool converted)
    {
        object sqlNull = useNumber ? SqlInt32.Null : SqlString.Null;
        var source = new ObjectSource { Value = sqlNull };
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding(nameof(ObjectSource.Value))
        {
            Source = source,
            Converter = converted ? new FixedConverter(sqlNull) : null,
            TargetNullValue = NullReplacement,
        });

        await Assert.That(target.Value).IsEqualTo(NullReplacement);
    }

    /// <summary>Target null replacements bypass formatting for SQL and nullable CLR null values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetNullValueBypassesStringFormat()
    {
        var sqlText = new TextBlock();
        var sqlNumber = new TextBlock();
        var nullableNumber = new TextBlock();
        var nonNullNumber = new TextBlock();
        using var sqlTextExpression = sqlText.SetBinding(TextBlock.TextProperty, new Binding(nameof(SqlTextSource.Value))
        {
            Source = new SqlTextSource { Value = SqlString.Null },
            TargetNullValue = Missing,
            StringFormat = PrefixFormat,
        });
        using var sqlNumberExpression = sqlNumber.SetBinding(TextBlock.TextProperty, new Binding(nameof(SqlNumberSource.Value))
        {
            Source = new SqlNumberSource { Value = SqlInt32.Null },
            TargetNullValue = Missing,
            StringFormat = PrefixFormat,
        });
        using var nullableExpression = nullableNumber.SetBinding(TextBlock.TextProperty, new Binding(nameof(NullableNumberSource.Value))
        {
            Source = new NullableNumberSource { Value = null },
            TargetNullValue = Missing,
            StringFormat = PrefixFormat,
        });
        using var nonNullExpression = nonNullNumber.SetBinding(TextBlock.TextProperty, new Binding(nameof(NullableNumberSource.Value))
        {
            Source = new NullableNumberSource(),
            TargetNullValue = Missing,
            StringFormat = PrefixFormat,
        });

        await Assert.That(sqlText.Text).IsEqualTo(Missing);
        await Assert.That(sqlNumber.Text).IsEqualTo(Missing);
        await Assert.That(nullableNumber.Text).IsEqualTo(Missing);
        await Assert.That(nonNullNumber.Text).IsEqualTo("prefix 42");
    }

    /// <summary>Non-null SQL values pass through rather than using the target replacement.</summary>
    /// <param name="useNumber">Whether to use SqlInt32 rather than SqlString.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonNullSqlValuePassesThrough(bool useNumber)
    {
        object value = useNumber ? new SqlInt32(Number) : new SqlString(Initial);
        var source = new ObjectSource { Value = value };
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding(nameof(ObjectSource.Value))
        {
            Source = source,
            Converter = new FixedConverter(value),
            TargetNullValue = NullReplacement,
        });

        await Assert.That(target.Value).IsEqualTo(value);
    }

    /// <summary>SQL null returned by ConvertBack becomes null for an incompatible CLR source.</summary>
    /// <param name="useNumber">Whether ConvertBack returns SqlInt32.Null rather than SqlString.Null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SqlNullConvertBackNormalizesForClrSources(bool useNumber)
    {
        object sqlNull = useNumber ? SqlInt32.Null : SqlString.Null;
        var text = new TextSource();
        var number = new NullableNumberSource();
        var textTarget = new ObjectTarget();
        var numberTarget = new ObjectTarget();
        using var textExpression = BindForUpdate(textTarget, text, nameof(TextSource.Value), sqlNull);
        using var numberExpression = BindForUpdate(numberTarget, number, nameof(NullableNumberSource.Value), sqlNull);

        textTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        numberTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        textExpression.UpdateSource();
        numberExpression.UpdateSource();

        await Assert.That(text.Value).IsNull();
        await Assert.That(number.Value).IsNull();
    }

    /// <summary>CLR, database and incompatible SQL nulls become the SQL source type's null.</summary>
    /// <param name="kind">The null returned by ConvertBack: CLR, database, or other SQL type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ClrNull)]
    [Arguments(DatabaseNull)]
    [Arguments(OtherSqlNull)]
    public async Task ConvertBackNormalizesNullForSqlSources(int kind)
    {
        var text = new SqlTextSource();
        var number = new SqlNumberSource();
        var textTarget = new ObjectTarget();
        var numberTarget = new ObjectTarget();
        object? textResult = kind switch { ClrNull => null, DatabaseNull => DBNull.Value, _ => SqlInt32.Null };
        object? numberResult = kind switch { ClrNull => null, DatabaseNull => DBNull.Value, _ => SqlString.Null };
        using var textExpression = BindForUpdate(textTarget, text, nameof(SqlTextSource.Value), textResult);
        using var numberExpression = BindForUpdate(numberTarget, number, nameof(SqlNumberSource.Value), numberResult);

        textTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        numberTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        textExpression.UpdateSource();
        numberExpression.UpdateSource();

        await Assert.That(text.Value.IsNull).IsTrue();
        await Assert.That(number.Value.IsNull).IsTrue();
    }

    /// <summary>Assignable SQL values, including SQL null, remain unchanged on reverse transfer.</summary>
    /// <param name="nullValue">Whether the result is SQL null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AssignableSqlConvertBackValuesPassThrough(bool nullValue)
    {
        var expectedText = nullValue ? SqlString.Null : new SqlString(Edited);
        var expectedNumber = nullValue ? SqlInt32.Null : new SqlInt32(Number);
        var text = new SqlTextSource();
        var number = new SqlNumberSource();
        var textTarget = new ObjectTarget();
        var numberTarget = new ObjectTarget();
        using var textExpression = BindForUpdate(textTarget, text, nameof(SqlTextSource.Value), expectedText);
        using var numberExpression = BindForUpdate(numberTarget, number, nameof(SqlNumberSource.Value), expectedNumber);

        textTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        numberTarget.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        textExpression.UpdateSource();
        numberExpression.UpdateSource();

        await Assert.That(text.Value.Equals(expectedText)).IsTrue();
        await Assert.That(number.Value.Equals(expectedNumber)).IsTrue();
    }

    /// <summary>An object source accepts the SQL null value as an already-compatible object.</summary>
    /// <param name="useNumber">Whether ConvertBack returns SqlInt32.Null rather than SqlString.Null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObjectSourcePreservesSqlNull(bool useNumber)
    {
        object sqlNull = useNumber ? SqlInt32.Null : SqlString.Null;
        var source = new ObjectSource { Value = Initial };
        var target = new ObjectTarget();
        using var expression = BindForUpdate(target, source, nameof(ObjectSource.Value), sqlNull);
        target.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        expression.UpdateSource();

        await Assert.That(source.Value).IsSameReferenceAs(sqlNull);
    }

    /// <summary>A reverse CLR null becomes SQL null without an explicit converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConvertBackMapsNullToSqlStringNull()
    {
        var source = new SqlTextSource();
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding(nameof(SqlTextSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(ObjectTarget.ValueProperty, null);
        expression.UpdateSource();

        await Assert.That(source.Value.IsNull).IsTrue();
    }

    /// <summary>A SQL-typed DataRowView column receives its SQL null on a null target update.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataRowViewSqlColumnReceivesSqlNull()
    {
        using var table = new DataTable();
        _ = table.Columns.Add(ColumnName, typeof(SqlString));
        _ = table.Rows.Add(new SqlString(Initial));
        var row = table.DefaultView[0];
        var target = new ObjectTarget();
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, new Binding("[Name]")
        {
            Source = row,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(ObjectTarget.ValueProperty, null);
        expression.UpdateSource();

        await Assert.That(row[ColumnName]).IsTypeOf<SqlString>();
        await Assert.That(((SqlString)row[ColumnName]).IsNull).IsTrue();
    }

    /// <summary>The target null replacement is mapped to null before raw validation and ConvertBack.</summary>
    /// <param name="equalInstance">Whether to use a separate but equal replacement string.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TargetNullReplacementBecomesRawNullBeforeConvertBack(bool equalInstance)
    {
        var source = new SqlTextSource();
        var target = new ObjectTarget();
        var converter = new CapturingConverter();
        var rule = new CapturingRawRule();
        var binding = new Binding(nameof(SqlTextSource.Value))
        {
            Source = source,
            Converter = converter,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            TargetNullValue = NullReplacement,
        };
        binding.ValidationRules.Add(rule);
        using var expression = target.SetBinding(ObjectTarget.ValueProperty, binding);

        var replacement = equalInstance ? new string(NullReplacement.ToCharArray()) : NullReplacement;
        target.SetCurrentValue(ObjectTarget.ValueProperty, replacement);
        expression.UpdateSource();

        await Assert.That(rule.Calls).IsEqualTo(1);
        await Assert.That(rule.Value).IsNull();
        await Assert.That(converter.Calls).IsEqualTo(1);
        await Assert.That(converter.Value).IsNull();
        await Assert.That(source.Value.IsNull).IsTrue();

        target.SetCurrentValue(ObjectTarget.ValueProperty, Edited);
        expression.UpdateSource();
        await Assert.That(rule.Calls).IsEqualTo(TwoCalls);
        await Assert.That(rule.Value).IsEqualTo(Edited);
        await Assert.That(converter.Calls).IsEqualTo(TwoCalls);
        await Assert.That(converter.Value).IsEqualTo(Edited);
        await Assert.That(source.Value.Value).IsEqualTo(Edited);
    }

    /// <summary>Creates a two-way binding with an explicit fixed-result converter.</summary>
    /// <param name="target">The target dependency object.</param>
    /// <param name="source">The CLR source.</param>
    /// <param name="path">The source property name.</param>
    /// <param name="result">The converter's reverse result.</param>
    /// <returns>The binding expression.</returns>
    private static BindingExpressionBase BindForUpdate(ObjectTarget target, object source, string path, object? result) =>
        target.SetBinding(ObjectTarget.ValueProperty, new Binding(path)
        {
            Source = source,
            Converter = new FixedConverter(result),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

    /// <summary>Provides an object-valued binding target.</summary>
    private sealed class ObjectTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(ObjectTarget));

        /// <summary>Gets the target value.</summary>
        public object? Value => GetValue(ValueProperty);
    }

    /// <summary>Provides an object-valued source.</summary>
    private sealed class ObjectSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Provides a reference-valued source.</summary>
    private sealed class TextSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public string? Value { get; set; } = Initial;
    }

    /// <summary>Provides a nullable CLR value source.</summary>
    private sealed class NullableNumberSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public int? Value { get; set; } = Number;
    }

    /// <summary>Provides a SQL string source.</summary>
    private sealed class SqlTextSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public SqlString Value { get; set; } = new(Initial);
    }

    /// <summary>Provides a SQL integer source.</summary>
    private sealed class SqlNumberSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public SqlInt32 Value { get; set; } = new(Number);
    }

    /// <summary>Returns a configured SQL value for forward and reverse conversion.</summary>
    /// <param name="result">The configured value.</param>
    private sealed class FixedConverter(object? result) : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => result!;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Convert(value, targetType, parameter, culture);
    }

    /// <summary>Records the value passed to the explicit reverse converter.</summary>
    private sealed class CapturingConverter : IValueConverter
    {
        /// <summary>Gets the latest reverse input.</summary>
        public object? Value { get; private set; }

        /// <summary>Gets the number of reverse conversions.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Calls++;
            Value = value;
            return value is null ? null! : new SqlString((string)value);
        }
    }

    /// <summary>Records the raw proposed value seen before reverse conversion.</summary>
    private sealed class CapturingRawRule() : ValidationRule(ValidationStep.RawProposedValue, false)
    {
        /// <summary>Gets the latest raw value.</summary>
        public object? Value { get; private set; }

        /// <summary>Gets the number of validations.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Calls++;
            Value = value;
            return ValidationResult.ValidResult;
        }
    }
}
