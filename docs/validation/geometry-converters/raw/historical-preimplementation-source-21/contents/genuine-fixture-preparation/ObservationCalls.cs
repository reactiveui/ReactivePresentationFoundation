// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;

namespace NameCompatibilityFixture;

/// <summary>Records unspecified policies without asserting compatibility from a successful observation call.</summary>
public static partial class KnownSignatureGaps
{
    public static int ObserveAcceptedTypesAndErrors()
    {
        var records = new List<object>();
        Type[] sourceTypes = [typeof(string), typeof(double), typeof(float), typeof(decimal), typeof(byte), typeof(short), typeof(int), typeof(long), typeof(bool), typeof(object), typeof(InstanceDescriptor)];
        Type[] targetTypes = [typeof(string), typeof(InstanceDescriptor), typeof(object), typeof(double), typeof(Thickness), typeof(CornerRadius)];
        object?[] sources = [null, 1d, 1f, 1m, (byte)1, (short)1, 1, 1L, true, new object(), "", "1,2,3", "1,2,3,4,5", "-1", "NaN", "Infinity", "1e309", "1IN", "1 px", "1in", "1 2 3 4", "1,,2"];
        foreach (var converter in Converters())
        {
            foreach (var sourceType in sourceTypes)
                records.Add(new { converter = converter.GetType().FullName, operation = "CanConvertFrom", sourceType = sourceType.FullName, outcome = Capture(() => converter.CanConvertFrom(sourceType)) });
            foreach (var targetType in targetTypes)
                records.Add(new { converter = converter.GetType().FullName, operation = "CanConvertTo", targetType = targetType.FullName, outcome = Capture(() => converter.CanConvertTo(targetType)) });
            foreach (var source in sources)
                records.Add(new { converter = converter.GetType().FullName, operation = "ConvertFrom", source = Describe(source), outcome = Capture(() => converter.ConvertFrom(null, CultureInfo.InvariantCulture, source!)) });
            object geometry = converter is ThicknessConverter ? new Thickness(1, 2, 3, 4) : new CornerRadius(1, 2, 3, 4);
            foreach (var targetType in targetTypes)
                records.Add(new { converter = converter.GetType().FullName, operation = "ConvertTo", targetType = targetType.FullName, outcome = Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, geometry, targetType)) });
            records.Add(new { converter = converter.GetType().FullName, operation = "ConvertToNullValue", outcome = Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string))) });
            records.Add(new { converter = converter.GetType().FullName, operation = "ConvertToWrongValueType", outcome = Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new object(), typeof(string))) });
            records.Add(new { converter = converter.GetType().FullName, operation = "ConvertToNullDestination", outcome = Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, geometry, null!)) });
            records.Add(new { converter = converter.GetType().FullName, operation = "CanConvertFromNullType", outcome = Capture(() => converter.CanConvertFrom(null!)) });
            records.Add(new { converter = converter.GetType().FullName, operation = "CanConvertToNullType", outcome = Capture(() => converter.CanConvertTo(null!)) });
        }
        Report(nameof(ObserveAcceptedTypesAndErrors), records);
        return Success;
    }

    public static int ObserveCulturesSeparatorsAndContext()
    {
        var records = new List<object>();
        var custom = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        custom.TextInfo.ListSeparator = "|";
        var customDecimal = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        customDecimal.NumberFormat.NumberDecimalSeparator = "^";
        customDecimal.TextInfo.ListSeparator = ";";
        CultureInfo[] cultures = [CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("de-DE"), CultureInfo.GetCultureInfo("fr-FR"), custom, customDecimal];
        string[] sources = ["1.5,2.5,3.5,4.5", "1,5;2,5;3,5;4,5", "1.5|2.5|3.5|4.5", "1^5;2^5;3^5;4^5", "1 2 3 4", " 1, 2,3 ,4 "];
        foreach (var converter in Converters())
        foreach (var culture in cultures)
        {
            foreach (var source in sources)
            {
                var context = new RecordingContext();
                var result = Capture(() => converter.ConvertFrom(context, culture, source));
                records.Add(new { converter = converter.GetType().FullName, culture = culture.Name, decimalSeparator = culture.NumberFormat.NumberDecimalSeparator, listSeparator = culture.TextInfo.ListSeparator, source, outcome = result, context = context.Snapshot() });
            }
            object geometry = converter is ThicknessConverter ? new Thickness(1.5, 2.5, 3.5, 4.5) : new CornerRadius(1.5, 2.5, 3.5, 4.5);
            records.Add(new { converter = converter.GetType().FullName, culture = culture.Name, decimalSeparator = culture.NumberFormat.NumberDecimalSeparator, listSeparator = culture.TextInfo.ListSeparator, operation = "ConvertToString", outcome = Capture(() => converter.ConvertTo(null, culture, geometry, typeof(string))) });
        }
        Report(nameof(ObserveCulturesSeparatorsAndContext), records);
        return Success;
    }

    public static int ObserveNullCultureConvenienceCalls()
    {
        var records = new List<object>();
        var previous = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("de-DE") })
            {
                CultureInfo.CurrentCulture = culture;
                foreach (var converter in Converters())
                {
                    foreach (var source in new[] { "1.5,2.5,3.5,4.5", "1,5;2,5;3,5;4,5" })
                        records.Add(new { converter = converter.GetType().FullName, culture = culture.Name, source, operation = "ConvertFromStringNullCulture", outcome = Capture(() => converter.ConvertFromString(null, null, source)) });
                    object geometry = converter is ThicknessConverter ? new Thickness(1.5) : new CornerRadius(1.5);
                    records.Add(new { converter = converter.GetType().FullName, culture = culture.Name, operation = "ConvertToStringNullCulture", outcome = Capture(() => converter.ConvertToString(null, null, geometry)) });
                }
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
        Report(nameof(ObserveNullCultureConvenienceCalls), records);
        return Success;
    }

    private static TypeConverter[] Converters() => [new ThicknessConverter(), new CornerRadiusConverter()];
    private static object Capture(Func<object?> action)
    {
        try { return new { success = true, value = Describe(action()) }; }
        catch (Exception error) { return new { success = false, type = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName, message = error.Message }; }
    }

    private static object Describe(object? value) => value switch
    {
        Thickness t => new { type = typeof(Thickness).FullName, components = new[] { t.Left, t.Top, t.Right, t.Bottom } },
        CornerRadius r => new { type = typeof(CornerRadius).FullName, components = new[] { r.TopLeft, r.TopRight, r.BottomRight, r.BottomLeft } },
        InstanceDescriptor descriptor => new { type = typeof(InstanceDescriptor).FullName, member = descriptor.MemberInfo?.Name, owner = descriptor.MemberInfo?.DeclaringType?.FullName },
        null => new { type = (string?)null },
        _ => new { type = value.GetType().FullName, text = Convert.ToString(value, CultureInfo.InvariantCulture) },
    };

    private static void Report(string method, object value)
    {
        var directory = Environment.GetEnvironmentVariable("RPF_CONVERTER_REPORT_DIRECTORY") ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, method + ".json"), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals }));
    }

    private sealed class RecordingContext : ITypeDescriptorContext
    {
        private readonly object _instance = new();
        private int _containerReads, _instanceReads, _descriptorReads, _serviceCalls, _changingCalls, _changedCalls;
        public IContainer? Container { get { _containerReads++; return null; } }
        public object Instance { get { _instanceReads++; return _instance; } }
        public PropertyDescriptor? PropertyDescriptor { get { _descriptorReads++; return null; } }
        public object? GetService(Type serviceType) { _serviceCalls++; return null; }
        public bool OnComponentChanging() { _changingCalls++; return true; }
        public void OnComponentChanged() => _changedCalls++;
        public object Snapshot() => new { containerReads = _containerReads, instanceReads = _instanceReads, descriptorReads = _descriptorReads, serviceCalls = _serviceCalls, changingCalls = _changingCalls, changedCalls = _changedCalls };
    }
}
