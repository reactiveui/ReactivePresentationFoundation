// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Data;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks implicit conversions following a user-supplied binding converter.</summary>
[NotInParallel]
public sealed class BindingUserConverterDynamicTests
{
    /// <summary>The number of expected forward conversions after a source update.</summary>
    private const int TwoConversions = 2;

    /// <summary>The edited value marker.</summary>
    private const string Edited = "edited";

    /// <summary>Records dynamic converter setup and invocation order.</summary>
    private static readonly List<string> SetupTrace = [];

    /// <summary>The failure raised by the reverse type converter.</summary>
    private static readonly InvalidOperationException ReverseFailure = new("reverse conversion failed");

    /// <summary>Contexts and base URIs captured during forward conversions.</summary>
    private static readonly List<(ITypeDescriptorContext? Context, Uri? BaseUri)> ForwardContexts = [];

    /// <summary>Contexts and base URIs captured during reverse conversions.</summary>
    private static readonly List<(ITypeDescriptorContext? Context, Uri? BaseUri)> ReverseContexts = [];

    /// <summary>The number of capability queries on the intermediate converter.</summary>
    private static int _intermediateQueries;

    /// <summary>Whether the declared-type capability check throws.</summary>
    private static bool _failDeclaredSetup;

    /// <summary>Whether the runtime-type capability check throws.</summary>
    private static bool _failRuntimeSetup;

    /// <summary>The number of runtime-type capability checks.</summary>
    private static int _runtimeSetupCalls;

