using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

public static class Calls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        var converter = new TemplateKeyConverter();
        void Add(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + Describe(action())); }
            catch (Exception error) { rows.Add(name + "=!" + error.GetType().FullName + "|" + (error is ArgumentException argument ? argument.ParamName : "") + "|" + error.Message); }
        }
        foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(Type), typeof(TemplateKey), typeof(DataTemplateKey), typeof(InstanceDescriptor), typeof(int) })
        {
            string label = type?.FullName ?? "null";
            Add("from:" + label, () => converter.CanConvertFrom(null, type!));
            Add("to:" + label, () => converter.CanConvertTo(null, type));
        }
        foreach (object? value in new object?[] { null, "hello", 12, typeof(string), new DataTemplateKey(typeof(string)), new DataTemplateKey("hello"), new DataTemplateKey(), new ObjectKey("hello"), new NoObjectKey("hello"), new BadKey("hello"), new PrivateKey("hello") })
        {
            string label = value?.GetType().Name ?? "null";
            if (value is DataTemplateKey key) label += ":" + (key.DataType is Type ? "type" : key.DataType is null ? "null" : "string");
            Add("convert-from:" + label, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
            foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(InstanceDescriptor), typeof(int) })
                Add("convert-to:" + label + ":" + (type?.Name ?? "null"), () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        Add("from-descriptor-value", () => converter.ConvertFrom(new InstanceDescriptor(typeof(string).GetConstructor(new[] { typeof(char), typeof(int) })!, new object[] { 'x', 2 })));
        Add("null-culture", () => converter.ConvertTo(null, null, "hello", typeof(string)));
        Add("null-context-from", () => converter.ConvertFrom(null, null, "hello"));
        Add("hostile-source", () => converter.ConvertFrom(new Hostile()));
        Add("hostile-value", () => converter.ConvertTo(new Hostile(), typeof(string)));
        Add("descriptor-key", () => TypeDescriptor.GetConverter(new ObjectKey("hello")).GetType().FullName);
        Add("context-to", () => converter.CanConvertTo(new Context(), typeof(InstanceDescriptor)));
        Add("context-from", () => converter.CanConvertFrom(new Context(), typeof(string)));
        Add("context-convert", () => converter.ConvertTo(new Context(), CultureInfo.GetCultureInfo("fr-FR"), new ObjectKey("context"), typeof(InstanceDescriptor)));
        Add("descriptor-invoke", () => { var descriptor = (InstanceDescriptor)converter.ConvertTo(new ObjectKey("invoke"), typeof(InstanceDescriptor))!; return ((ObjectKey)descriptor.Invoke()!).DataType; });
        Add("type-descriptor", () => TypeDescriptor.GetConverter(new DataTemplateKey("hello")).GetType().FullName);
        return rows.ToArray();
    }
    private static string Describe(object? value) => value switch
    {
        null => "<null>",
        InstanceDescriptor descriptor => "InstanceDescriptor|" + descriptor.MemberInfo + "|" + string.Join(";", descriptor.Arguments.Cast<object?>().Select(Describe)) + "|" + descriptor.IsComplete,
        Type type => type.FullName!,
        _ => value.ToString()!
    };
    public sealed class ObjectKey(object value) : TemplateKey(TemplateType.DataTemplate, value);
    public sealed class NoObjectKey : TemplateKey { public NoObjectKey(string value) : base(TemplateType.DataTemplate, value) { } }
    public sealed class BadKey : TemplateKey { public BadKey(string value) : base(TemplateType.DataTemplate, value) { } public BadKey(object value) : base(TemplateType.DataTemplate, value) => throw new InvalidOperationException("Constructor should not execute"); }
    public sealed class PrivateKey : TemplateKey { public PrivateKey(string value) : base(TemplateType.DataTemplate, value) { } private PrivateKey(object value) : base(TemplateType.DataTemplate, value) { } }
    public sealed class Hostile { public override string ToString() => throw new InvalidOperationException("ToString accessed"); }
    private sealed class Context : ITypeDescriptorContext
    {
        public IContainer? Container => throw new InvalidOperationException("Context accessed");
        public object Instance => throw new InvalidOperationException("Context accessed");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Context accessed");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Context accessed");
        public bool OnComponentChanging() => throw new InvalidOperationException("Context accessed");
        public void OnComponentChanged() => throw new InvalidOperationException("Context accessed");
    }
}
