using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

public static class ModifierKeysPublicMatrix
{
    public static string Run(string path)
    {
        path = Path.GetFullPath(path);
        var context = new AssemblyLoadContext("ModifierKeysPublicProbe", true);
        context.Resolving += (_, name) => File.Exists(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) : null;
        var assembly = context.LoadFromAssemblyPath(path);
        var observations = new List<object>();
        var type = assembly.GetType("System.Windows.Input.ModifierKeysConverter", true)!;
        var enumType = assembly.GetType("System.Windows.Input.ModifierKeys", true)!;
        var converter = (TypeConverter)Activator.CreateInstance(type)!;
        void Observe(string operation, object? input, Func<object?> call)
        {
            try { var result = call(); observations.Add(new { operation, input, result = result?.ToString(), resultType = result?.GetType().FullName }); }
            catch (Exception error) { observations.Add(new { operation, input, failure = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName }); }
        }
        foreach (var input in new object?[] { null, 1, "", " ", "None", "none", "ctrl", "control", "alt", "shift", "win", "windows", "cmd", "apple", "Control+Alt+Shift+Windows", "Ctrl+Ctrl", "Ctrl+", "+Ctrl", "Ctrl++Alt", "Ctrl+ +Alt", "Ctrl+None", "None+Ctrl", "None+", "1", "Ctrl,Alt", "bad", "Ctrl + Alt", " Ctrl + ALT ", "Ctrl+\0", "Ctrl+   ", "None+Bad" })
            Observe("ConvertFrom", input, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, input!));
        foreach (var input in new Type?[] { null, typeof(string), typeof(int), typeof(object), enumType })
        {
            Observe("CanConvertFrom", input?.FullName, () => converter.CanConvertFrom(null, input!));
            Observe("CanConvertTo:null-context", input?.FullName, () => converter.CanConvertTo(null, input));
        }
        for (var value = -1; value <= 17; value++)
        {
            var instance = Enum.ToObject(enumType, value);
            Observe("ConvertTo", value, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, instance, typeof(string)));
            Observe("CanConvertTo:context", value, () => converter.CanConvertTo(new Context(instance), typeof(string)));
        }
        foreach (var value in new object?[] { null, 1, "Ctrl", new object() })
        {
            Observe("ConvertTo:wrong", value?.ToString(), () => converter.ConvertTo(null, null, value, typeof(string)));
            Observe("CanConvertTo:wrong", value?.ToString(), () => converter.CanConvertTo(new Context(value), typeof(string)));
        }
        Observe("ConvertTo:null-destination", null, () => converter.ConvertTo(null, null, null, null!));
        Observe("ConvertTo:int", null, () => converter.ConvertTo(null, null, Enum.ToObject(enumType, 1), typeof(int)));
        return JsonSerializer.Serialize(new { path, assembly = assembly.FullName, observations }, new JsonSerializerOptions { WriteIndented = true });
    }
    private sealed class Context(object? instance) : ITypeDescriptorContext
    {
        public object? Instance => instance;
        public IContainer? Container => throw new InvalidOperationException();
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException();
        public object? GetService(Type serviceType) => throw new InvalidOperationException();
        public bool OnComponentChanging() => throw new InvalidOperationException();
        public void OnComponentChanged() => throw new InvalidOperationException();
    }
}
