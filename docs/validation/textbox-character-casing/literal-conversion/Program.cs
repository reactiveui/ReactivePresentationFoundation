// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Controls;

namespace RPF.TextCasingConversionAudit;

/// <summary>Observes public reference declaration metadata and BCL enum conversion without WPF implementation code.</summary>
internal static class Program
{
    /// <summary>The reusable JSON output settings.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Emits declaration attributes and actual public BCL conversion outcomes.</summary>
    /// <param name="args">Reference PresentationFramework path and output JSON path.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ArgumentException("Expected reference DLL and output path.", nameof(args));
        }

        using var stream = File.OpenRead(args[0]);
        var referenceSha256 = System.Convert.ToHexStringLower(SHA256.HashData(stream));
        stream.Position = 0;
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var declarations = new List<object>();
        foreach (var handle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(handle);
            if (metadata.GetString(type.Namespace) != "System.Windows.Controls")
            {
                continue;
            }

            var name = metadata.GetString(type.Name);
            if (name == "CharacterCasing")
            {
                declarations.Add(new { type = name, attributes = Attributes(metadata, type.GetCustomAttributes()) });
            }

            if (name == "TextBox")
            {
                foreach (var propertyHandle in type.GetProperties())
                {
                    var property = metadata.GetPropertyDefinition(propertyHandle);
                    if (metadata.GetString(property.Name) == "CharacterCasing")
                    {
                        declarations.Add(new { type = "TextBox.CharacterCasing", attributes = Attributes(metadata, property.GetCustomAttributes()) });
                    }
                }
            }
        }

        var converter = TypeDescriptor.GetConverter(typeof(CharacterCasing));
        var explicitConverter = new EnumConverter(typeof(CharacterCasing));
        string[] inputs = ["Normal", "Lower", "Upper", "lower", "  Upper  ", "0", "1", "2", "01", "03", "+1", "-0", "3", "-1", "2147483648", "", " ", "Undefined", "Lower, Upper", "Normal, Upper", "Normal, Lower", "Lower, Lower", "0, 1", "0, 2", "1, 2"];
        var rows = inputs.Select(input => new { input, descriptor = Convert(converter, input), explicitEnumConverter = Convert(explicitConverter, input) }).ToArray();
        File.WriteAllText(args[1], JsonSerializer.Serialize(new
        {
            scope = "Public cached WPF reference declarations plus observable public BCL conversion of the independently authored RPF enum. No WPF execution or WPF implementation code.",
            referencePath = Path.GetFullPath(args[0]),
            referenceSha256,
            declarations,
            converterType = converter.GetType().AssemblyQualifiedName,
            actualEnumAssembly = typeof(CharacterCasing).Assembly.FullName,
            actualEnumPath = typeof(CharacterCasing).Assembly.Location,
            actualEnumSha256 = System.Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(CharacterCasing).Assembly.Location))),
            culture = CultureInfo.InvariantCulture.Name,
            rows,
        }, JsonOptions));
    }

    /// <summary>Records a public conversion result or its exact public exception type.</summary>
    /// <param name="converter">The actual BCL converter.</param>
    /// <param name="input">The source string.</param>
    /// <returns>The observable outcome.</returns>
    private static object Convert(TypeConverter converter, string input)
    {
        try
        {
            var value = (CharacterCasing)converter.ConvertFromInvariantString(input)!;
            return new { success = true, numeric = (int)value, name = value.ToString(), defined = Enum.IsDefined(value) };
        }
        catch (Exception error) when (error is FormatException or ArgumentException or NotSupportedException)
        {
            return new { success = false, exception = error.GetType().FullName, error.Message };
        }
    }

    /// <summary>Reads custom-attribute declaration type names from metadata only.</summary>
    /// <param name="metadata">The reference declaration reader.</param>
    /// <param name="handles">The declaration's custom attributes.</param>
    /// <returns>The attribute names without executing reference code.</returns>
    private static string[] Attributes(MetadataReader metadata, CustomAttributeHandleCollection handles)
    {
        var names = new List<string>();
        foreach (var handle in handles)
        {
            var attribute = metadata.GetCustomAttribute(handle);
            var declaringType = attribute.Constructor.Kind switch
            {
                HandleKind.MemberReference => metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent,
                HandleKind.MethodDefinition => metadata.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType(),
                _ => throw new InvalidOperationException("Unexpected attribute constructor metadata."),
            };
            if (declaringType.Kind == HandleKind.TypeReference)
            {
                var type = metadata.GetTypeReference((TypeReferenceHandle)declaringType);
                names.Add(metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name));
            }
            else if (declaringType.Kind == HandleKind.TypeDefinition)
            {
                var type = metadata.GetTypeDefinition((TypeDefinitionHandle)declaringType);
                names.Add(metadata.GetString(type.Namespace) + "." + metadata.GetString(type.Name));
            }
            else
            {
                throw new InvalidOperationException("Unexpected custom attribute declaring type.");
            }
        }

        return names.ToArray();
    }
}
