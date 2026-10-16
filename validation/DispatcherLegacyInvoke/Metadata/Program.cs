// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF.Validation.DispatcherLegacyInvoke.Metadata;

/// <summary>Compares only the public metadata of legacy dispatcher Invoke overloads.</summary>
[SuppressMessage("Performance", "PSH1100", Justification = "This one-shot metadata probe favors declarative comparison over hot-path optimization.")]
[SuppressMessage("StyleSharp", "SST1449", Justification = "The command-line probe emits its reviewable metadata receipt to stdout.")]
internal static class Program
{
    /// <summary>The exact official desktop reference set.</summary>
    private const string ReferenceDirectory = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";

    /// <summary>The matching core reference set.</summary>
    private const string CoreDirectory = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";

    /// <summary>The resolver's assembly file pattern.</summary>
    private const string AssemblyPattern = "*.dll";

    /// <summary>Prints canonical signatures and fails on any selected metadata difference.</summary>
    /// <returns>Zero for exact selected metadata parity.</returns>
    internal static int Main()
    {
        var expected = Read(ReferenceDirectory, "WindowsBase");
        var actual = Read(Path.GetFullPath("src/RPF.WindowsBase/bin/Release/net10.0"), "RPF.WindowsBase");
        Console.WriteLine("Public metadata only; no implementation bodies or private runtime injection.");
        Console.WriteLine("Reference: WindowsBase 10.0.13; product assembly: RPF.WindowsBase.");
        Console.WriteLine("Compiler NullableContextAttribute(0) is normalized: explicit oblivious context equals the reference's implicit oblivious context.");
        foreach (var signature in expected)
        {
            Console.WriteLine(signature);
        }

        var matches = expected.SequenceEqual(actual);
        Console.WriteLine($"Expected overloads: {expected.Length}; actual overloads: {actual.Length}; match: {matches}");
        foreach (var signature in actual.Except(expected))
        {
            Console.WriteLine($"Unexpected: {signature}");
        }

        return matches ? 0 : 1;
    }

    /// <summary>Reads the selected overload metadata without loading code for execution.</summary>
    /// <param name="directory">The assembly directory.</param>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The sorted public signatures.</returns>
    private static string[] Read(string directory, string assemblyName)
    {
        var paths = Directory.GetFiles(directory, AssemblyPattern).Concat(Directory.GetFiles(ReferenceDirectory, AssemblyPattern))
            .Concat(Directory.GetFiles(CoreDirectory, AssemblyPattern))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(static group => group.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(directory, $"{assemblyName}.dll")));
        var type = assembly.GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
        return type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(static method => method.Name == "Invoke" && method.GetParameters().Any(static parameter => parameter.ParameterType.FullName == "System.Delegate"))
            .Select(Signature).Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>Formats method flags, types, parameter names and attributes.</summary>
    /// <param name="method">The public method.</param>
    /// <returns>The normalized metadata signature.</returns>
    private static string Signature(MethodInfo method)
    {
        var parameters = method.GetParameters().Select(static parameter =>
            $"{parameter.ParameterType.FullName} {parameter.Name} [{parameter.Attributes}; {Attributes(parameter.GetCustomAttributesData())}]");
        return $"{method.Attributes}; {method.ReturnType.FullName} {method.Name}({string.Join(", ", parameters)}) [{Attributes(method.GetCustomAttributesData())}]";
    }

    /// <summary>Formats custom attribute types and their constructor values.</summary>
    /// <param name="attributes">The metadata attributes.</param>
    /// <returns>The sorted normalized attributes.</returns>
    private static string Attributes(IList<CustomAttributeData> attributes)
        => string.Join("; ", attributes.Where(static attribute =>
                attribute.AttributeType.FullName != "System.Runtime.CompilerServices.NullableContextAttribute" || !Equals(attribute.ConstructorArguments[0].Value, (byte)0))
            .Select(static attribute =>
            $"{attribute.AttributeType.FullName}({string.Join(", ", attribute.ConstructorArguments.Select(static argument => argument.Value))})").Order(StringComparer.Ordinal));
}
