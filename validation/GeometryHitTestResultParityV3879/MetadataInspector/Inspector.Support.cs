// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GeometryHitTestResultParity.MetadataInspector;

/// <summary>Reads exact metadata and symbolic IL without loading inspected assemblies.</summary>
internal static partial class Inspector
{
    /// <summary>Reads the preserved base contract and optional new seam.</summary>
    /// <param name="assemblyPath">The actor path.</param>
    /// <returns>The base comparison record.</returns>
    private static JsonObject ReadBase(string assemblyPath)
    {
        var fullPath = Path.GetFullPath(assemblyPath);
        using var stream = File.OpenRead(fullPath);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var provider = new TypeProvider(reader);
        var definition = reader.GetTypeDefinition(FindType(reader, BaseName));
        var preserved = ReadPreservedBase(reader, pe, provider, definition);
        var seam = TryReadMethod(reader, pe, provider, definition, ConstructorName, [DependencyObjectName]);
        return new JsonObject
        {
            ["path"] = fullPath,
            ["sha256"] = Hash(fullPath),
            [nameof(preserved)] = preserved,
            [nameof(seam)] = seam,
        };
    }

    /// <summary>Reads every preserved base envelope and public/protected row.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The base definition.</param>
    /// <returns>The preserved contract.</returns>
    private static JsonObject ReadPreservedBase(
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinition definition)
    {
        var result = ReadTypeEnvelope(provider, definition);
        result["fields"] = ReadVisibleFields(reader, provider, definition);
        result["methods"] = ReadPreservedMethods(reader, pe, provider, definition);
        result["properties"] = ReadVisibleProperties(reader, provider, definition);
        return result;
    }

    /// <summary>Reads visible fields in stable key order.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The visible fields.</returns>
    private static JsonArray ReadVisibleFields(
        MetadataReader reader,
        TypeProvider provider,
        TypeDefinition definition)
    {
        var values = new List<JsonObject>();
        foreach (var handle in definition.GetFields())
        {
            var field = reader.GetFieldDefinition(handle);
            if (IsVisible((int)field.Attributes))
            {
                values.Add(ReadRequiredField(reader, provider, definition, reader.GetString(field.Name)));
            }
        }

        return Sort(values);
    }

    /// <summary>Reads visible methods plus the preserved parameterless constructor.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The preserved methods.</returns>
    private static JsonArray ReadPreservedMethods(
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinition definition)
    {
        var values = new List<JsonObject>();
        foreach (var handle in definition.GetMethods())
        {
            var method = reader.GetMethodDefinition(handle);
            var signature = method.DecodeSignature(provider, null);
            var parameterlessConstructor = reader.GetString(method.Name) == ConstructorName && signature.ParameterTypes.IsEmpty;
            if (IsVisible((int)method.Attributes) || parameterlessConstructor)
            {
                values.Add(ReadMethod(reader, pe, provider, handle));
            }
        }

        return Sort(values);
    }

    /// <summary>Reads visible properties in stable key order.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The visible properties.</returns>
    private static JsonArray ReadVisibleProperties(
        MetadataReader reader,
        TypeProvider provider,
        TypeDefinition definition)
    {
        var values = new List<JsonObject>();
        foreach (var handle in definition.GetProperties())
        {
            var property = reader.GetPropertyDefinition(handle);
            if (HasVisibleAccessor(reader, property))
            {
                values.Add(ReadRequiredProperty(reader, provider, definition, reader.GetString(property.Name)));
            }
        }

        return Sort(values);
    }

    /// <summary>Tries to read one exact method.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="pe">The PE reader.</param>
    /// <param name="provider">The signature provider.</param>
    /// <param name="definition">The declaring type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="parameterTypes">The parameter types.</param>
    /// <returns>The method or null.</returns>
    private static JsonObject? TryReadMethod(
        MetadataReader reader,
        PEReader pe,
        TypeProvider provider,
        TypeDefinition definition,
        string name,
        string[] parameterTypes)
    {
        foreach (var handle in definition.GetMethods())
        {
            var method = reader.GetMethodDefinition(handle);
            if (reader.GetString(method.Name) == name &&
                ParameterTypesEqual(method.DecodeSignature(provider, null).ParameterTypes, parameterTypes))
            {
                return ReadMethod(reader, pe, provider, handle);
            }
        }

        return null;
    }

