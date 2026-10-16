using System.ComponentModel;
using System.Globalization;
using System.Windows;

public static class Calls
{
    public static List<Row> Observe()
    {
        var converter = new NullableBoolConverter();
        var rows = new List<Row>();
        foreach (ITypeDescriptorContext? context in new ITypeDescriptorContext?[] { null, new HostileContext() })
        {
            string label = context is null ? "null" : "hostile";
            Add("supported:" + label, () => converter.GetStandardValuesSupported(context));
            Add("exclusive:" + label, () => converter.GetStandardValuesExclusive(context));
            Add("values:" + label, () => Values(converter.GetStandardValues(context)));
        }
        Add("cached-instance", () => ReferenceEquals(converter.GetStandardValues(), converter.GetStandardValues()));
        Add("cached-between-instances", () => ReferenceEquals(converter.GetStandardValues(), new NullableBoolConverter().GetStandardValues()));
        var mainValues = converter.GetStandardValues();
        System.Collections.ICollection? firstThreadValues = null;
        RunThread(() => { firstThreadValues = converter.GetStandardValues(); Add("thread:values", () => Values(firstThreadValues!)); Add("thread:separate", () => !ReferenceEquals(mainValues, firstThreadValues)); Add("thread:shared-instances", () => ReferenceEquals(firstThreadValues, new NullableBoolConverter().GetStandardValues())); });
        RunThread(() => Add("second-thread:separate", () => !ReferenceEquals(firstThreadValues, converter.GetStandardValues())));
        Add("underlying", () => converter.UnderlyingType.FullName);
        Add("nullable", () => converter.NullableType.FullName);
        Add("underlying-converter", () => converter.UnderlyingTypeConverter.GetType().FullName);
        Type?[] types = [null, typeof(string), typeof(bool), typeof(bool?), typeof(int), typeof(object), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        foreach (var type in types)
        {
            Add("can-from:" + type?.FullName, () => converter.CanConvertFrom(null, type!));
            Add("can-to:" + type?.FullName, () => converter.CanConvertTo(null, type));
        }
        object?[] values = [null, true, false, "", "True", "false", " true ", "invalid", 0, new object()];
        for (int i = 0; i < values.Length; i++)
        {
            var value = values[i];
            Add("from:" + i, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
            foreach (var type in types) Add("to:" + i + ":" + type?.FullName, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
            Add("valid:" + i, () => converter.IsValid(null, value));
        }
        Add("property-discovery", () => TypeDescriptor.GetProperties(typeof(Host))[nameof(Host.Value)]!.Converter.GetType().FullName);
        Add("property-standard-values", () => Values(TypeDescriptor.GetProperties(typeof(Host))[nameof(Host.Value)]!.Converter.GetStandardValues()!));
        return rows;
        void Add(string name, Func<object?> action)
        {
            try { var result = action(); rows.Add(new(name, result?.GetType().FullName, result?.ToString(), null, null, null)); }
            catch (Exception ex) { rows.Add(new(name, null, null, ex.GetType().FullName, ex.Message, (ex as ArgumentException)?.ParamName)); }
        }
    }
    private static string Values(System.Collections.ICollection values) => string.Join("|", values.Cast<object?>().Select(v => v is null ? "<null>" : v.GetType().FullName + ":" + v));
    private static void RunThread(Action action) { Exception? failure = null; var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } }); thread.Start(); thread.Join(); if (failure is not null) throw failure; }
}
public sealed record Row(string Name, string? ResultType, string? Result, string? ErrorType, string? Message, string? Parameter);
public sealed class Host { [TypeConverter(typeof(NullableBoolConverter))] public bool? Value { get; set; } }
public sealed class HostileContext : ITypeDescriptorContext
{
    public IContainer Container => throw new InvalidOperationException("Context must not be read.");
    public object Instance => throw new InvalidOperationException("Context must not be read.");
    public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Context must not be read.");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Context must not be read.");
    public void OnComponentChanged() => throw new InvalidOperationException("Context must not be read.");
    public bool OnComponentChanging() => throw new InvalidOperationException("Context must not be read.");
}
