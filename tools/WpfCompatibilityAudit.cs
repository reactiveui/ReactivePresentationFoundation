// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json.Nodes;
using RPF.Tools;

var referenceDirectory = args[0];

var portableDirectory = args[1];

var output = args[2];

var reference = Read(referenceDirectory);

var portable = Read(portableDirectory);

var controls = new JsonArray();

const string StatusKey = "status";

var names = new List<string>(reference.Keys);

names.Sort(StringComparer.Ordinal);

var missingCount = 0;

var partialCount = 0;

foreach (var name in names)
{
    var type = reference[name];
    if (!type.Public || !IsElement(name, reference, new(StringComparer.Ordinal)))
    {
        continue;
    }

    _ = portable.TryGetValue(name, out var candidate);
    var missing = new List<string>();
    foreach (var member in type.Members)
    {
        if (candidate?.Members.Contains(member) != true)
        {
            missing.Add(member);
        }
    }

    missing.Sort(StringComparer.Ordinal);
    if (candidate is null)
    {
        missingCount++;
    }
    else
    {
        partialCount++;
    }

    controls.Add((JsonNode)new JsonObject
    {
        [nameof(type)] = name,
        ["assembly"] = type.Assembly,
        ["abstract"] = type.Abstract,
        ["baseType"] = type.Base,
        [StatusKey] = candidate is null ? "missing" : "partial",
        ["referenceDeclaredPublicMemberCount"] = type.Members.Count,
        ["missingDeclaredMemberNames"] = Strings(missing),
        ["nativeDependencyFamilies"] = Strings(Families(name)),
    });
}

var report = new JsonObject
{
    ["schemaVersion"] = 1,
    [nameof(referenceDirectory)] = Path.GetFullPath(referenceDirectory),
    [nameof(portableDirectory)] = Path.GetFullPath(portableDirectory),
    ["scope"] = "Every public FrameworkElement-derived type across all reference assemblies, including abstract bases and Ribbon.",
    ["limitations"] = "Member-name gaps are a lower bound, not signatures or behavior. Existing types remain partial. " +
        "Native families are investigation categories, not direct PInvoke proof.",
    ["controlTypeCount"] = controls.Count,
    ["missingTypeCount"] = missingCount,
    ["partialTypeCount"] = partialCount,
    ["implementedTypeCount"] = 0,
    [nameof(controls)] = controls,
};

File.WriteAllText(output, report.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

static JsonArray Strings(IEnumerable<string> values)
{
    var array = new JsonArray();
    foreach (var value in values)
    {
        array.Add((JsonNode?)JsonValue.Create(value));
    }

    return array;
}

static Dictionary<string, WpfCompatibilityAudit> Read(string directory)
{
    var result = new Dictionary<string, WpfCompatibilityAudit>(StringComparer.Ordinal);
    foreach (var file in Directory.GetFiles(directory, "*.dll"))
    {
        using var stream = File.OpenRead(file);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
        {
            continue;
        }

        var reader = pe.GetMetadataReader();
        foreach (var handle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(handle);
            var name = $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}";
            result[name] = new(
                Path.GetFileNameWithoutExtension(file),
                Name(reader, type.BaseType),
                (type.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public,
                (type.Attributes & TypeAttributes.Abstract) != 0,
                Members(reader, type));
        }
    }

    return result;
}

static HashSet<string> Members(MetadataReader reader, TypeDefinition type)
{
    var members = new HashSet<string>(StringComparer.Ordinal);
    foreach (var handle in type.GetMethods())
    {
        var method = reader.GetMethodDefinition(handle);
        if ((method.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)
        {
            _ = members.Add(reader.GetString(method.Name));
        }
    }

    foreach (var handle in type.GetFields())
    {
        var field = reader.GetFieldDefinition(handle);
        if ((field.Attributes & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem)
        {
            _ = members.Add(reader.GetString(field.Name));
        }
    }

    return members;
}

static string Name(MetadataReader reader, EntityHandle handle)
{
    if (handle.IsNil)
    {
        return string.Empty;
    }

    if (handle.Kind == HandleKind.TypeDefinition)
    {
        var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
        return $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}";
    }

    if (handle.Kind == HandleKind.TypeReference)
    {
        var type = reader.GetTypeReference((TypeReferenceHandle)handle);
        return $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}";
    }

    return "<type-specification>";
}

static bool IsElement(string name, Dictionary<string, WpfCompatibilityAudit> types, HashSet<string> visited) =>
    name == "System.Windows.FrameworkElement" ||
    (visited.Add(name) && types.TryGetValue(name, out var type) && IsElement(type.Base, types, visited));

static string[] Families(string name)
{
    var families = new List<string> { "accessibility", "layout-rendering", "font-DirectWrite" };
    if (name.Contains("Text", StringComparison.Ordinal) || name.Contains("Password", StringComparison.Ordinal) || name.Contains("Rich", StringComparison.Ordinal))
    {
        families.Add("IME-text-services");
    }

    if (name.Contains("Document", StringComparison.Ordinal))
    {
        families.Add("printing-pagination");
    }

    if (name.Contains("Media", StringComparison.Ordinal) || name.Contains("Viewport3D", StringComparison.Ordinal))
    {
        families.Add("media-3D");
    }

    if (name.Contains("Host", StringComparison.Ordinal) || name.Contains("Window", StringComparison.Ordinal) || name.Contains("Popup", StringComparison.Ordinal))
    {
        families.Add("stock-native-windowing");
    }

    return families.ToArray();
}

namespace RPF.Tools
{
    /// <summary>Stores the metadata needed to compare one control surface.</summary>
    /// <param name="Assembly">Assembly simple name.</param>
    /// <param name="Base">Base type name.</param>
    /// <param name="Public">Whether the type is public.</param>
    /// <param name="Abstract">Whether the type is abstract.</param>
    /// <param name="Members">Declared accessible member names.</param>
    internal sealed record WpfCompatibilityAudit(string Assembly, string Base, bool Public, bool Abstract, HashSet<string> Members);
}
