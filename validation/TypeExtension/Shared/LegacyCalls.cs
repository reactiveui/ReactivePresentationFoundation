using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Markup;

namespace TypeExtensionContracts;

public static class Calls
{
    public static int Control() => typeof(IXamlTypeResolver).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int Construction()
    {
        var empty = new TypeExtension();
        var named = new TypeExtension(typeName: "sample:Type");
        var typed = new TypeExtension(type: typeof(Calls));
        if (empty.Type is not null || empty.TypeName is not null || named.Type is not null || named.TypeName != "sample:Type"
            || typed.Type != typeof(Calls) || typed.TypeName is not null) return -1;
        return ReferenceEquals(typed.ProvideValue(serviceProvider: null), typeof(Calls)) ? 31 : -1;
    }

    public static int ServiceAndCache()
    {
        var first = new Resolver(typeof(string));
        var second = new Resolver(typeof(int));
        var extension = new TypeExtension(typeName: "sample:Type");
        if (!ReferenceEquals(extension.ProvideValue(serviceProvider: first), typeof(string)) || extension.Type != typeof(string)
            || extension.TypeName != "sample:Type" || !ReferenceEquals(extension.ProvideValue(serviceProvider: second), typeof(string))
            || first.Services != 1 || first.Resolutions != 1 || second.Services != 0 || second.Resolutions != 0
            || first.RequestedType != typeof(IXamlTypeResolver) || first.RequestedName != "sample:Type") return -1;
        extension.TypeName = "next:Type";
        if (extension.Type is not null || !ReferenceEquals(extension.ProvideValue(serviceProvider: second), typeof(int))
            || second.Services != 1 || second.Resolutions != 1 || second.RequestedName != "next:Type") return -1;
        extension.Type = typeof(double);
        return extension.TypeName is null && ReferenceEquals(extension.ProvideValue(serviceProvider: null), typeof(double)) ? 31 : -1;
    }

    public static int NullAndErrorIdentity()
    {
        if (!Rejects(() => new TypeExtension(typeName: null), "typeName") || !Rejects(() => new TypeExtension(type: null), "type")) return -1;
        var typed = new TypeExtension(type: typeof(string));
        if (!Rejects(() => typed.TypeName = null, "value") || typed.Type != typeof(string)
            || !Rejects(() => typed.Type = null, "value") || typed.Type != typeof(string)) return -1;
        var empty = new TypeExtension();
        try { empty.ProvideValue(serviceProvider: null); return -1; }
        catch (InvalidOperationException) { }
        var named = new TypeExtension(typeName: "sample:Type");
        if (!Rejects(() => named.ProvideValue(serviceProvider: null), "serviceProvider")) return -1;
        var expected = new InvalidOperationException("user-resolver");
        var resolver = new Resolver(typeof(string)) { Error = expected };
        try { named.ProvideValue(serviceProvider: resolver); return -1; }
        catch (Exception actual) { if (!ReferenceEquals(actual, expected)) return -1; }
        resolver.Error = null;
        return named.Type is null && ReferenceEquals(named.ProvideValue(resolver), typeof(string)) ? 31 : -1;
    }

    public static int CallbackAndDerivation()
    {
        var extension = new DerivedExtension { TypeName = "initial:Type" };
        var resolver = new Resolver(typeof(string));
        resolver.OnService = () => extension.TypeName = "changed:Type";
        resolver.OnResolve = () => extension.Type = typeof(double);
        var result = extension.ProvideValue(serviceProvider: resolver);
        return ReferenceEquals(result, typeof(string)) && extension.Type == typeof(string) && extension.TypeName is null
            && resolver.RequestedName == "changed:Type" && extension.Calls == 1 ? 31 : -1;
    }

    public static int Descriptors()
    {
        var extension = new TypeExtension();
        var properties = TypeDescriptor.GetProperties(extension);
        var type = properties["Type"] ?? throw new InvalidOperationException();
        var name = properties["TypeName"] ?? throw new InvalidOperationException();
        type.SetValue(extension, typeof(string));
        if (extension.Type != typeof(string) || type.GetValue(extension) is not Type stored || stored != typeof(string)) return -1;
        name.SetValue(extension, "sample:Type");
        if (extension.Type is not null || extension.TypeName != "sample:Type" || name.IsReadOnly || type.IsReadOnly) return -1;
        var argument = type.Attributes.OfType<ConstructorArgumentAttribute>().SingleOrDefault();
        var visibility = name.Attributes.OfType<DesignerSerializationVisibilityAttribute>().SingleOrDefault();
        var converter = TypeDescriptor.GetConverter(extension);
        return argument?.ArgumentName == "type" && visibility?.Visibility == DesignerSerializationVisibility.Hidden
            && converter.GetType() == typeof(TypeConverter) && !converter.CanConvertFrom(typeof(string)) ? 31 : -1;
    }

    public static object? ForwardNullable(TypeExtension extension, IServiceProvider? serviceProvider) => extension.ProvideValue(serviceProvider: serviceProvider);
    public static void AssignNullable(TypeExtension extension, Type? type, string? typeName) { extension.Type = type; extension.TypeName = typeName; }
    public static Type? ReadType(TypeExtension extension) => extension.Type;
    public static string? ReadName(TypeExtension extension) => extension.TypeName;

    private static bool Rejects(Action action, string parameter)
    {
        try { action(); return false; }
        catch (ArgumentNullException error) { return error.ParamName == parameter; }
    }

    private sealed class DerivedExtension : TypeExtension
    {
        public int Calls { get; private set; }
        public override object ProvideValue(IServiceProvider serviceProvider) { Calls++; return base.ProvideValue(serviceProvider: serviceProvider); }
    }

    private sealed class Resolver(Type result) : IServiceProvider, IXamlTypeResolver
    {
        public int Services { get; private set; }
        public int Resolutions { get; private set; }
        public Type? RequestedType { get; private set; }
        public string? RequestedName { get; private set; }
        public Exception? Error { get; set; }
        public Action? OnService { get; set; }
        public Action? OnResolve { get; set; }
        public object? GetService(Type serviceType)
        {
            Services++; RequestedType = serviceType; OnService?.Invoke();
            return serviceType == typeof(IXamlTypeResolver) ? this : null;
        }
        public Type Resolve(string qualifiedTypeName)
        {
            Resolutions++; RequestedName = qualifiedTypeName; OnResolve?.Invoke();
            if (Error is not null) throw Error;
            return result;
        }
    }
}
