using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Markup;
using ModifierKeysSerializerValidation;

public static class SerializerMatrix
{
    public static string Run()
    {
        var observations = new List<object>();
        void Observe(string operation, object? input, Func<object?> action)
        {
            try { var value = action(); observations.Add(new { operation, input, result = value?.ToString(), resultType = value?.GetType().FullName }); }
            catch(Exception error) { observations.Add(new { operation, input, failure = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName }); }
        }
        var context = new Context();
        foreach (var text in new string?[] { null, "", " ", "None", "ctrl", "Control", "Alt", "shift", "windows", "Win", "Ctrl+Alt+Shift+Windows", "Ctrl+Ctrl", "+Ctrl", "Ctrl+", "Ctrl++Alt", "Ctrl+Bad", "1", "bad", "Ctrl,Alt", "\tctrl \r\n", "SHİFT" })
        {
            Observe("CanRead", text, () => Calls.CanRead(text,context));
            Observe("Read", text, () => Calls.Read(text,context));
        }
        foreach(var number in new[] { -1, int.MinValue, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, int.MaxValue })
        {
            var value = (ModifierKeys)number;
            Observe("CanWrite", number, () => Calls.CanWrite(value,context));
            Observe("Write", number, () => Calls.Write(value,context));
        }
        foreach(var value in new object?[] { null, 1, "Ctrl", true, (short)1, new object() })
        {
            Observe("CanWrite:wrong", value?.ToString(), () => Calls.CanWrite(value,context));
            Observe("Write:wrong", value?.ToString(), () => Calls.Write(value,context));
        }
        Observe("Discover", null, () => Calls.Discover()?.GetType().FullName);
        Observe("Discover:property", null, () => ValueSerializer.GetSerializerFor(TypeDescriptor.GetProperties(typeof(Shortcut))[nameof(Shortcut.Modifiers)]!)?.GetType().FullName);
        var attr = typeof(ModifierKeys).GetCustomAttributesData().Single(a => a.AttributeType == typeof(ValueSerializerAttribute));
        Observe("AttributeCtor", null, () => attr.Constructor.GetParameters().Single().ParameterType.FullName);
        Observe("AttributeValue", null, () => ((Type)attr.ConstructorArguments.Single().Value!).FullName);
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var provider = new Provider();
            TypeDescriptor.AddProvider(provider,typeof(ModifierKeys));
            try
            {
                Observe("Provider:CanRead", null, () => Calls.CanRead(null,context));
                Observe("Provider:CanWrite", null, () => Calls.CanWrite((ModifierKeys)16,context));
                Observe("Provider:CanWrite:valid", null, () => Calls.CanWrite(ModifierKeys.Control,context));
                Observe("Provider:CanWrite:wrong", null, () => Calls.CanWrite("Ctrl",context));
                Observe("Provider:Read", null, () => Calls.Read("raw",context));
                Observe("Provider:ReadArguments", null, () => provider.Converter.Last);
                Observe("Provider:Write", null, () => Calls.Write("not enum",context));
                Observe("Provider:WriteArguments", null, () => provider.Converter.Last);
                provider.Converter.Throw = true;
                Observe("Provider:ReadThrows", null, () => Calls.Read(null,context));
                Observe("Provider:WriteThrows", null, () => Calls.Write(null,context));
            }
            finally { TypeDescriptor.RemoveProvider(provider,typeof(ModifierKeys)); }
            Observe("Provider:Restored", null, () => Calls.Write(ModifierKeys.Control,null));
        }
        finally { CultureInfo.CurrentCulture = original; }
        return JsonSerializer.Serialize(new { actor = typeof(ModifierKeysValueSerializer).Assembly.Location, caller = typeof(Calls).Assembly.Location, observations },new JsonSerializerOptions { WriteIndented = true });
    }
    public sealed class Shortcut { public ModifierKeys Modifiers { get; set; } }
    private sealed class Provider : TypeDescriptionProvider
    {
        public TrackingConverter Converter { get; } = new();
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new Descriptor(Converter);
    }
    private sealed class Descriptor(TrackingConverter converter) : CustomTypeDescriptor
    {
        public override TypeConverter GetConverter() => converter;
    }
    private sealed class TrackingConverter : TypeConverter
    {
        public string Last { get; private set; } = "";
        public bool Throw { get; set; }
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Last = $"context={context is null};culture={culture?.Name ?? "null"};value={value ?? "null"}";
            if(Throw) throw new InvalidOperationException("provider-read");
            return "provider-read";
        }
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            Last = $"context={context is null};culture={culture?.Name ?? "null"};value={value ?? "null"};destination={destinationType.FullName}";
            if(Throw) throw new InvalidOperationException("provider-write");
            return "provider-write";
        }
    }
    private sealed class Context : IValueSerializerContext
    {
        public IContainer? Container => throw new InvalidOperationException("context accessed");
        public object? Instance => throw new InvalidOperationException("context accessed");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("context accessed");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("context accessed");
        public void OnComponentChanged() => throw new InvalidOperationException("context accessed");
        public bool OnComponentChanging() => throw new InvalidOperationException("context accessed");
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("context accessed");
        public ValueSerializer? GetValueSerializerFor(Type type) => throw new InvalidOperationException("context accessed");
    }
}
