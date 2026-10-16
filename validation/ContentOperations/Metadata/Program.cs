// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

namespace RPF.Validation.ContentOperations.Metadata;

/// <summary>Reads public reference declarations without implementation inspection.</summary>
internal static class Program
{
    /// <summary>Formats reviewable metadata records.</summary>
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Captures the selected declaration.</summary>
    /// <param name="args">Reference, core, target, output and optional XML output paths.</param>
    [SuppressMessage("Performance", "PSH1100", Justification = "One-shot metadata serialization favors reviewable declarations.")]
    internal static void Main(string[] args)
    {
        const string AssemblyPattern = "*.dll";

        var reference = Path.GetFullPath(args[0]);

        var core = Path.GetFullPath(args[1]);

        var target = Path.GetFullPath(args[2]);

        var output = Path.GetFullPath(args[3]);

        var paths = new[] { target }.Concat(Directory.GetFiles(Path.GetDirectoryName(target)!, AssemblyPattern))
            .Concat(Directory.GetFiles(reference, AssemblyPattern)).Concat(Directory.GetFiles(core, AssemblyPattern))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(static group => group.First());

        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");

        var type = context.LoadFromAssemblyPath(target).GetType("System.Windows.ContentOperations", throwOnError: true)!;

        var nullable = new NullabilityInfoContext();

        var declaration = new
        {
            type.FullName,
            flags = type.Attributes.ToString(),
            baseType = type.BaseType!.FullName,
            attributes = type.GetCustomAttributesData().Where(static attribute => attribute.AttributeType.Namespace != "System.Runtime.CompilerServices")
                .Select(static attribute => attribute.ToString()).ToArray(),
            constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Select(static constructor => constructor.ToString()).ToArray(),
            methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .OrderBy(static method => method.Name, StringComparer.Ordinal).Select(method => new
            {
                method.Name,
                flags = method.Attributes.ToString(),
                returnType = method.ReturnType.FullName,
                returnReadNullability = nullable.Create(method.ReturnParameter).ReadState.ToString(),
                returnWriteNullability = nullable.Create(method.ReturnParameter).WriteState.ToString(),
                parameters = method.GetParameters().Select(parameter => new
                {
                    parameter.Name,
                    type = parameter.ParameterType.FullName,
                    flags = parameter.Attributes.ToString(),
                    parameter.HasDefaultValue,
                    readNullability = nullable.Create(parameter).ReadState.ToString(),
                    writeNullability = nullable.Create(parameter).WriteState.ToString(),
                }).ToArray(),
            }).ToArray(),
        };

        File.WriteAllText(output, JsonSerializer.Serialize(declaration, Options));

        if (args.Length <= 4)
        {
            return;
        }

        var selected = XDocument.Load(Path.Combine(reference, "PresentationCore.xml")).Descendants("member")
            .Where(static member => ((string)member.Attribute("name")!).Contains("System.Windows.ContentOperations", StringComparison.Ordinal));

        File.WriteAllText(args[4], new XElement("members", selected).ToString());
    }
}
