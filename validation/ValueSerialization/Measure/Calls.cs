// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Markup;

/// <summary>Runs allocation and CPU observations through public serialization contracts.</summary>
public static class RefreshAuthorityCalls
{
    private static object? _sink;

    public static object Measure(string name)
    {
        var probe = new BaseProbe();
        var context = new SelectionContext(probe);
        var descriptor = TypeDescriptor.GetProperties(typeof(Host))[nameof(Host.Value)] ?? throw new InvalidOperationException();
        Action operation = name switch
        {
            "construct" => () => _sink = new BaseProbe(),
            "capability" => () => { if (probe.CanConvertFromString("37", null)) throw new InvalidOperationException(); },
            "type-references" => () => _sink = probe.TypeReferences(null, null),
            "string-discovery" => () => _sink = ValueSerializer.GetSerializerFor(typeof(string)) ?? throw new InvalidOperationException("Missing string serializer."),
            "context-discovery" => () => _sink = ValueSerializer.GetSerializerFor(typeof(Parcel), context) ?? throw new InvalidOperationException("Missing context serializer."),
            "property-context" => () => _sink = ValueSerializer.GetSerializerFor(descriptor, context) ?? throw new InvalidOperationException("Missing property context serializer."),
            "attribute-discovery" => () => _sink = ValueSerializer.GetSerializerFor(typeof(Parcel)) ?? throw new InvalidOperationException("Missing attributed serializer."),
            "property-discovery" => () => _sink = ValueSerializer.GetSerializerFor(descriptor) ?? throw new InvalidOperationException("Missing property serializer."),
            "converter-discovery" => () => _sink = ValueSerializer.GetSerializerFor(typeof(Converted)) ?? throw new InvalidOperationException("Missing converter serializer."),
            "parse" => () => _sink = ParcelSerializer.Instance.ConvertFromString("37", null),
            "format" => () => _sink = ParcelSerializer.Instance.ConvertToString(Parcel.Instance, null),
            "positive-allocation" => () => _sink = new byte[4096],
            _ => throw new ArgumentException(name),
        };
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        operation();
        var coldTicks = Stopwatch.GetTimestamp() - start;
        var coldBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        for (var index = 0; index < 1024; index++) operation();
        var thread = Environment.CurrentManagedThreadId;
        before = GC.GetAllocatedBytesForCurrentThread();
        start = Stopwatch.GetTimestamp();
        for (var index = 0; index < 4096; index++) operation();
        var ticks = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, coldBytes, coldTicks, iterations = 4096, bytes, bytesPerOperation = bytes / 4096d, elapsedTicks = ticks, frequency = Stopwatch.Frequency,
            sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null };
    }

    private sealed class BaseProbe : ValueSerializer;

    [ValueSerializer(typeof(ParcelSerializer))]
    public sealed record Parcel(int Units)
    {
        public static Parcel Instance { get; } = new(37);
    }

    public class ParcelSerializer : ValueSerializer
    {
        public static ParcelSerializer Instance { get; } = new();
        public override object ConvertFromString(string? value, IValueSerializerContext? context) => new Parcel(int.Parse(value ?? throw new FormatException(), CultureInfo.InvariantCulture));
        public override string ConvertToString(object? value, IValueSerializerContext? context) => value is Parcel item ? item.Units.ToString(CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));
    }

    public sealed class Host
    {
        public Parcel Value { get; set; } = Parcel.Instance;
    }

    [TypeConverter(typeof(BothConverter))]
    public sealed record Converted(int Units);

    public class BothConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new Converted(int.Parse((string)value, culture));
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => value is Converted item ? item.Units.ToString(culture) : throw new InvalidOperationException();
    }

    private sealed class SelectionContext(ValueSerializer selected) : IValueSerializerContext
    {
        public IContainer? Container => null;
        public object? Instance => null;
        public PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType) => null;
        public void OnComponentChanged() { }
        public bool OnComponentChanging() => true;
        public ValueSerializer? GetValueSerializerFor(Type? type) => selected;
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? descriptor) => selected;
    }
}