    /// <summary>Counts public and protected fields.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The count.</returns>
    private static int CountVisibleFields(MetadataReader reader, TypeDefinition definition)
    {
        var count = 0;
        foreach (var handle in definition.GetFields())
        {
            count += IsVisible((int)reader.GetFieldDefinition(handle).Attributes) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Counts public and protected methods.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The count.</returns>
    private static int CountVisibleMethods(MetadataReader reader, TypeDefinition definition)
    {
        var count = 0;
        foreach (var handle in definition.GetMethods())
        {
            count += IsVisible((int)reader.GetMethodDefinition(handle).Attributes) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Counts properties with public or protected accessors.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="definition">The declaring type.</param>
    /// <returns>The count.</returns>
    private static int CountVisibleProperties(MetadataReader reader, TypeDefinition definition)
    {
        var count = 0;
        foreach (var handle in definition.GetProperties())
        {
            count += HasVisibleAccessor(reader, reader.GetPropertyDefinition(handle)) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Tests whether a property has a public or protected accessor.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="property">The property definition.</param>
    /// <returns>True when an accessor is visible.</returns>
    private static bool HasVisibleAccessor(MetadataReader reader, PropertyDefinition property)
    {
        var accessors = property.GetAccessors();
        return IsVisibleMethod(reader, accessors.Getter) || IsVisibleMethod(reader, accessors.Setter);
    }

    /// <summary>Tests one optional method handle for public/protected visibility.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="handle">The method handle.</param>
    /// <returns>True when the method is visible.</returns>
    private static bool IsVisibleMethod(MetadataReader reader, MethodDefinitionHandle handle)
    {
        return !handle.IsNil && IsVisible((int)reader.GetMethodDefinition(handle).Attributes);
    }

    /// <summary>Tests public, family, and family-or-assembly accessibility.</summary>
    /// <param name="flags">The member flags.</param>
    /// <returns>True when visible to API consumers or derived types.</returns>
    private static bool IsVisible(int flags)
    {
        return (flags & AccessibilityMask) is
            FamilyAccessibility or FamilyOrAssemblyAccessibility or PublicAccessibility;
    }

    /// <summary>Finds one exact type definition.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="name">The full type name.</param>
    /// <returns>The unique type handle.</returns>
    private static TypeDefinitionHandle FindType(MetadataReader reader, string name)
    {
        TypeDefinitionHandle match = default;
        var matches = 0;
        foreach (var handle in reader.TypeDefinitions)
        {
            if (FullName(reader, handle) == name)
            {
                match = handle;
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidDataException($"Expected one TypeDef for {name}; found {matches}.");
        }

        return match;
    }

    /// <summary>Finds the assembly scope for one exact type reference.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="name">The full type name.</param>
    /// <returns>The unique assembly scope.</returns>
    private static string FindTypeReferenceScope(MetadataReader reader, string name)
    {
        var result = string.Empty;
        var matches = 0;
        foreach (var handle in reader.TypeReferences)
        {
            var reference = reader.GetTypeReference(handle);
            if (FullName(reader, reference) == name)
            {
                result = Scope(reader, reference.ResolutionScope);
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidDataException($"Expected one type reference for {name}; found {matches}.");
        }

        return result;
    }

    /// <summary>Counts selected exported types and forwarders.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <returns>The selected exported-type count.</returns>
    private static int CountSelectedForwarders(MetadataReader reader)
    {
        var count = 0;
        foreach (var handle in reader.ExportedTypes)
        {
            var exported = reader.GetExportedType(handle);
            var name = FullName(reader, exported);
            count += Convert.ToInt32(Array.IndexOf([CarrierName, BaseName], name) >= 0);
        }

        return count;
    }

    /// <summary>Returns a type-definition full name.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="handle">The type handle.</param>
    /// <returns>The full name.</returns>
    private static string FullName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    /// <summary>Returns a type-reference full name.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="type">The type reference.</param>
    /// <returns>The full name.</returns>
    private static string FullName(MetadataReader reader, TypeReference type)
    {
        return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    /// <summary>Returns an exported-type full name.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="type">The exported type.</param>
    /// <returns>The full name.</returns>
    private static string FullName(MetadataReader reader, ExportedType type)
    {
        return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    /// <summary>Combines a namespace and local type name.</summary>
    /// <param name="typeNamespace">The namespace.</param>
    /// <param name="name">The local name.</param>
    /// <returns>The full name.</returns>
    private static string FullName(string typeNamespace, string name)
    {
        return typeNamespace.Length == 0 ? name : $"{typeNamespace}.{name}";
    }

    /// <summary>Returns a normalized resolution scope.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="handle">The resolution-scope handle.</param>
    /// <returns>The scope symbol.</returns>
    private static string Scope(MetadataReader reader, EntityHandle handle)
    {
        return handle.Kind switch
        {
            HandleKind.AssemblyReference
                => $"assembly:{reader.GetString(reader.GetAssemblyReference((AssemblyReferenceHandle)handle).Name)}",
            HandleKind.ModuleDefinition => $"module:{reader.GetString(reader.GetModuleDefinition().Name)}",
            HandleKind.ModuleReference
                => $"module-ref:{reader.GetString(reader.GetModuleReference((ModuleReferenceHandle)handle).Name)}",
            HandleKind.TypeReference => $"type:{new TypeProvider(reader).GetTypeName(handle)}",
            _ => throw new BadImageFormatException($"Unsupported resolution scope: {handle.Kind}"),
        };
    }

    /// <summary>Gets an optional method name.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="handle">The method handle.</param>
    /// <returns>The method name or null.</returns>
    private static string? MethodName(MetadataReader reader, MethodDefinitionHandle handle)
    {
        return handle.IsNil ? null : reader.GetString(reader.GetMethodDefinition(handle).Name);
    }

    /// <summary>Tests a decoded parameter list against exact types.</summary>
    /// <param name="actual">The decoded parameter types.</param>
    /// <param name="expected">The expected parameter types.</param>
    /// <returns>True when the sequence is exact.</returns>
    private static bool ParameterTypesEqual(ImmutableArray<string> actual, string[] expected)
    {
        if (actual.Length != expected.Length)
        {
            return false;
        }

        for (var index = 0; index < actual.Length; index++)
        {
            if (actual[index] != expected[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates the runtime opcode map without duplicate aliases.</summary>
    /// <returns>The opcode map.</returns>
    private static Dictionary<ushort, OpCode> CreateOpCodeMap()
    {
        var result = new Dictionary<ushort, OpCode>();
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType == typeof(OpCode) && field.GetValue(null) is OpCode opCode)
            {
                _ = result.TryAdd(unchecked((ushort)opCode.Value), opCode);
            }
        }

        return result;
    }

    /// <summary>Computes the strong-name public-key token.</summary>
    /// <param name="publicKey">The complete public key.</param>
    /// <returns>The lower-case token.</returns>
    private static string PublicKeyToken(byte[] publicKey)
    {
        var expected = Convert.FromHexString(FullPublicKey);
        if (publicKey.Length != expected.Length)
        {
            return "invalid";
        }

        for (var index = 0; index < publicKey.Length; index++)
        {
            if (publicKey[index] != expected[index])
            {
                return "invalid";
            }
        }

        return "31bf3856ad364e35";
    }

    /// <summary>Collects every noncontainer JSON leaf path.</summary>
    /// <param name="node">The current node.</param>
    /// <param name="path">The current path.</param>
    /// <param name="result">The collected paths.</param>
    private static void CollectLeaves(JsonNode node, string[] path, List<string[]> result)
    {
        if (node is JsonObject valueObject)
        {
            foreach (var pair in valueObject)
            {
                if (pair.Value is not null)
                {
                    CollectLeaves(pair.Value, Append(path, pair.Key), result);
                }
            }

            return;
        }

        if (node is JsonArray array)
        {
            for (var index = 0; index < array.Count; index++)
            {
                if (array[index] is not null)
                {
                    CollectLeaves(array[index]!, Append(path, index.ToString(CultureInfo.InvariantCulture)), result);
                }
            }

            return;
        }

        result.Add(path);
    }

    /// <summary>Mutates one JSON leaf while preserving its primitive kind.</summary>
    /// <param name="root">The contract root.</param>
    /// <param name="path">The leaf path.</param>
    private static void MutateLeaf(JsonObject root, string[] path)
    {
        JsonNode cursor = root;
        for (var index = 0; index < path.Length - 1; index++)
        {
            cursor = Child(cursor, path[index]);
        }

        var key = path[^1];
        var leaf = Child(cursor, key);
        var replacement = leaf.GetValueKind() switch
        {
            JsonValueKind.String => JsonValue.Create($"{leaf.GetValue<string>()}__mutated")!,
            JsonValueKind.True or JsonValueKind.False => JsonValue.Create(!leaf.GetValue<bool>())!,
            _ => JsonValue.Create(leaf.GetValue<int>() + 1)!,
        };

        SetChild(cursor, key, replacement);
    }

    /// <summary>Gets a JSON object property or array element.</summary>
    /// <param name="node">The parent node.</param>
    /// <param name="key">The property name or array index.</param>
    /// <returns>The child node.</returns>
    private static JsonNode Child(JsonNode node, string key)
    {
        return node is JsonArray array
            ? array[int.Parse(key, CultureInfo.InvariantCulture)]!
            : node[key]!;
    }

    /// <summary>Sets a JSON object property or array element.</summary>
    /// <param name="node">The parent node.</param>
    /// <param name="key">The property name or array index.</param>
    /// <param name="value">The replacement value.</param>
    private static void SetChild(JsonNode node, string key, JsonNode value)
    {
        if (node is JsonArray array)
        {
            array[int.Parse(key, CultureInfo.InvariantCulture)] = value;
        }
        else
        {
            node[key] = value;
        }
    }

    /// <summary>Appends one segment to an immutable path representation.</summary>
    /// <param name="path">The existing path.</param>
    /// <param name="segment">The new segment.</param>
    /// <returns>The extended path.</returns>
    private static string[] Append(string[] path, string segment)
    {
        var result = new string[path.Length + 1];
        Array.Copy(path, result, path.Length);
        result[^1] = segment;
        return result;
    }

    /// <summary>Adds a named self-test result.</summary>
    /// <param name="tests">The test array.</param>
    /// <param name="name">The test name.</param>
    /// <param name="passed">The result.</param>
    /// <param name="details">Optional details.</param>
    private static void AddTest(JsonArray tests, string name, bool passed, string details = "")
    {
        tests.Add(new JsonObject
        {
            [nameof(name)] = name,
            [nameof(passed)] = passed,
            [nameof(details)] = details,
        });
    }

    /// <summary>Tests whether every self-test passed.</summary>
    /// <param name="tests">The test array.</param>
    /// <returns>True when every test passed.</returns>
    private static bool AllTestsPass(JsonArray tests)
    {
        foreach (var test in tests)
        {
            if (test?["passed"]?.GetValue<bool>() != true)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Sorts JSON records by their stable serialized form.</summary>
    /// <param name="values">The JSON records.</param>
    /// <returns>The sorted array.</returns>
    private static JsonArray Sort(List<JsonObject> values)
    {
        values.Sort(static (left, right) => string.CompareOrdinal(left.ToJsonString(), right.ToJsonString()));
        var result = new JsonArray();
        foreach (var value in values)
        {
            result.Add(value);
        }

        return result;
    }

    /// <summary>Counts method-implementation handles.</summary>
    /// <param name="handles">The handles.</param>
    /// <returns>The count.</returns>
    private static int Count(MethodImplementationHandleCollection handles)
    {
        var count = 0;
        foreach (var unused in handles)
        {
            _ = unused;
            count++;
        }

        return count;
    }

    /// <summary>Joins immutable signature types.</summary>
    /// <param name="values">The signature types.</param>
    /// <returns>The comma-separated list.</returns>
    private static string Join(ImmutableArray<string> values)
    {
        return string.Join(',', values);
    }

    /// <summary>Validates an actor profile.</summary>
    /// <param name="profile">The profile.</param>
    private static void ValidateProfile(string profile)
    {
        switch (profile)
        {
            case "ref" or "runtime" or CandidateProfile:
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unknown actor profile.");
        }
    }

    /// <summary>Calculates a lower-case SHA-256 digest.</summary>
    /// <param name="path">The file path.</param>
    /// <returns>The hexadecimal digest.</returns>
    private static string Hash(string path)
    {
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    }

    /// <summary>Writes a JSON receipt to a new file.</summary>
    /// <param name="path">The new receipt path.</param>
    /// <param name="receipt">The receipt.</param>
    private static void WriteNew(string path, JsonObject receipt)
    {
        var fullPath = Path.GetFullPath(path);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(output);
        writer.WriteLine(receipt.ToJsonString(JsonOptions));
    }

    /// <summary>Reports a malformed command or actor.</summary>
    /// <param name="exception">The rejection.</param>
    private static void Report(Exception exception)
    {
        using var error = new StreamWriter(Console.OpenStandardError());
        error.WriteLine(exception);
    }

    /// <summary>Returns the exact derived-constructor body.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray CarrierConstructorBody()
    {
        return
        [
            LoadArgumentZero,
            LoadArgumentOne,
            "call:method:System.Windows.Media.HitTestResult::.ctor(System.Windows.DependencyObject)->System.Void",
            LoadArgumentZero,
            "ldarg:2",
            $"stfld:field:System.Windows.Media.GeometryHitTestResult::_intersectionDetail:{DetailName}",
            "ret",
        ];
    }

    /// <summary>Returns the exact official-reference carrier constructor stub.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray ReferenceCarrierConstructorBody()
    {
        return
        [
            LoadArgumentZero,
            "call:method:System.Windows.Media.HitTestResult::.ctor()->System.Void",
            "ret",
        ];
    }

    /// <summary>Returns the exact official-reference throwing accessor stub.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray ReferenceThrowBody()
    {
        return
        [
            "ldnull",
            "throw",
        ];
    }

    /// <summary>Returns the exact detail-getter body.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray DetailGetterBody()
    {
        return
        [
            LoadArgumentZero,
            $"ldfld:field:System.Windows.Media.GeometryHitTestResult::_intersectionDetail:{DetailName}",
            "ret",
        ];
    }

    /// <summary>Returns the exact derived visual-getter body.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray CarrierVisualGetterBody()
    {
        return
        [
            LoadArgumentZero,
            "call:method:System.Windows.Media.HitTestResult::get_VisualHit()->System.Windows.DependencyObject",
            "castclass:type:System.Windows.Media.Visual",
            "ret",
        ];
    }

    /// <summary>Returns the exact official-runtime base constructor.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray RuntimeBaseConstructorBody()
    {
        return
        [
            LoadArgumentZero,
            ObjectConstructorCall,
            LoadArgumentZero,
            LoadArgumentOne,
            "stfld:field:System.Windows.Media.HitTestResult::_visualHit:System.Windows.DependencyObject",
            "ret",
        ];
    }

    /// <summary>Returns the exact candidate base constructor.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray CandidateBaseConstructorBody()
    {
        return
        [
            LoadArgumentZero,
            ObjectConstructorCall,
            LoadArgumentZero,
            LoadArgumentOne,
            "call:method:System.Windows.Media.HitTestResult::set_HitVisual(System.Windows.DependencyObject)->System.Void",
            "ret",
        ];
    }

    /// <summary>Returns the preserved parameterless base constructor.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray ParameterlessBaseConstructorBody()
    {
        return
        [
            LoadArgumentZero,
            ObjectConstructorCall,
            "ret",
        ];
    }

    /// <summary>Returns the exact official-runtime base getter.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray RuntimeBaseGetterBody()
    {
        return
        [
            LoadArgumentZero,
            "ldfld:field:System.Windows.Media.HitTestResult::_visualHit:System.Windows.DependencyObject",
            "ret",
        ];
    }

    /// <summary>Returns the exact candidate base getter.</summary>
    /// <returns>The normalized instructions.</returns>
    private static JsonArray CandidateBaseGetterBody()
    {
        return
        [
            LoadArgumentZero,
            "call:method:System.Windows.Media.HitTestResult::get_HitVisual()->System.Windows.DependencyObject",
            "ret",
        ];
    }
}
