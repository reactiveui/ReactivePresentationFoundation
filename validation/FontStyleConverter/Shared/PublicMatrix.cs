using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class FontStylePublicMatrix
{
    public static string Run(string actorPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var load = new ActorContext(Path.GetDirectoryName(actor)!);
        var assembly = load.LoadFromAssemblyPath(actor);
        using var scope = load.EnterContextualReflection();
        var converter = (TypeConverter)Activator.CreateInstance(assembly.GetType("System.Windows.FontStyleConverter", true)!)!;
        var styleType = assembly.GetType("System.Windows.FontStyle", true)!;
        var stylesType = assembly.GetType("System.Windows.FontStyles", true)!;
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
            catch (Exception error)
            {
                while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException;
                rows.Add(new { id, result = (object?)null, error = (object)new { type = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName, message = error.Message } });
            }
        }
        object? Normalize(object? value)
        {
            if (value is null or string or bool) return value;
            if (value is TypeConverter c) return c.GetType().FullName;
            if (value is InstanceDescriptor d) return new { type = "InstanceDescriptor", member = d.MemberInfo?.Name, declaringType = d.MemberInfo?.DeclaringType?.FullName, complete = d.IsComplete, arguments = d.Arguments.Cast<object?>().Select(Normalize).ToArray(), invoked = Normalize(d.Invoke()) };
            return new { type = value.GetType().FullName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
        }
        var unused = new UnusedContext();
        Type?[] types = [null, typeof(string), typeof(int), typeof(object), typeof(bool), typeof(InstanceDescriptor), styleType];
        foreach (var type in types)
        {
            Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(unused, type!));
            Add("can-to/" + type?.FullName, () => converter.CanConvertTo(unused, type));
        }
        object?[] values = [null, new object(), true, 0, 1, "", "Normal", "normal", "NORMAL", "Italic", "italic", "ITALIC", "Oblique", "oblique", "OBLIQUE", " Normal ", "\tItalic\r\n", "\u00a0Oblique\u2003", "normal\0", "0", "1", "2", "3", "Regular", "Bold", "Oblique Italic", "İtalic", "Italıc", "\u200bItalic", new InstanceDescriptor(typeof(string).GetConstructor([typeof(char), typeof(int)]), new object[] { 'x', 3 })];
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR"), null })
        {
            var cultureName = culture?.Name ?? "null";
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i];
                Add($"from/{cultureName}/{i}", () => converter.ConvertFrom(unused, culture, value!));
                foreach (var destination in types) Add($"to-wrong/{cultureName}/{i}/{destination?.FullName}", () => converter.ConvertTo(unused, culture, value, destination!));
            }
            foreach (var name in new[] { "Normal", "Italic", "Oblique" })
            {
                foreach (var destination in types)
                {
                    Add($"to-style/{cultureName}/{name}/{destination?.FullName}", () => converter.ConvertTo(unused, culture, stylesType.GetProperty(name)!.GetValue(null), destination!));
                }
            }
        }
        Add("discovery", () => TypeDescriptor.GetConverter(styleType));
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Add("current-culture/ITALIC", () => converter.ConvertFrom(null, null, "ITALIC"));
            Add("current-culture/italic", () => converter.ConvertFrom(null, null, "italic"));
        }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("FontStylePublicProbe", true)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            var candidate = Path.Combine(directory, name.Name + ".dll");
            return File.Exists(candidate) && name.Name is not ("System.ComponentModel.TypeConverter" or "System.Runtime") ? LoadFromAssemblyPath(candidate) : null;
        }
    }
}
sealed class UnusedContext : ITypeDescriptorContext
{
    public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
    public object? Instance => throw new InvalidOperationException("Unexpected context access");
    public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
    public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
    public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
}
