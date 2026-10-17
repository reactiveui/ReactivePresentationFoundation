// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Expectations follow retained public MIT WPF source guidance and BCL primitives.
// This is not a genuine-WPF behavior oracle. All canonical runtime cases were blocked.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Animation;

#nullable disable

internal static class Program
{
    private static readonly KeyTimeConverter Converter = new();
    private static readonly TypeConverter BaseConverter = new();
    private static int _assertions;

    private static int Main()
    {
        try
        {
            ContractShape();
            FactoriesAndAccessors();
            EqualityAndHashing();
            ParsingAndFormatting();
            BaseDelegation();
            Descriptors();
            ConverterCallbacks();
            ResourceFormattingCallbacks();
            Console.WriteLine($"SOURCE-GUIDED ONLY: {_assertions} assertions passed; genuine runtime parity remains unobserved.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void ContractShape()
    {
        Check(Enum.GetUnderlyingType(typeof(KeyTimeType)) == typeof(byte), "byte enum");
        Check(Enum.GetValues<KeyTimeType>().SequenceEqual(new[] { KeyTimeType.Uniform, KeyTimeType.Percent, KeyTimeType.TimeSpan, KeyTimeType.Paced }), "enum values");
        Check(typeof(KeyTime).GetInterfaces().SequenceEqual(new[] { typeof(IEquatable<KeyTime>) }), "sole interface");
        Check(!typeof(KeyTime).CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"), "nonreadonly struct");
        Check(!typeof(KeyTimeConverter).IsSealed, "unsealed converter");
        Check(typeof(KeyTimeConverter).BaseType == typeof(TypeConverter), "converter base");
        Check(typeof(KeyTimeConverter).GetConstructor(Type.EmptyTypes) is not null, "converter constructor");
        var attribute = typeof(KeyTime).CustomAttributes.Single(item => item.AttributeType == typeof(TypeConverterAttribute));
        Check(attribute.Constructor.GetParameters().Single().ParameterType == typeof(Type), "TypeConverter Type constructor");
        Check((Type)attribute.ConstructorArguments.Single().Value == typeof(KeyTimeConverter), "attached converter identity");
        Check(!typeof(KeyTime).CustomAttributes.Any(item => item.AttributeType.Name == "ValueSerializerAttribute"), "no attached serializer");
        var expectedNames = new Dictionary<string, string[]>
        {
            [nameof(KeyTimeConverter.CanConvertFrom)] = ["typeDescriptorContext", "type"],
            [nameof(KeyTimeConverter.CanConvertTo)] = ["typeDescriptorContext", "type"],
            [nameof(KeyTimeConverter.ConvertFrom)] = ["typeDescriptorContext", "cultureInfo", "value"],
            [nameof(KeyTimeConverter.ConvertTo)] = ["typeDescriptorContext", "cultureInfo", "value", "destinationType"],
        };
        foreach (var entry in expectedNames)
        {
            var method = typeof(KeyTimeConverter).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance).Single(item => item.Name == entry.Key);
            Check(method.GetParameters().Select(parameter => parameter.Name).SequenceEqual(entry.Value), $"names {entry.Key}");
        }
    }

    private static void FactoriesAndAccessors()
    {
        Check(default(KeyTime) == KeyTime.Uniform, "default Uniform");
        Check(KeyTime.Uniform.Type == KeyTimeType.Uniform, "Uniform tag");
        Check(KeyTime.Paced.Type == KeyTimeType.Paced, "Paced tag");
        foreach (var percent in new[] { 0.0, -0.0, double.Epsilon, 0.25, 1.0, double.NaN })
        {
            var keyTime = KeyTime.FromPercent(percent);
            Check(keyTime.Type == KeyTimeType.Percent, "percent tag");
            Check(BitConverter.DoubleToInt64Bits(keyTime.Percent) == BitConverter.DoubleToInt64Bits(percent), "factory preserves double bits");
            Throws<InvalidOperationException>(() => _ = keyTime.TimeSpan);
        }

        foreach (var span in new[] { TimeSpan.Zero, TimeSpan.FromTicks(1), TimeSpan.FromMilliseconds(2), TimeSpan.MaxValue })
        {
            var keyTime = KeyTime.FromTimeSpan(span);
            KeyTime implicitTime = span;
            Check(keyTime.Type == KeyTimeType.TimeSpan && keyTime.TimeSpan == span, "time span payload");
            Check(implicitTime == keyTime, "implicit time span");
            Throws<InvalidOperationException>(() => _ = keyTime.Percent);
        }

        foreach (var keyTime in new[] { KeyTime.Uniform, KeyTime.Paced })
        {
            Throws<InvalidOperationException>(() => _ = keyTime.Percent);
            Throws<InvalidOperationException>(() => _ = keyTime.TimeSpan);
        }

        foreach (var percent in new[] { -double.Epsilon, -1.0, 1.0000000000000002, double.NegativeInfinity, double.PositiveInfinity })
        {
            var error = Throws<ArgumentOutOfRangeException>(() => KeyTime.FromPercent(percent));
            Check(error.ParamName == "percent" && error.ActualValue is null, "percent range details");
            var expected = new ArgumentOutOfRangeException("percent", string.Format(CultureInfo.CurrentCulture, "'{0}' is not a valid Percent value for a KeyTime. The Percent value must be a number from 0.0 to 1.0.", percent));
            Check(error.Message == expected.Message, "percent resource message");
        }

        foreach (var span in new[] { TimeSpan.FromTicks(-1), TimeSpan.MinValue })
        {
            var error = Throws<ArgumentOutOfRangeException>(() => KeyTime.FromTimeSpan(span));
            Check(error.ParamName == "timeSpan" && error.ActualValue is null, "time span range details");
            var expected = new ArgumentOutOfRangeException("timeSpan", string.Format(CultureInfo.CurrentCulture, "Cannot create a KeyTime with the value '{0}' because it is less than zero.", span));
            Check(error.Message == expected.Message, "time span resource message");
            Throws<ArgumentOutOfRangeException>(() => { KeyTime implicitTime = span; _ = implicitTime; });
        }
    }

    private static void EqualityAndHashing()
    {
        var values = new[]
        {
            default(KeyTime), KeyTime.Uniform, KeyTime.Paced,
            KeyTime.FromPercent(0), KeyTime.FromPercent(-0.0), KeyTime.FromPercent(0.25), KeyTime.FromPercent(0.75),
            KeyTime.FromPercent(double.NaN), KeyTime.FromPercent(double.NaN),
            KeyTime.FromTimeSpan(TimeSpan.Zero), KeyTime.FromTimeSpan(TimeSpan.FromTicks(1)), KeyTime.FromTimeSpan(TimeSpan.MaxValue),
        };
        for (var first = 0; first < values.Length; first++)
        {
            var left = values[first];
            Check(!left.Equals((object)null) && !left.Equals("Uniform"), "foreign object equality");
            var expectedHash = left.Type switch
            {
                KeyTimeType.Percent => left.Percent.GetHashCode(),
                KeyTimeType.TimeSpan => left.TimeSpan.GetHashCode(),
                _ => ((byte)left.Type).GetHashCode(),
            };
            Check(left.GetHashCode() == expectedHash, "payload or byte hash");
            for (var second = 0; second < values.Length; second++)
            {
                var right = values[second];
                var expected = first switch
                {
                    0 or 1 => second is 0 or 1,
                    3 or 4 => second is 3 or 4,
                    7 or 8 => false,
                    _ => first == second,
                };
                Check(KeyTime.Equals(left, right) == expected, "static equality");
                Check(left.Equals(right) == expected, "typed equality");
                Check(((IEquatable<KeyTime>)left).Equals(right) == expected, "IEquatable equality");
                Check(left.Equals((object)right) == expected, "boxed equality");
                Check((left == right) == expected && (left != right) != expected, "equality operators");
                if (expected)
                {
                    Check(left.GetHashCode() == right.GetHashCode(), "equal hashes");
                }
            }
        }
    }

    private static void ParsingAndFormatting()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("de-DE"), CultureInfo.GetCultureInfo("ar-SA") })
            {
                CultureInfo.CurrentCulture = culture;
                foreach (var argumentCulture in new[] { culture, null })
                {
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, " \tUniform\r\n") == KeyTime.Uniform, "trimmed Uniform");
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, " Paced ") == KeyTime.Paced, "trimmed Paced");
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, "100%%") == KeyTime.FromPercent(1), "100 and repeated percent");
                    var zero = (KeyTime)Converter.ConvertFrom(null, argumentCulture, culture.NumberFormat.NegativeSign + "0%%% ");
                    Check(BitConverter.DoubleToInt64Bits(zero.Percent) == 0, "parsed zero normalized positive");
                    var doubleConverter = TypeDescriptor.GetConverter(typeof(double));
                    var input = (string)doubleConverter.ConvertTo(null, argumentCulture, 12.5, typeof(string));
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, input + "%%") == KeyTime.FromPercent(0.125), "localized numeric parse");
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, "1E2%") == KeyTime.FromPercent(1), "exponent parse");
                    var nan = (KeyTime)Converter.ConvertFrom(null, argumentCulture, culture.NumberFormat.NaNSymbol + "%");
                    Check(double.IsNaN(nan.Percent), "NaN parse");
                    var span = TimeSpan.FromTicks(123456789);
                    var spanConverter = TypeDescriptor.GetConverter(typeof(TimeSpan));
                    var spanText = (string)spanConverter.ConvertTo(null, argumentCulture, span, typeof(string));
                    Check((KeyTime)Converter.ConvertFrom(null, argumentCulture, spanText) == KeyTime.FromTimeSpan(span), "BCL time span parse");
                    foreach (var value in new[] { KeyTime.Uniform, KeyTime.Paced, KeyTime.FromPercent(0.125), KeyTime.FromPercent(double.NaN), KeyTime.FromTimeSpan(span), KeyTime.FromTimeSpan(TimeSpan.MaxValue) })
                    {
                        var expected = value.Type switch
                        {
                            KeyTimeType.Uniform => "Uniform",
                            KeyTimeType.Paced => "Paced",
                            KeyTimeType.Percent => (string)doubleConverter.ConvertTo(null, argumentCulture, value.Percent * 100, typeof(string)) + "%",
                            _ => (string)spanConverter.ConvertTo(null, argumentCulture, value.TimeSpan, typeof(string)),
                        };
                        Check((string)Converter.ConvertTo(null, argumentCulture, value, typeof(string)) == expected, "explicit conversion text");
                        if (argumentCulture is null)
                        {
                            Check(value.ToString() == expected, "ToString current culture");
                        }
                    }

                    foreach (var text in new[] { "", " \r\n\t" })
                    {
                        Throws<IndexOutOfRangeException>(() => Converter.ConvertFrom(null, argumentCulture, text));
                    }

                    foreach (var text in new[] { "%", "%%%%", "invalid%", "10% %" })
                    {
                        SameOutcome(() => doubleConverter.ConvertFrom(null, argumentCulture, text.Trim().TrimEnd('%')), () => Converter.ConvertFrom(null, argumentCulture, text));
                    }

                    foreach (var text in new[] { "uniform", "PACED", "bogus", "99:99:99" })
                    {
                        SameOutcome(() => spanConverter.ConvertFrom(null, argumentCulture, text), () => Converter.ConvertFrom(null, argumentCulture, text));
                    }

                    Throws<ArgumentOutOfRangeException>(() => Converter.ConvertFrom(null, argumentCulture, "101%"));
                    Throws<ArgumentOutOfRangeException>(() => Converter.ConvertFrom(null, argumentCulture, culture.NumberFormat.NegativeSign + "1%"));
                    Throws<ArgumentOutOfRangeException>(() => Converter.ConvertFrom(null, argumentCulture, "1E500%"));
                    Throws<ArgumentOutOfRangeException>(() => Converter.ConvertFrom(null, argumentCulture, "-00:00:01"));
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    private static void BaseDelegation()
    {
        var context = new ProbeContext();
        foreach (var type in new[] { typeof(string), typeof(InstanceDescriptor), typeof(int), typeof(TimeSpan), typeof(KeyTime), null })
        {
            Check(Converter.CanConvertFrom(context, type) == (type == typeof(string) || BaseConverter.CanConvertFrom(context, type)), "CanConvertFrom fallback");
            Check(Converter.CanConvertTo(context, type) == (type == typeof(string) || type == typeof(InstanceDescriptor) || BaseConverter.CanConvertTo(context, type)), "CanConvertTo fallback");
        }

        foreach (var value in new object[] { null, 1, TimeSpan.Zero, KeyTime.Uniform, new object() })
        {
            SameOutcome(() => BaseConverter.ConvertFrom(context, null, value), () => Converter.ConvertFrom(context, null, value));
            foreach (var destination in new[] { typeof(int), typeof(TimeSpan), null })
            {
                SameOutcome(() => BaseConverter.ConvertTo(context, null, value, destination), () => Converter.ConvertTo(context, null, value, destination));
            }
        }

        foreach (var value in new object[] { null, 42, new object() })
        {
            foreach (var destination in new[] { typeof(string), typeof(InstanceDescriptor) })
            {
                SameOutcome(() => BaseConverter.ConvertTo(context, null, value, destination), () => Converter.ConvertTo(context, null, value, destination));
            }
        }

        var descriptor = new InstanceDescriptor(typeof(string).GetMethod(nameof(string.Concat), [typeof(string), typeof(string)]), new[] { "de", "legated" });
        Check((string)Converter.ConvertFrom(context, null, descriptor) == "delegated", "ConvertFrom delegates arbitrary descriptor invocation");
    }

    private static void Descriptors()
    {
        foreach (var value in new[] { KeyTime.Uniform, KeyTime.Paced, KeyTime.FromPercent(0.25), KeyTime.FromPercent(-0.0), KeyTime.FromPercent(double.NaN), KeyTime.FromTimeSpan(TimeSpan.FromTicks(1)) })
        {
            var descriptor = (InstanceDescriptor)Converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor));
            Check(descriptor.IsComplete, "complete descriptor");
            Check(descriptor.MemberInfo.DeclaringType == typeof(KeyTime), "descriptor declaring type");
            var arguments = descriptor.Arguments.Cast<object>().ToArray();
            if (value.Type is KeyTimeType.Uniform or KeyTimeType.Paced)
            {
                Check(descriptor.MemberInfo is PropertyInfo property && property.Name == value.Type.ToString() && property.GetMethod.IsStatic, "static property descriptor");
                Check(arguments.Length == 0, "property descriptor arity");
            }
            else
            {
                Check(descriptor.MemberInfo is MethodInfo method && method.IsStatic && method.Name == (value.Type == KeyTimeType.Percent ? nameof(KeyTime.FromPercent) : nameof(KeyTime.FromTimeSpan)), "static factory descriptor");
                Check(arguments.Length == 1, "factory descriptor arity");
                if (value.Type == KeyTimeType.Percent)
                {
                    Check(arguments[0] is double number && BitConverter.DoubleToInt64Bits(number) == BitConverter.DoubleToInt64Bits(value.Percent), "exact double descriptor argument");
                }
                else
                {
                    Check(arguments[0] is TimeSpan span && span == value.TimeSpan, "exact span descriptor argument");
                }
            }

            SamePayload(value, (KeyTime)descriptor.Invoke(), "descriptor Invoke");
            SamePayload(value, (KeyTime)Converter.ConvertFrom(null, null, descriptor), "descriptor ConvertFrom base invocation");
        }
    }

    private static void ConverterCallbacks()
    {
        var context = new ProbeContext();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        foreach (var type in new[] { typeof(double), typeof(TimeSpan) })
        {
            var provider = new ProbeProvider(TypeDescriptor.GetProvider(type), TypeDescriptor.GetConverter(type));
            TypeDescriptor.AddProvider(provider, type);
            try
            {
                foreach (var argumentCulture in new[] { culture, null })
                {
                    var text = type == typeof(double) ? "25%%%" : "00:00:01";
                    var parsed = (KeyTime)Converter.ConvertFrom(context, argumentCulture, text);
                    Check(ReferenceEquals(provider.Converter.Context, context) && ReferenceEquals(provider.Converter.Culture, argumentCulture), "parse context and culture forwarded");
                    Check(Equals(provider.Converter.Input, type == typeof(double) ? "25" : text), "trimmed primitive input forwarded");
                    _ = Converter.ConvertTo(context, argumentCulture, parsed, typeof(string));
                    Check(ReferenceEquals(provider.Converter.Context, context) && ReferenceEquals(provider.Converter.Culture, argumentCulture), "format context and culture forwarded");
                    Check(provider.Converter.Destination == typeof(string), "primitive destination forwarded");
                    Check(Equals(provider.Converter.Input, type == typeof(double) ? (object)25.0 : TimeSpan.FromSeconds(1)), "primitive formatting payload forwarded");
                    if (type == typeof(double))
                    {
                        provider.Converter.OverrideFrom = 100.0;
                        Check((KeyTime)Converter.ConvertFrom(context, argumentCulture, "ignored%") == KeyTime.FromPercent(1), "registered converter parsing honored");
                        provider.Converter.OverrideFrom = null;
                        provider.Converter.OverrideTo = "custom";
                        Check((string)Converter.ConvertTo(context, argumentCulture, parsed, typeof(string)) == "custom%", "registered converter formatting honored");
                        provider.Converter.OverrideTo = null;
                    }
                    else
                    {
                        provider.Converter.OverrideFrom = TimeSpan.FromTicks(77);
                        Check((KeyTime)Converter.ConvertFrom(context, argumentCulture, "ignored") == KeyTime.FromTimeSpan(TimeSpan.FromTicks(77)), "registered span converter parsing honored");
                        provider.Converter.OverrideFrom = null;
                        provider.Converter.OverrideTo = "custom-span";
                        Check((string)Converter.ConvertTo(context, argumentCulture, parsed, typeof(string)) == "custom-span", "registered span converter formatting honored");
                        provider.Converter.OverrideTo = null;
                    }
                }
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, type);
            }
        }
    }

    private static void ResourceFormattingCallbacks()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var culture = new FormattingCulture();
        try
        {
            CultureInfo.CurrentCulture = culture;
            var percent = Throws<ArgumentOutOfRangeException>(() => KeyTime.FromPercent(2));
            Check(percent.Message.Contains("'custom-value'", StringComparison.Ordinal), "percent custom formatter used");
            var span = Throws<ArgumentOutOfRangeException>(() => KeyTime.FromTimeSpan(TimeSpan.FromTicks(-1)));
            Check(span.Message.Contains("'custom-value'", StringComparison.Ordinal), "span custom formatter used");
            Check(culture.Calls == 2, "resource callback count");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    private static void SamePayload(KeyTime expected, KeyTime actual, string label)
    {
        Check(expected.Type == actual.Type, label + " tag");
        if (expected.Type == KeyTimeType.Percent)
        {
            Check(BitConverter.DoubleToInt64Bits(expected.Percent) == BitConverter.DoubleToInt64Bits(actual.Percent), label + " percent bits");
        }
        else if (expected.Type == KeyTimeType.TimeSpan)
        {
            Check(expected.TimeSpan == actual.TimeSpan, label + " time span");
        }
    }

    private static void SameOutcome(Func<object> expectedAction, Func<object> actualAction)
    {
        object expected = null;
        Exception expectedError = null;
        try { expected = expectedAction(); }
        catch (Exception error) { expectedError = error; }
        if (expectedError is null)
        {
            Check(Equals(expected, actualAction()), "BCL delegation result");
            return;
        }

        Exception actualError = null;
        try { _ = actualAction(); }
        catch (Exception error) { actualError = error; }
        while (expectedError is not null)
        {
            Check(actualError is not null && actualError.GetType() == expectedError.GetType(), "BCL error type");
            // The converter name in NotSupportedException messages is intentionally contextual.
            if (expectedError is not NotSupportedException)
            {
                Check(actualError.Message == expectedError.Message, "BCL error message");
            }

            Check(actualError.HResult == expectedError.HResult, "BCL error HResult");
            if (expectedError is ArgumentException argument)
            {
                Check(((ArgumentException)actualError).ParamName == argument.ParamName, "BCL error parameter");
            }

            expectedError = expectedError.InnerException;
            actualError = actualError.InnerException;
        }

        Check(actualError is null, "BCL inner error depth");
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error)
        {
            Check(error.GetType() == typeof(T), "exact error type " + typeof(T).Name);
            return error;
        }

        throw new InvalidOperationException("Expected " + typeof(T).FullName);
    }

    private static void Check(bool condition, string label)
    {
        _assertions++;
        if (!condition)
        {
            throw new InvalidOperationException("Assertion failed: " + label);
        }
    }

    private sealed class ProbeContext : ITypeDescriptorContext
    {
        public IContainer Container => null;
        public object Instance => this;
        public PropertyDescriptor PropertyDescriptor => null;
        public object GetService(Type serviceType) => null;
        public void OnComponentChanged() { }
        public bool OnComponentChanging() => true;
    }

    private sealed class ProbeProvider(TypeDescriptionProvider parent, TypeConverter inner) : TypeDescriptionProvider(parent)
    {
        public ProbeConverter Converter { get; } = new(inner);
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance) => new ProbeDescriptor(base.GetTypeDescriptor(objectType, instance), Converter);
    }

    private sealed class ProbeDescriptor(ICustomTypeDescriptor parent, TypeConverter converter) : CustomTypeDescriptor(parent)
    {
        public override TypeConverter GetConverter() => converter;
    }

    private sealed class ProbeConverter(TypeConverter inner) : TypeConverter
    {
        public ITypeDescriptorContext Context { get; private set; }
        public CultureInfo Culture { get; private set; }
        public object Input { get; private set; }
        public Type Destination { get; private set; }
        public object OverrideFrom { get; set; }
        public object OverrideTo { get; set; }
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            Context = context;
            Culture = culture;
            Input = value;
            return OverrideFrom ?? inner.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            Context = context;
            Culture = culture;
            Input = value;
            Destination = destinationType;
            return OverrideTo ?? inner.ConvertTo(context, culture, value, destinationType);
        }
    }

    private sealed class FormattingCulture() : CultureInfo("en-US"), ICustomFormatter
    {
        public int Calls { get; private set; }
        public override object GetFormat(Type formatType) => formatType == typeof(ICustomFormatter) ? this : base.GetFormat(formatType);
        public string Format(string format, object arg, IFormatProvider formatProvider)
        {
            Calls++;
            return "custom-value";
        }
    }
}