    /// <summary>The result type of the user converter selects the cached implicit converter and target context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserResultUsesItsRuntimeTypeAndRetainsConverterOnSourceChange()
    {
        ForwardContexts.Clear();
        var uri = new Uri("https://example.test/dynamic-forward/", UriKind.Absolute);
        var source = new Source();
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = new UserConverter(),
        });

        await Assert.That(target.Value?.Text).IsEqualTo("first");
        var queries = _intermediateQueries;
        source.Change("second");

        await Assert.That(target.Value?.Text).IsEqualTo("second");
        await Assert.That(_intermediateQueries).IsEqualTo(queries);
        await Assert.That(ForwardContexts.Count).IsEqualTo(TwoConversions);
        await Assert.That(ForwardContexts[0].BaseUri).IsEqualTo(uri);
        await Assert.That(ForwardContexts[1].BaseUri).IsEqualTo(uri);
        await Assert.That(ForwardContexts[0].Context).IsNotNull();
        await Assert.That(ForwardContexts[0].Context).IsSameReferenceAs(ForwardContexts[1].Context);
    }

    /// <summary>ConvertBack's result is converted to the declared source type using the target context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertBackResultUsesDynamicConverterAndTargetContext()
    {
        ReverseContexts.Clear();
        var uri = new Uri("https://example.test/dynamic-reverse/", UriKind.Absolute);
        var source = new Source();
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = new UserConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(Target.ValueProperty, new TargetValue(Edited));
        expression.UpdateSource();

        await Assert.That(source.Value.Text).IsEqualTo(Edited);
        await Assert.That(ReverseContexts.Count).IsEqualTo(1);
        await Assert.That(ReverseContexts[0].Context).IsNotNull();
        await Assert.That(ReverseContexts[0].BaseUri).IsEqualTo(uri);
    }

    /// <summary>Assignable values and binding sentinels bypass implicit conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssignableAndSentinelResultsBypassImplicitConversion()
    {
        ForwardContexts.Clear();
        var source = new Source();
        var direct = new TargetValue("direct");
        var fallback = new TargetValue("fallback");
        var converter = new UserConverter { Result = direct };
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = converter,
            FallbackValue = fallback,
        });

        await Assert.That(target.Value).IsSameReferenceAs(direct);
        converter.Result = Binding.DoNothing;
        source.Change("do-nothing");
        await Assert.That(target.Value).IsSameReferenceAs(direct);
        converter.Result = DependencyProperty.UnsetValue;
        source.Change("unset");
        await Assert.That(target.Value).IsSameReferenceAs(fallback);
        await Assert.That(ForwardContexts.Count).IsEqualTo(0);
    }

    /// <summary>Dynamic setup first examines declared types, then the user result's runtime type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicConverterInitializesDeclaredTypesBeforeRuntimeTypes()
    {
        SetupTrace.Clear();
        var target = new SetupTarget();
        using var expression = target.SetBinding(SetupTarget.ValueProperty, new Binding(nameof(SetupSource.Value))
        {
            Source = new SetupSource(),
            Converter = new SetupUserConverter(),
        });

        await Assert.That(string.Join(",", SetupTrace)).IsEqualTo("user,declared-to,declared-from,target-to,target-from,runtime-to,runtime-from,runtime-convert");
        await Assert.That(target.Value).IsNotNull();
    }

    /// <summary>Declared types are initialized before formatting an incompatible user result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicConverterInitializesDeclaredTypesBeforeStringFormat()
    {
        SetupTrace.Clear();
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(SetupSource.Value))
        {
            Source = new SetupSource(),
            Converter = new FormatUserConverter(),
            StringFormat = "formatted: {0}",
        });

        await Assert.That(target.Text).IsEqualTo("formatted: runtime");
        await Assert.That(string.Join(",", SetupTrace)).IsEqualTo("format-user,declared-to,declared-from,format");
    }

    /// <summary>StringFormat formats DBNull returned by the user converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringFormatHandlesDatabaseNullUserResult()
    {
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(FaultSourceB.Value))
        {
            Source = new FaultSourceB(),
            Converter = new DatabaseNullForwardConverter(),
            StringFormat = "formatted: {0}",
        });

        await Assert.That(target.Text).IsEqualTo("formatted: ");
    }

    /// <summary>A converter that clears its binding prevents a subsequent implicit conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedUserConversionDoesNotInvokeDynamicConverter()
    {
        var source = new Source();
        var target = new Target();
        var converter = new UserConverter();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = converter,
        });
        ForwardContexts.Clear();
        converter.OnConvert = () => BindingOperations.ClearBinding(target, Target.ValueProperty);

        source.Change("retired");

        await Assert.That(ForwardContexts.Count).IsEqualTo(0);
        await Assert.That(target.Value).IsNull();
        await Assert.That(target.GetBindingExpression(Target.ValueProperty)).IsNull();
    }

    /// <summary>A reverse conversion exception reaches the filter and exception validation rule.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReverseDynamicConversionExceptionUsesExceptionValidation()
    {
        var source = new Source();
        var initial = source.Value;
        var target = new Target();
        Exception? filtered = null;
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = new UserConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            UpdateSourceExceptionFilter = (_, error) =>
            {
                filtered = error;
                return error;
            },
        });

        target.SetCurrentValue(Target.ValueProperty, new TargetValue("throw"));
        expression.UpdateSource();

        await Assert.That(filtered).IsSameReferenceAs(ReverseFailure);
        await Assert.That(expression.ValidationError).IsNotNull();
        await Assert.That(expression.ValidationError!.RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(expression.ValidationError.Exception).IsSameReferenceAs(ReverseFailure);
        await Assert.That(source.Value).IsSameReferenceAs(initial);
    }

    /// <summary>A null reverse result cannot update a non-nullable value type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullConvertBackDoesNotUpdateNonNullableSource()
    {
        var source = new NumberSource();
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, new Binding(nameof(NumberSource.Value))
        {
            Source = source,
            Converter = new NullBackConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(NumberTarget.ValueProperty, TwoConversions);
        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo(1);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateSourceError);
    }

    /// <summary>A null reverse result updates a nullable value type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullConvertBackUpdatesNullableSource()
    {
        var source = new NullableNumberSource();
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, new Binding(nameof(NullableNumberSource.Value))
        {
            Source = source,
            Converter = new NullBackConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(NumberTarget.ValueProperty, TwoConversions);
        expression.UpdateSource();

        await Assert.That(source.Value).IsNull();
    }

    /// <summary>DBNull from ConvertBack becomes null for a nullable CLR property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DatabaseNullConvertBackUpdatesNullableSourceWithNull()
    {
        var source = new NullableNumberSource();
        var target = new NumberTarget();
        using var expression = target.SetBinding(NumberTarget.ValueProperty, new Binding(nameof(NullableNumberSource.Value))
        {
            Source = source,
            Converter = new DatabaseNullBackConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(NumberTarget.ValueProperty, TwoConversions);
        expression.UpdateSource();

        await Assert.That(source.Value).IsNull();
    }

    /// <summary>DBNull from ConvertBack becomes null for a string CLR property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DatabaseNullConvertBackUpdatesStringSourceWithNull()
    {
        var source = new StringSource();
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(StringSource.Value))
        {
            Source = source,
            Converter = new DatabaseNullBackConverter(),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(TextBlock.TextProperty, Edited);
        expression.UpdateSource();

        await Assert.That(source.Value).IsNull();
    }

    /// <summary>A nullable DataRowView column receives DBNull for either null result.</summary>
    /// <param name="databaseNull">Whether the converter returns DBNull instead of null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullConvertBackUpdatesNullableDataRowWithDatabaseNull(bool databaseNull)
    {
        using var table = new DataTable();
        var column = table.Columns.Add("Name", typeof(string));
        column.AllowDBNull = true;
        _ = table.Rows.Add("initial");
        var row = table.DefaultView[0];
        var target = new TextBox();
        using var expression = target.SetBinding(TextBox.TextProperty, new Binding("[Name]")
        {
            Source = row,
            Converter = new DatabaseNullBackConverter(databaseNull),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(TextBox.TextProperty, Edited);
        expression.UpdateSource();

        await Assert.That(row["Name"]).IsSameReferenceAs(DBNull.Value);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
    }

    /// <summary>An exception while setting up declared types propagates and setup can be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredSetupExceptionPropagatesAndCanBeRetried()
    {
        SetDeclaredFailure(true);
        var target = new FaultTarget();
        try
        {
            await Assert.That(() => target.SetBinding(FaultTarget.ValueProperty, new Binding(nameof(FaultSourceA.Value))
            {
                Source = new FaultSourceA(),
                Converter = new FaultUserConverter(false),
            })).Throws<InvalidOperationException>();
            var expression = target.GetBindingExpression(FaultTarget.ValueProperty)!;
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
            await Assert.That(target.Value).IsNull();

            SetDeclaredFailure(false);
            expression.UpdateTarget();
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
            await Assert.That(target.Value).IsNull();
            target.InvalidateProperty(FaultTarget.ValueProperty);
            await Assert.That(target.Value).IsNotNull();
        }
        finally
        {
            SetDeclaredFailure(false);
            BindingOperations.ClearBinding(target, FaultTarget.ValueProperty);
        }
    }

    /// <summary>A runtime-type setup failure uses fallback and is retried on target update.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuntimeSetupExceptionUsesFallbackAndCanBeRetried()
    {
        SetRuntimeFailure(true);
        ResetRuntimeSetupCalls();
        var fallback = new FaultTargetValue();
        var target = new FaultTarget();
        try
        {
            using var expression = target.SetBinding(FaultTarget.ValueProperty, new Binding(nameof(FaultSourceB.Value))
            {
                Source = new FaultSourceB(),
                Converter = new FaultUserConverter(true),
                FallbackValue = fallback,
            });
            await Assert.That(target.Value).IsSameReferenceAs(fallback);
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
            await Assert.That(_runtimeSetupCalls).IsEqualTo(1);

            SetRuntimeFailure(false);
            expression.UpdateTarget();
            await Assert.That(_runtimeSetupCalls).IsEqualTo(TwoConversions);
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
            await Assert.That(target.Value).IsNotSameReferenceAs(fallback);
        }
        finally
        {
            SetRuntimeFailure(false);
        }
    }

    /// <summary>Sets the declared setup failure switch.</summary>
    /// <param name="fail">Whether setup should fail.</param>
    private static void SetDeclaredFailure(bool fail) => _failDeclaredSetup = fail;

    /// <summary>Sets the runtime setup failure switch.</summary>
    /// <param name="fail">Whether setup should fail.</param>
    private static void SetRuntimeFailure(bool fail) => _failRuntimeSetup = fail;

    /// <summary>Resets the runtime setup query count.</summary>
    private static void ResetRuntimeSetupCalls() => _runtimeSetupCalls = 0;

    /// <summary>The first declared source type for converter setup failure tests.</summary>
    [TypeConverter(typeof(FaultDeclaredConverter))]
    public sealed class FaultDeclaredA
    {
        /// <summary>Gets a marker for the declared value.</summary>
        public string Text => "declared-a";
    }

    /// <summary>The second declared source type for converter setup failure tests.</summary>
    [TypeConverter(typeof(FaultDeclaredConverter))]
    public sealed class FaultDeclaredB
    {
        /// <summary>Gets a marker for the declared value.</summary>
        public string Text => "declared-b";
    }

    /// <summary>The first runtime type for converter setup failure tests.</summary>
    [TypeConverter(typeof(FaultRuntimeConverter))]
    public sealed class FaultRuntimeA
    {
        /// <summary>Gets a marker for the runtime value.</summary>
        public string Text => "runtime-a";
    }

    /// <summary>The second runtime type for converter setup failure tests.</summary>
    [TypeConverter(typeof(FaultRuntimeConverter))]
    public sealed class FaultRuntimeB
    {
        /// <summary>Gets a marker for the runtime value.</summary>
        public string Text => "runtime-b";
    }

    /// <summary>The target type for converter setup failure tests.</summary>
    public sealed class FaultTargetValue
    {
        /// <summary>Gets a marker for the target value.</summary>
        public string Text => "target";
    }

    /// <summary>Optionally fails a declared-type capability query.</summary>
    public sealed class FaultDeclaredConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            _failDeclaredSetup ? throw new InvalidOperationException("declared setup") : false;
    }

    /// <summary>Optionally fails a runtime-type capability query.</summary>
    public sealed class FaultRuntimeConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            RecordRuntimeSetupCall();
            if (_failRuntimeSetup)
            {
                throw new InvalidOperationException("runtime setup");
            }

            return destinationType == typeof(FaultTargetValue);
        }

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => new FaultTargetValue();

        /// <summary>Records a runtime setup query.</summary>
        private static void RecordRuntimeSetupCall() => _runtimeSetupCalls++;
    }

    /// <summary>Converts the user converter's forward result to the target type.</summary>
    public sealed class IntermediateConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            RecordIntermediateQuery();
            return destinationType == typeof(TargetValue);
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            RecordIntermediateQuery();
            return sourceType == typeof(TargetValue);
        }

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            ForwardContexts.Add((context, (context?.GetService(typeof(IUriContext)) as IUriContext)?.BaseUri));
            return new TargetValue(((Intermediate)value!).Text);
        }

        /// <summary>Records an intermediate converter query.</summary>
        private static void RecordIntermediateQuery() => _intermediateQueries++;
    }

    /// <summary>Converts the user converter's reverse result to the declared source type.</summary>
    public sealed class SourceValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(ReverseIntermediate);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(ReverseIntermediate);

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            ReverseContexts.Add((context, (context?.GetService(typeof(IUriContext)) as IUriContext)?.BaseUri));
            var text = ((ReverseIntermediate)value).Text;
            if (text != "throw")
            {
                return new SourceValue(text);
            }

            throw ReverseFailure;
        }
    }

    /// <summary>The declared source type for setup tracing.</summary>
    [TypeConverter(typeof(DeclaredValueConverter))]
    public sealed class DeclaredValue
    {
        /// <summary>Gets a marker for the declared value.</summary>
        public string Text => "declared";
    }

    /// <summary>The runtime type returned by the setup test's user converter.</summary>
    [TypeConverter(typeof(RuntimeValueConverter))]
    public sealed class RuntimeValue
    {
        /// <summary>Gets a marker for the runtime value.</summary>
        public string Text => "runtime";
    }

    /// <summary>The target type for setup tracing.</summary>
    [TypeConverter(typeof(SetupTargetValueConverter))]
    public sealed class SetupTargetValue
    {
        /// <summary>Gets a marker for the target value.</summary>
        public string Text => "target";
    }

    /// <summary>Records capability checks for the declared source type.</summary>
    public sealed class DeclaredValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            SetupTrace.Add("declared-to");
            return false;
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            SetupTrace.Add("declared-from");
            return false;
        }
    }

    /// <summary>Records capability checks for the declared target type.</summary>
    public sealed class SetupTargetValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            SetupTrace.Add("target-to");
            return false;
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            SetupTrace.Add("target-from");
            return false;
        }
    }

    /// <summary>Records capability checks and conversion for the runtime result type.</summary>
    public sealed class RuntimeValueConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            SetupTrace.Add("runtime-to");
            return destinationType == typeof(SetupTargetValue);
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
        {
            SetupTrace.Add("runtime-from");
            return false;
        }

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            SetupTrace.Add("runtime-convert");
            return new SetupTargetValue();
        }
    }

    /// <summary>Provides the first declared source value.</summary>
    private sealed class FaultSourceA
    {
        /// <summary>Gets the bound source value.</summary>
        public FaultDeclaredA Value { get; } = new();
    }

    /// <summary>Provides the second declared source value.</summary>
    private sealed class FaultSourceB
    {
        /// <summary>Gets the bound source value.</summary>
        public FaultDeclaredB Value { get; } = new();
    }

    /// <summary>Provides the target property for setup failures.</summary>
    private sealed class FaultTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(FaultTargetValue), typeof(FaultTarget));

        /// <summary>Gets the target value.</summary>
        public FaultTargetValue? Value => (FaultTargetValue?)GetValue(ValueProperty);
    }

    /// <summary>Returns either runtime type for setup failure tests.</summary>
    /// <param name="second">Whether to return the second runtime type.</param>
    private sealed class FaultUserConverter(bool second) : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => second ? new FaultRuntimeB() : new FaultRuntimeA();

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Provides a non-nullable numeric source.</summary>
    private sealed class NumberSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public int Value { get; set; } = 1;
    }

    /// <summary>Provides a nullable numeric source.</summary>
    private sealed class NullableNumberSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public int? Value { get; set; } = 1;
    }

    /// <summary>Provides a nullable string source.</summary>
    private sealed class StringSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public string? Value { get; set; } = "initial";
    }

    /// <summary>Provides a numeric dependency property.</summary>
    private sealed class NumberTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(NumberTarget));

        /// <summary>Gets the current value.</summary>
        public int Value => (int)GetValue(ValueProperty)!;
    }

    /// <summary>Returns null when converting back to a source.</summary>
    private sealed class NullBackConverter : IValueConverter
    {
        /// <inheritdoc />
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
    }

    /// <summary>Returns a database null when converting back to a source.</summary>
    /// <param name="databaseNull">Whether to return DBNull instead of null.</param>
    private sealed class DatabaseNullBackConverter(bool databaseNull = true) : IValueConverter
    {
        /// <inheritdoc />
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => databaseNull ? DBNull.Value : null;
    }

    /// <summary>Returns a database null when converting toward a target.</summary>
    private sealed class DatabaseNullForwardConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => DBNull.Value;

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Provides a typed notifying source.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value.</summary>
        public SourceValue Value { get; set; } = new("first");

        /// <summary>Changes the source and notifies the binding.</summary>
        /// <param name="text">The new marker.</param>
        public void Change(string text)
        {
            Value = new(text);
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Provides the typed target dependency property.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(TargetValue), typeof(Target));

        /// <summary>Gets the current target value.</summary>
        public TargetValue? Value => (TargetValue?)GetValue(ValueProperty);
    }

    /// <summary>Returns a different runtime type from the declared source type.</summary>
    private sealed class UserConverter : IValueConverter
    {
        /// <summary>Gets or sets an optional explicit forward result.</summary>
        public object? Result { get; set; }

        /// <summary>Gets or sets a callback invoked during conversion.</summary>
        public Action? OnConvert { get; set; }

        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            OnConvert?.Invoke();
            return Result ?? new Intermediate(((SourceValue)value!).Text);
        }

        /// <inheritdoc />
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => new ReverseIntermediate(((TargetValue)value!).Text);
    }

    /// <summary>Provides the declared source property for setup tracing.</summary>
    private sealed class SetupSource
    {
        /// <summary>Gets the declared source value.</summary>
        public DeclaredValue Value { get; } = new();
    }

    /// <summary>Provides the declared target property for setup tracing.</summary>
    private sealed class SetupTarget : FrameworkElement
    {
        /// <summary>Identifies the target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(SetupTargetValue), typeof(SetupTarget));

        /// <summary>Gets the converted value.</summary>
        public SetupTargetValue? Value => (SetupTargetValue?)GetValue(ValueProperty);
    }

    /// <summary>Records the user conversion before returning an incompatible type.</summary>
    private sealed class SetupUserConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            SetupTrace.Add("user");
            return new RuntimeValue();
        }

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Returns a formattable result incompatible with the target string.</summary>
    private sealed class FormatUserConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            SetupTrace.Add("format-user");
            return new FormatValue();
        }

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Records when string formatting reads the result.</summary>
    private sealed class FormatValue
    {
        /// <inheritdoc />
        public override string ToString()
        {
            SetupTrace.Add("format");
            return "runtime";
        }
    }

    /// <summary>The declared source value.</summary>
    /// <param name="Text">The value marker.</param>
    [TypeConverter(typeof(SourceValueConverter))]
    public sealed record SourceValue(string Text);

    /// <summary>The result of the user converter's forward conversion.</summary>
    /// <param name="Text">The value marker.</param>
    [TypeConverter(typeof(IntermediateConverter))]
    public sealed record Intermediate(string Text);

    /// <summary>The result of the user converter's reverse conversion.</summary>
    /// <param name="Text">The value marker.</param>
    public sealed record ReverseIntermediate(string Text);

    /// <summary>The declared target value.</summary>
    /// <param name="Text">The value marker.</param>
    public sealed record TargetValue(string Text);
}
