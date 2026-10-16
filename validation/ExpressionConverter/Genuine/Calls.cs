using System.ComponentModel;
using System.Globalization;
using System.Windows;

public static class Calls
{
    public static List<Row> Observe()
    {
        var converter = new ExpressionConverter();
        var rows = new List<Row>();
        Type?[] types = [null, typeof(string), typeof(object), typeof(int), typeof(Expression), typeof(ExpressionConverter), typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)];
        foreach (var type in types)
        {
            Add("from:" + type?.FullName, () => converter.CanConvertFrom(null, type!));
            Add("to:" + type?.FullName, () => converter.CanConvertTo(null, type!));
        }

        object?[] values = [null, "hello", "", 42, new object(), converter, new Hostile()];
        foreach (var value in values)
        {
            var label = value?.GetType().FullName + ":" + (value is string s ? s : "");
            Add("convert-from:" + label, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
            foreach (var type in types) Add("convert-to:" + label + ":" + type?.FullName, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        foreach (CultureInfo? culture in new CultureInfo?[] { null, CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("ar-SA") })
        {
            var context = new HostileContext();
            Add("context-from:" + culture?.Name, () => converter.CanConvertFrom(context, typeof(string)));
            Add("context-to:" + culture?.Name, () => converter.CanConvertTo(context, typeof(string)));
            Add("context-convert-from:" + culture?.Name, () => converter.ConvertFrom(context, culture, "value"));
            Add("context-convert-to:" + culture?.Name, () => converter.ConvertTo(context, culture, "value", typeof(string)));
        }
        Add("discovery", () => TypeDescriptor.GetConverter(typeof(Expression)).GetType().FullName);
        return rows;
        void Add(string name, Func<object?> action)
        {
            try { var result = action(); rows.Add(new(name, result?.GetType().FullName, result?.ToString(), null, null, null)); }
            catch (Exception ex) { rows.Add(new(name, null, null, ex.GetType().FullName, ex.Message, (ex as ArgumentException)?.ParamName)); }
        }
    }
}
public sealed record Row(string Name, string? ResultType, string? Result, string? ErrorType, string? Message, string? Parameter);

public sealed class Hostile
{
    public override string ToString() => throw new InvalidOperationException("Input must not be formatted.");
}
public sealed class HostileContext : ITypeDescriptorContext
{
    public IContainer Container => throw new InvalidOperationException("Context must not be read.");
    public object Instance => throw new InvalidOperationException("Context must not be read.");
    public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Context must not be read.");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Context must not be read.");
    public void OnComponentChanged() => throw new InvalidOperationException("Context must not be read.");
    public bool OnComponentChanging() => throw new InvalidOperationException("Context must not be read.");
}
