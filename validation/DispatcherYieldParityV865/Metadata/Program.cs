// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Xml.Linq;

namespace RPF.Validation.DispatcherYieldParityV865.Metadata;

/// <summary>Compares the selected public signatures and records the canonical XML documentation.</summary>
[SuppressMessage("Performance", "PSH1100", Justification = "This one-shot metadata comparison favors readable declarative processing.")]
[SuppressMessage("StyleSharp", "SST1449", Justification = "The probe emits its reviewable metadata and documentation receipt to stdout.")]
internal static class Program
{
    /// <summary>The exact canonical Windows desktop reference directory.</summary>
    private const string ReferenceDirectory = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";

    /// <summary>The matching core reference directory.</summary>
    private const string CoreDirectory = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";

    /// <summary>The reference assembly file pattern.</summary>
    private const string AssemblyPattern = "*.dll";

    /// <summary>Prints public metadata and official XML, and fails on selected signature differences.</summary>
    /// <param name="args">Optional actor assembly directory.</param>
    /// <returns>Zero for normalized selected public metadata parity and passing comparator controls.</returns>
    internal static int Main(string[] args)
    {
        var controls = MetadataControls.Run(Signature);
        var expected = Read(ReferenceDirectory, "WindowsBase");
        var actual = Read(Path.GetFullPath(args.Length > 0 ? args[0] : "artifacts/dispatcher-yield-v865/actor"), "RPF.WindowsBase");
        Console.WriteLine("Public metadata and WindowsBase.xml only; no implementation bodies or private runtime injection.");
        Console.WriteLine("Canonical reference: Microsoft.WindowsDesktop.App.Ref 10.0.13, net10.0/WindowsBase.dll.");
        Console.WriteLine("Nullable encoding is recorded separately; effective public parameter and return nullability is compared.");
        foreach (var signature in expected)
        {
            Console.WriteLine(signature);
        }

        var matches = expected.SequenceEqual(actual);
        Console.WriteLine($"Expected signatures: {expected.Length}; actual signatures: {actual.Length}; match: {matches}");
        foreach (var signature in actual.Except(expected))
        {
            Console.WriteLine($"Unexpected: {signature}");
        }

        var document = XDocument.Load(Path.Combine(ReferenceDirectory, "WindowsBase.xml"));
        foreach (var member in document.Descendants("member").Where(static member =>
                     ((string?)member.Attribute("name"))?.Contains("DispatcherPriorityAwait", StringComparison.Ordinal) == true || ((string?)member.Attribute("name"))?.StartsWith("M:System.Windows.Threading.Dispatcher.Yield", StringComparison.Ordinal) == true))
        {
            Console.WriteLine(member.ToString(SaveOptions.DisableFormatting));
        }

        return controls && matches && expected.Length == 9 ? 0 : 1;
    }

    /// <summary>Loads selected public static metadata without executing implementation code.</summary>
    /// <param name="directory">The selected assembly directory.</param>
    /// <param name="assemblyName">The selected assembly name.</param>
    /// <returns>The sorted public method metadata.</returns>
    private static string[] Read(string directory, string assemblyName)
    {
        var paths = Directory.GetFiles(directory, AssemblyPattern).Concat(Directory.GetFiles(ReferenceDirectory, AssemblyPattern))
            .Concat(Directory.GetFiles(CoreDirectory, AssemblyPattern))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(static group => group.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(directory, $"{assemblyName}.dll")));
        var type = assembly.GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
        var rows = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(static method => method.Name is "Yield")
            .Select(Signature).ToList();
        foreach (var name in new[] { "DispatcherPriorityAwaitable", "DispatcherPriorityAwaiter" })
        {
            var selected = assembly.GetType("System.Windows.Threading." + name, throwOnError: true)!;
            MetadataSemantics.Record(selected);
            rows.Add($"TYPE {selected.FullName}; {MetadataSemantics.TypeFlags(selected)}; base={selected.BaseType?.FullName}; interfaces={string.Join(",", selected.GetInterfaces().Select(static item => item.FullName).Order(StringComparer.Ordinal))}; attributes={Attributes(selected.GetCustomAttributesData())}");
            rows.AddRange(selected.GetConstructors().Select(Signature));
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            rows.AddRange(selected.GetMethods(flags).Select(Signature));
            rows.AddRange(selected.GetProperties(flags).Select(Property));
            rows.AddRange(selected.GetFields(flags).Select(static field => $"FIELD {field.Name}; {field.FieldType.FullName}; {field.Attributes}; nullable={MetadataSemantics.Nullability(field.FieldType, field.GetCustomAttributesData(), field)}; {Attributes(field.GetCustomAttributesData())}"));
            rows.AddRange(selected.GetEvents(flags).Select(static item => $"EVENT {item.Name}; {item.EventHandlerType!.FullName}; {item.Attributes}; nullable={MetadataSemantics.Nullability(item.EventHandlerType!, item.GetCustomAttributesData(), item)}; {Attributes(item.GetCustomAttributesData())}"));
            rows.AddRange(selected.GetNestedTypes(BindingFlags.Public).Select(static nested => $"NESTED {nested.FullName}; {nested.Attributes}; {Attributes(nested.GetCustomAttributesData())}"));
        }

