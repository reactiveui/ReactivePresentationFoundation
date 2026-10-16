using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

public static class FontStretchPublicMatrix
{
    public static string Run(string actorPath)
    {
        var actor = Path.GetFullPath(actorPath);
        var load = new ActorContext(Path.GetDirectoryName(actor)!);
        var assembly = load.LoadFromAssemblyPath(actor);
        using var scope = load.EnterContextualReflection();
        var converter = (TypeConverter)Activator.CreateInstance(assembly.GetType("System.Windows.FontStretchConverter", true)!)!;
        var stretchType = assembly.GetType("System.Windows.FontStretch", true)!;
        var factory = stretchType.GetMethod("FromOpenTypeStretch")!;
        object Stretch(int width) => factory.Invoke(null, [width])!;
        var rows = new List<object>();
        void Add(string id, Func<object?> action)
        {
            try { rows.Add(new { id, result = Normalize(action()), error = (object?)null }); }
            catch (Exception error) { while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException; rows.Add(new { id, result = (object?)null, error = (object)new { type = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName, message = error.Message } }); }
        }
        object? Normalize(object? value)
        {
            if (value is null or string or bool or int) return value;
            if (value.GetType() == stretchType) return new { type = stretchType.FullName, width = stretchType.GetMethod("ToOpenTypeStretch")!.Invoke(value, null) };
            if (value is TypeConverter c) return c.GetType().FullName;
            if (value is InstanceDescriptor d) return new { type = "InstanceDescriptor", member = d.MemberInfo?.ToString(), declaringType = d.MemberInfo?.DeclaringType?.FullName, complete = d.IsComplete, arguments = d.Arguments.Cast<object?>().Select(Normalize).ToArray(), invoked = Normalize(d.Invoke()) };
            return new { type = value.GetType().FullName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
        }
        var unused = new UnusedContext();
        Type?[] types = [null, typeof(string), typeof(int), typeof(object), typeof(bool), typeof(InstanceDescriptor), stretchType];
        foreach (var type in types) { Add("can-from/" + type?.FullName, () => converter.CanConvertFrom(unused, type!)); Add("can-to/" + type?.FullName, () => converter.CanConvertTo(unused, type)); }
        object?[] values = [null, new object(), true, 0, 1, "", " ", "UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "Medium", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded", "normal", "NORMAL", "medium", "MEDIUM", " Normal ", "\tExpanded\r\n", "\u00a0Normal\u2003", "Normal\0", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "-1", "+3", "03", " 3 ", "3.0", "3,0", "2147483648", "-2147483649", "Regular", "Bold", "Extra Condensed", "Medıum", "MEDİUM", "\u200bExpanded", "plus3", "minus1", "٤", "４", new InstanceDescriptor(factory, new object[] { 5 })];
        var custom = (CultureInfo)CultureInfo.InvariantCulture.Clone(); custom.NumberFormat.PositiveSign = "plus"; custom.NumberFormat.NegativeSign = "minus";
        foreach (var culture in new CultureInfo?[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR"), custom, null })
        {
            var cultureName = ReferenceEquals(culture, custom) ? "custom" : culture?.Name ?? "null";
            for (var i = 0; i < values.Length; i++) { var value = values[i]; Add($"from/{cultureName}/{i}", () => converter.ConvertFrom(unused, culture, value!)); foreach (var destination in types) Add($"to-wrong/{cultureName}/{i}/{destination?.FullName}", () => converter.ConvertTo(unused, culture, value, destination!)); }
            for (var width = 1; width <= 9; width++) { var value = Stretch(width); foreach (var destination in types) Add($"to-width/{cultureName}/{width}/{destination?.FullName}", () => converter.ConvertTo(unused, culture, value, destination!)); }
        }
        Add("discovery", () => TypeDescriptor.GetConverter(stretchType));
        var previous = CultureInfo.CurrentCulture;
        try { CultureInfo.CurrentCulture = custom; Add("current-culture/plus3", () => converter.ConvertFrom(null, null, "plus3")); Add("current-culture/MEDIUM", () => converter.ConvertFrom(null, null, "MEDIUM")); }
        finally { CultureInfo.CurrentCulture = previous; }
        return JsonSerializer.Serialize(new { actor = new { path = actor, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor))), mvid = assembly.ManifestModule.ModuleVersionId }, rows }, new JsonSerializerOptions { WriteIndented = true });
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("FontStretchPublicProbe", true)
    {
        protected override Assembly? Load(AssemblyName name) { var candidate = Path.Combine(directory, name.Name + ".dll"); return File.Exists(candidate) && name.Name is not ("System.ComponentModel.TypeConverter" or "System.Runtime") ? LoadFromAssemblyPath(candidate) : null; }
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
