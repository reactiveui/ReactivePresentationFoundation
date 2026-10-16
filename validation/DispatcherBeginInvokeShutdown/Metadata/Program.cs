// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Xml.Linq;

namespace RPF.Validation.DispatcherBeginInvokeShutdown.Metadata;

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
    /// <returns>Zero for exact selected public metadata parity.</returns>
    internal static int Main()
    {
        var expected = Read(ReferenceDirectory, "WindowsBase");
        var actorDirectory = Environment.GetEnvironmentVariable("RPF_SHUTDOWN_ACTOR")
            ?? "validation/DispatcherBeginInvokeShutdown/Module/bin/Release/net10.0";
        var actual = Environment.GetCommandLineArgs().Contains("--reference-only")
            ? expected : Read(Path.GetFullPath(actorDirectory), "RPF.WindowsBase");
        Console.WriteLine("This gate reads public metadata and WindowsBase.xml without executing implementation bodies.");
        Console.WriteLine("Canonical reference: Microsoft.WindowsDesktop.App.Ref 10.0.13, net10.0/WindowsBase.dll.");
        Console.WriteLine("An explicit NullableContextAttribute(0) equals the reference's implicit oblivious context and is normalized.");
        Console.WriteLine("Effective NRT: DispatcherPriority is a nonnullable value type; void has no nullable value. Neither public position has reference-type nullability.");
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
                     (string?)member.Attribute("name") is "M:System.Windows.Threading.Dispatcher.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority)"))
        {
            Console.WriteLine(member.ToString(SaveOptions.DisableFormatting));
        }

        return matches && expected.Length == 1 ? 0 : 1;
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
        return type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(static method => method.Name is "BeginInvokeShutdown")
            .Select(Signature).Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>Formats method and return metadata plus parameter types, names, flags and attributes.</summary>
    /// <param name="method">The public method.</param>
    /// <returns>The normalized signature.</returns>
    private static string Signature(MethodInfo method)
    {
        var parameters = method.GetParameters().Select(static parameter =>
            $"{parameter.ParameterType.FullName} {parameter.Name} [{parameter.Attributes}; {Attributes(parameter.GetCustomAttributesData())}]");
        return $"{method.Attributes}; {method.ReturnType.FullName} {method.Name}({string.Join(", ", parameters)}) [{Attributes(method.GetCustomAttributesData())}]; "
            + $"return [{method.ReturnParameter.Attributes}; {Attributes(method.ReturnParameter.GetCustomAttributesData())}]";
    }

    /// <summary>Formats custom attributes with oblivious context normalization.</summary>
    /// <param name="attributes">The metadata attributes.</param>
    /// <returns>The sorted normalized attributes.</returns>
    private static string Attributes(IList<CustomAttributeData> attributes)
        => string.Join("; ", attributes.Where(static attribute =>
                attribute.AttributeType.FullName != "System.Runtime.CompilerServices.NullableContextAttribute" || !Equals(attribute.ConstructorArguments[0].Value, (byte)0))
            .Select(static attribute => $"{attribute.AttributeType.FullName}({string.Join(", ", attribute.ConstructorArguments.Select(static argument => argument.Value))})")
            .Order(StringComparer.Ordinal));
}
