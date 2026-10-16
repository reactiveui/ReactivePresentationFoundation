using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Windows.Markup;

namespace TypeExtensionRuntimeDescriptorContracts;

// SAME physical source for genuine-reference and actual SDK builds.
public static class Calls
{
    public static int Control() => typeof(IXamlTypeResolver).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int Run()
    {
        var assembly = typeof(TypeExtension).Assembly;
        var owner = AssemblyLoadContext.GetLoadContext(assembly) ?? throw new InvalidOperationException();
        var prior = AssemblyLoadContext.CurrentContextualReflectionContext;
        using (owner.EnterContextualReflection())
        {
            if (!ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, owner)) return -1;
            if (typeof(TypeExtension).GetCustomAttribute<TypeForwardedFromAttribute>(inherit: false)?.AssemblyFullName
                    != "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35"
                || typeof(MarkupExtension).GetCustomAttribute<TypeForwardedFromAttribute>(inherit: false)?.AssemblyFullName
                    != "WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35") return -1;

            var converter = TypeDescriptor.GetConverter(typeof(TypeExtension));
            if (converter.GetType().Assembly != assembly || converter.GetType().FullName != "System.Windows.Markup.TypeExtensionConverter"
                || typeof(TypeExtension).GetCustomAttribute<TypeConverterAttribute>(inherit: false)?.ConverterTypeName != converter.GetType().AssemblyQualifiedName
                || converter.CanConvertFrom(typeof(string)) || !converter.CanConvertTo(typeof(InstanceDescriptor))) return -1;

            var extension = new DerivedExtension();
            var properties = TypeDescriptor.GetProperties(extension);
            var type = properties[nameof(TypeExtension.Type)] ?? throw new InvalidOperationException();
            var name = properties[nameof(TypeExtension.TypeName)] ?? throw new InvalidOperationException();
            if (type.IsReadOnly || name.IsReadOnly || type.Converter.GetType() != typeof(TypeConverter) || name.Converter is not StringConverter
                || type.Attributes.OfType<ConstructorArgumentAttribute>().SingleOrDefault()?.ArgumentName != "type"
                || name.Attributes.OfType<DesignerSerializationVisibilityAttribute>().SingleOrDefault()?.Visibility != DesignerSerializationVisibility.Hidden) return -1;
            if (!Descriptor(converter, extension, null)) return -1;
            name.SetValue(extension, "sample:Type");
            if (extension.Type is not null || extension.TypeName != "sample:Type" || !Descriptor(converter, extension, null)) return -1;
            type.SetValue(extension, typeof(Calls));
            if (extension.Type != typeof(Calls) || extension.TypeName is not null || !Descriptor(converter, extension, typeof(Calls))) return -1;
            if (TypeDescriptor.GetConverter(extension).GetType() != converter.GetType()) return -1;
        }

        return ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, prior) ? 31 : -1;
    }

    public static object? ForwardNullable(TypeExtension extension, IServiceProvider? provider) => extension.ProvideValue(serviceProvider: provider);
    public static void AssignNullable(TypeExtension extension, Type? type, string? name) { extension.Type = type; extension.TypeName = name; }

    private static bool Descriptor(TypeConverter converter, TypeExtension value, Type? expectedType)
    {
        if (converter.ConvertTo(value, typeof(InstanceDescriptor)) is not InstanceDescriptor descriptor
            || descriptor.MemberInfo is not ConstructorInfo { IsPublic: true } constructor || constructor.DeclaringType != typeof(TypeExtension)
            || constructor.GetParameters() is not [{ ParameterType: var parameterType }] || parameterType != typeof(Type)
            || !descriptor.IsComplete) return false;
        var arguments = new object?[descriptor.Arguments.Count];
        descriptor.Arguments.CopyTo(arguments, 0);
        return arguments is [var argument] && ReferenceEquals(argument, expectedType);
    }

    private sealed class DerivedExtension : TypeExtension;
}
