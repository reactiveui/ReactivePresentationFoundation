using System.ComponentModel;
using System.Globalization;
using System.Windows;

public static class Calls
{
    public static List<Row> Observe()
    {
        var converter = new DialogResultConverter();
        var rows = new List<Row>();
        Type?[] types = [null, typeof(string), typeof(bool), typeof(bool?), typeof(int), typeof(object), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        object?[] values = [null, true, false, "", "True", "false", "invalid", 0, new HostileValue()];
        foreach (ITypeDescriptorContext? context in new ITypeDescriptorContext?[] { null, new HostileContext() })
        {
            string label = context is null ? "null" : "hostile";
            foreach (var type in types)
            {
                Add("can-from:" + label + ":" + type?.FullName, () => converter.CanConvertFrom(context, type!));
                Add("can-to:" + label + ":" + type?.FullName, () => converter.CanConvertTo(context, type));
            }
            foreach (CultureInfo? culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR") })
            {
                for (int i = 0; i < values.Length; i++)
                {
                    var value = values[i];
                    Add("from:" + label + ":" + culture?.Name + ":" + i, () => converter.ConvertFrom(context, culture, value!));
                    foreach (var type in types) Add("to:" + label + ":" + culture?.Name + ":" + i + ":" + type?.FullName, () => converter.ConvertTo(context, culture, value, type!));
                }
            }
            Add("supported:" + label, () => converter.GetStandardValuesSupported(context));
            Add("exclusive:" + label, () => converter.GetStandardValuesExclusive(context));
            Add("values:" + label, () => converter.GetStandardValues(context));
            Add("properties-supported:" + label, () => converter.GetPropertiesSupported(context));
            Add("create-supported:" + label, () => converter.GetCreateInstanceSupported(context));
            for (int i = 0; i < values.Length; i++) { var value = values[i]; Add("valid:" + label + ":" + i, () => converter.IsValid(context, value)); }
        }
        Add("from-convenience", () => converter.ConvertFrom("true"));
        Add("from-string", () => converter.ConvertFromString("true"));
        Add("from-invariant", () => converter.ConvertFromInvariantString("true"));
        Add("to-convenience", () => converter.ConvertTo(true, typeof(string)));
        Add("to-string", () => converter.ConvertToString(true));
        Add("to-invariant", () => converter.ConvertToInvariantString(true));
        var property = TypeDescriptor.GetProperties(typeof(Host))[nameof(Host.Value)]!;
        Add("property-discovery", () => property.Converter.GetType().FullName);
        Add("property-can-from", () => property.Converter.CanConvertFrom(typeof(bool)));
        Add("property-from", () => property.Converter.ConvertFrom(true));
        Add("property-to", () => property.Converter.ConvertTo(false, typeof(string)));
        return rows;
        void Add(string name, Func<object?> action)
        {
            try { var result = action(); rows.Add(new(name, result?.GetType().FullName, result?.ToString(), null, null, null)); }
            catch (Exception ex) { rows.Add(new(name, null, null, ex.GetType().FullName, ex.Message, (ex as ArgumentException)?.ParamName)); }
        }
    }
}
public sealed record Row(string Name, string? ResultType, string? Result, string? ErrorType, string? Message, string? Parameter);
public sealed class Host { [TypeConverter(typeof(DialogResultConverter))] public bool? Value { get; set; } }
public sealed class HostileValue { public override string ToString() => throw new InvalidOperationException("Value must not be read."); }
public sealed class HostileContext : ITypeDescriptorContext
{
    public IContainer Container => throw new InvalidOperationException("Context must not be read.");
    public object Instance => throw new InvalidOperationException("Context must not be read.");
    public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Context must not be read.");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Context must not be read.");
    public void OnComponentChanged() => throw new InvalidOperationException("Context must not be read.");
    public bool OnComponentChanging() => throw new InvalidOperationException("Context must not be read.");
}
