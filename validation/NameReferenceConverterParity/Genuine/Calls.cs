using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

public static class Calls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        var converter = new NameReferenceConverter();
        var trace = new List<string>();
        void Add(string name, Func<object?> action)
        {
            trace.Clear();
            string result;
            try { result = Describe(action()); }
            catch (Exception error) { result = "!" + error.GetType().FullName + "|" + (error is ArgumentException argument ? argument.ParamName : "") + "|" + error.Message; }
            rows.Add(name + "=" + result + "|trace:" + string.Join(";", trace));
        }
        var resolver = new Resolver(trace);
        var provider = new Provider(trace);
        var context = new Context(trace, resolver, provider);
        var missing = new Context(trace, null, null);
        var wrong = new Context(trace, new object(), new object());
        var throwing = new Context(trace, null, null) { Throw = true };
        foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(int), typeof(InstanceDescriptor), typeof(NameReferenceConverter) })
        {
            foreach (var ctx in new ITypeDescriptorContext?[] { null, context, missing, wrong, throwing })
            {
                string label = (type?.FullName ?? "null") + ":" + (ctx is null ? "null" : ReferenceEquals(ctx, context) ? "service" : ReferenceEquals(ctx, missing) ? "missing" : ReferenceEquals(ctx, wrong) ? "wrong" : "throw");
                Add("can-from:" + label, () => converter.CanConvertFrom(ctx, type!));
                Add("can-to:" + label, () => converter.CanConvertTo(ctx, type));
            }
        }
        foreach (var pair in new[] { ("null", (ITypeDescriptorContext?)null), ("missing", (ITypeDescriptorContext?)missing), ("wrong", (ITypeDescriptorContext?)wrong), ("throw", (ITypeDescriptorContext?)throwing), ("service", (ITypeDescriptorContext?)context) })
        {
            foreach (object? value in new object?[] { null, "", "known", "unknown", " spaced ", 42, new Named("item"), new Hostile(), new InstanceDescriptor(typeof(string).GetConstructor(new[] { typeof(char), typeof(int) })!, new object[] { 'x', 2 }) })
            {
                string label = value is string text ? "string:" + text : value?.GetType().Name ?? "null";
                Add("from:" + pair.Item1 + ":" + label, () => converter.ConvertFrom(pair.Item2, CultureInfo.InvariantCulture, value!));
                foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(int), typeof(InstanceDescriptor) })
                    Add("to:" + pair.Item1 + ":" + label + ":" + (type?.Name ?? "null"), () => converter.ConvertTo(pair.Item2, CultureInfo.InvariantCulture, value, type!));
            }
        }
        foreach (bool available in new[] { false, true })
            foreach (bool initialized in new[] { false, true })
                foreach (object? resolved in new object?[] { null, new Named("resolved") })
                {
                    resolver.Available = available; resolver.Initialized = initialized; resolver.Result = resolved;
                    Add($"resolution:{available}:{initialized}:{resolved is null}", () => converter.ConvertFrom(context, null, "target"));
                }
        resolver.Result = null; resolver.Available = true;
        resolver.Token = null;
        Add("null-fixup", () => converter.ConvertFrom(context, null, "target"));
        resolver.Throw = "Resolve";
        Add("resolve-throws", () => converter.ConvertFrom(context, null, "target"));
        resolver.Throw = "Available";
        Add("availability-throws", () => converter.ConvertFrom(context, null, "target"));
        resolver.Throw = "Fixup";
        Add("fixup-throws", () => converter.ConvertFrom(context, null, "target"));
        provider.Name = null;
        Add("provider-null-name", () => converter.ConvertTo(context, null, new Named("item"), typeof(string)));
        provider.Name = "";
        Add("provider-empty-name", () => converter.ConvertTo(context, null, new Named("item"), typeof(string)));
        provider.Throw = true;
        Add("provider-throws", () => converter.ConvertTo(context, null, new Named("item"), typeof(string)));
        Add("provider-throws-null", () => converter.ConvertTo(context, null, null, typeof(string)));
        var discovered = TypeDescriptor.GetConverter(typeof(Consumer));
        Add("consumer-converter", () => discovered.GetType().FullName);
        resolver.Throw = null; resolver.Result = new Named("consumer-result");
        Add("consumer-forward", () => discovered.ConvertFrom(context, CultureInfo.GetCultureInfo("fr-FR"), "consumer"));
        provider.Throw = false; provider.Name = "consumer-name";
        Add("consumer-reverse", () => discovered.ConvertTo(context, null, new Consumer(), typeof(string)));
        return rows.ToArray();
    }
    private static string Describe(object? value) => value switch { null => "<null>", InstanceDescriptor d => "descriptor:" + Describe(d.Invoke()), _ => value.ToString()! };
    [TypeConverter(typeof(NameReferenceConverter))]
    public sealed class Consumer;
    public sealed record Named(string Name) { public override string ToString() => "named:" + Name; }
    public sealed class Hostile { public override string ToString() => throw new InvalidOperationException("ToString accessed"); }
    private sealed class Context(List<string> trace, object? resolver, object? provider) : ITypeDescriptorContext
    {
        public bool Throw { get; set; }
        public IContainer? Container => throw new InvalidOperationException("Container accessed");
        public object Instance => throw new InvalidOperationException("Instance accessed");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("PropertyDescriptor accessed");
        public object? GetService(Type serviceType) { trace.Add("service:" + serviceType.Name); if (Throw) throw new InvalidOperationException("service failed"); return serviceType == typeof(IXamlNameResolver) ? resolver : serviceType == typeof(IXamlNameProvider) ? provider : throw new InvalidOperationException("Unexpected service"); }
        public bool OnComponentChanging() => throw new InvalidOperationException("Changing accessed");
        public void OnComponentChanged() => throw new InvalidOperationException("Changed accessed");
    }
    private sealed class Resolver(List<string> trace) : IXamlNameResolver
    {
        public bool Available { get; set; } = true;
        public bool Initialized { get; set; }
        public object? Result { get; set; }
        public object? Token { get; set; } = new Named("fixup");
        public string? Throw { get; set; }
        public bool IsFixupTokenAvailable { get { trace.Add("available"); if (Throw == "Available") throw new InvalidOperationException("availability failed"); return Available; } }
        public event EventHandler OnNameScopeInitializationComplete { add => throw new InvalidOperationException("event accessed"); remove => throw new InvalidOperationException("event accessed"); }
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => throw new InvalidOperationException("enumeration accessed");
        public object? Resolve(string name) { trace.Add("resolve:" + name); if (Throw == "Resolve") throw new InvalidOperationException("resolve failed"); return Result; }
        public object? Resolve(string name, out bool isFullyInitialized) { trace.Add("resolve-out:" + name); if (Throw == "Resolve") throw new InvalidOperationException("resolve failed"); isFullyInitialized = Initialized; return Result; }
        public object? GetFixupToken(IEnumerable<string> names) { trace.Add("fixup:" + string.Join(",", names)); if (Throw == "Fixup") throw new InvalidOperationException("fixup failed"); return Token; }
        public object? GetFixupToken(IEnumerable<string> names, bool canAssignDirectly) { trace.Add("fixup-direct:" + canAssignDirectly + ":" + string.Join(",", names)); if (Throw == "Fixup") throw new InvalidOperationException("fixup failed"); return Token; }
    }
    private sealed class Provider(List<string> trace) : IXamlNameProvider
    {
        public string? Name { get; set; } = "provided";
        public bool Throw { get; set; }
        public string? GetName(object value) { trace.Add("name:" + (value is null ? "null" : value.GetType().Name)); if (Throw) throw new InvalidOperationException("name failed"); return Name; }
    }
}