        return rows.Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>Formats method and return metadata plus parameter types, names, flags and attributes.</summary>
    /// <param name="method">The public method.</param>
    /// <returns>The normalized signature.</returns>
    private static string Signature(MethodBase method)
    {
        MetadataSemantics.Record(method);
        var result = method is MethodInfo info ? Parameter(info.ReturnParameter) : "constructor";
        var generic = method.IsGenericMethod ? string.Join(",", method.GetGenericArguments().Select(static argument =>
            $"{argument.Name}:{argument.GenericParameterAttributes}:{string.Join("+", argument.GetGenericParameterConstraints().Select(TypeName))}:{MetadataSemantics.Attributes(argument.GetCustomAttributesData(), raw: true)}")) : string.Empty;
        return $"{method.Attributes}; implementation={method.GetMethodImplementationFlags()}; convention={method.CallingConvention}; generic={generic}; {method.Name}({string.Join(",", method.GetParameters().Select(Parameter))}); return={result}; attributes={Attributes(method.GetCustomAttributesData())}";
    }

    /// <summary>Formats property flags, modifiers, index defaults and complete accessor declarations.</summary>
    /// <param name="property">The selected property.</param>
    /// <returns>The normalized property row.</returns>
    private static string Property(PropertyInfo property) =>
        $"PROPERTY {property.Name}; {TypeName(property.PropertyType)}; {property.Attributes}; required={string.Join(",", property.GetRequiredCustomModifiers().Select(TypeName))}; optional={string.Join(",", property.GetOptionalCustomModifiers().Select(TypeName))}; get={(property.GetMethod is { } getter ? Signature(getter) : "<none>")}; set={(property.SetMethod is { } setter ? Signature(setter) : "<none>")}; index={string.Join(",", property.GetIndexParameters().Select(Parameter))}; nullable={MetadataSemantics.Nullability(property.PropertyType, property.GetCustomAttributesData(), property)}; {Attributes(property.GetCustomAttributesData())}";

    /// <summary>Formats parameter and return defaults, modifiers, flags and attributes.</summary>
    /// <param name="parameter">The selected parameter.</param>
    /// <returns>The normalized parameter metadata.</returns>
    private static string Parameter(ParameterInfo parameter) =>
        $"{TypeName(parameter.ParameterType)} {parameter.Name}; flags={parameter.Attributes}; default={(parameter.HasDefaultValue ? Convert.ToString(parameter.RawDefaultValue, CultureInfo.InvariantCulture) : "<none>")}; required={string.Join(",", parameter.GetRequiredCustomModifiers().Select(TypeName))}; optional={string.Join(",", parameter.GetOptionalCustomModifiers().Select(TypeName))}; nullable={MetadataSemantics.Nullability(parameter)}; attributes={Attributes(parameter.GetCustomAttributesData())}";

    /// <summary>Preserves generic parameter and constructed type identity without assembly ownership.</summary>
    /// <param name="type">The selected metadata type.</param>
    /// <returns>The normalized type name.</returns>
    private static string TypeName(Type type) => type.IsGenericType
        ? type.GetGenericTypeDefinition().FullName + "<" + string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">"
        : type.FullName ?? type.Name;

    /// <summary>Formats non-nullability attributes; nullable encoding is logged and compared by effective type use.</summary>
    /// <param name="attributes">The metadata attributes.</param>
    /// <returns>The sorted normalized attributes.</returns>
    private static string Attributes(IList<CustomAttributeData> attributes)
        => MetadataSemantics.Attributes(attributes);
}
