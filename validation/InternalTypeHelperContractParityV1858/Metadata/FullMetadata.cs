// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class FullMetadata
{
    public static void Run(string[] args)
    {
        if (args[0] == "compare")
        {
            var left = JsonNode.Parse(File.ReadAllText(args[1]))!["contract"]!;
            var right = JsonNode.Parse(File.ReadAllText(args[2]))!["contract"]!;
            var raw = JsonNode.DeepEquals(left, right);
            var mutations = 0;
            foreach (var mutationPath in Leaves(left))
            {
                var changed = left.DeepClone();
                JsonNode cursor = changed;
                foreach (var part in mutationPath[..^1]) cursor = Child(cursor, part)!;
                if (cursor is JsonArray array) array[int.Parse(mutationPath[^1])] = "MUTATED";
                else cursor[mutationPath[^1]] = "MUTATED";
                if (JsonNode.DeepEquals(left, changed)) throw new InvalidOperationException("Full metadata comparator accepted a mutated leaf: " + string.Join('/', mutationPath));
                mutations++;
            }
            if (mutations == 0) throw new InvalidDataException("Empty full metadata contract.");
            var cardinalityMutations = 0;
            foreach (var arrayPath in Arrays(left))
            {
                var changed = left.DeepClone();
                JsonNode cursor = changed;
                foreach (var part in arrayPath) cursor = Child(cursor, part)!;
                var array = cursor.AsArray();
                array.Add("UNEXPECTED_METADATA_ROW");
                if (JsonNode.DeepEquals(left, changed)) throw new InvalidOperationException("Accepted added metadata row: " + string.Join('/', arrayPath));
                cardinalityMutations++;
                if (array.Count > 1)
                {
                    array.RemoveAt(array.Count - 1);
                    array.RemoveAt(0);
                    if (JsonNode.DeepEquals(left, changed)) throw new InvalidOperationException("Accepted removed metadata row: " + string.Join('/', arrayPath));
                    cardinalityMutations++;
                }
            }
            Console.WriteLine(JsonSerializer.Serialize(new { passed = raw, rawEqual = raw, rejectedLeafMutations = mutations, rejectedCardinalityMutations = cardinalityMutations, scope = "All declared public/protected/protected-internal/private-protected metadata, exact raw equality; no attribute or nullability normalization" }));
            Environment.ExitCode = raw ? 0 : 1;
            return;
        }
        if (args[0] == "control")
        {
            var root = JsonNode.Parse(File.ReadAllText(args[1]))!;
            var controlContract = root["contract"]!;
            var method = controlContract["methods"]!.AsArray().FirstOrDefault();
            switch (args[3])
            {
                case "whitespace": break;
                case "protected": var extra = method!.DeepClone(); extra["Name"] = "UnexpectedProtected"; extra["flags"] = "Family, HideBySig"; controlContract["methods"]!.AsArray().Add(extra); break;
                case "private-protected": var privateProtected = method!.DeepClone(); privateProtected["Name"] = "UnexpectedPrivateProtected"; privateProtected["flags"] = "FamANDAssem, HideBySig"; controlContract["methods"]!.AsArray().Add(privateProtected); break;
                case "ctor-access": controlContract["constructors"]![0]!["flags"] = "Public, HideBySig, SpecialName, RTSpecialName"; break;
                case "ctor-missing": controlContract["constructors"]!.AsArray().RemoveAt(0); break;
                case "ctor-extra": controlContract["constructors"]!.AsArray().Add(controlContract["constructors"]![0]!.DeepClone()); break;
                case "base": controlContract["baseType"] = "System.Exception"; break;
                case "type-flags": controlContract["flags"] = "Public, BeforeFieldInit"; break;
                case "nullable": controlContract["methods"]!.AsArray().First(m => m!["returns"]!["type"]!.GetValue<string>() == "System.Object")!["returns"]!["nullability"]!["read"] = "Nullable"; break;
                case "flags": method!["implementation"] = "Runtime"; break;
                case "parameter": var parameterMethod = controlContract["methods"]!.AsArray().Concat(controlContract["constructors"]!.AsArray()).First(m => m!["parameters"]!.AsArray().Count > 0)!; parameterMethod["parameters"]![0]!["Name"] = "changedParameter"; break;
                case "return": method!["returns"]!["type"] = "System.String"; break;
                case "owner": controlContract["assembly"] = "RPF.WindowsBase"; break;
                case "inheritance": controlContract["interfaces"]!.AsArray().Add("System.ComponentModel.ICollectionView"); break;
                case "abstract": method!["flags"] = "Public, Virtual, HideBySig, VtableLayoutMask"; break;
                case "missing-method": controlContract["methods"]!.AsArray().RemoveAt(0); break;
                case "extra-method": controlContract["methods"]!.AsArray().Add(method!.DeepClone()); break;
                case "missing-property": controlContract["properties"]!.AsArray().RemoveAt(0); break;
                case "accessor": controlContract["properties"]![0]!["accessors"]!.AsArray().Add(controlContract["properties"]![0]!["accessors"]![0]!.DeepClone()); break;
                case "attribute": controlContract["attributes"]!.AsArray().Add(new JsonObject { ["type"] = "UnexpectedAttribute" }); break;
                case "enum-value": controlContract["fields"]![0]!["constant"] = "99"; break;
                case "enum-underlying": controlContract["fields"]!.AsArray().Single(f => f!["Name"]!.GetValue<string>() == "value__")!["type"] = "System.Int64"; break;
                case "enum-extra": controlContract["fields"]!.AsArray().Add(controlContract["fields"]![0]!.DeepClone()); break;
                case "enum-missing": controlContract["fields"]!.AsArray().RemoveAt(0); break;
                default: throw new ArgumentException("Unknown control");
            }
            File.WriteAllText(args[2], root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        if (args.Length != 3 || args[0] != "extract") throw new ArgumentException("Use extract <assembly-path> <full-type-name>, compare <reference.json> <candidate.json>, or control <input.json> <output.json> <kind>.");
        var path = Path.GetFullPath(args[1]);
        var desktop = Environment.GetEnvironmentVariable("OFFICIAL_DESKTOP_REF") ?? throw new ArgumentException("Set OFFICIAL_DESKTOP_REF to genuine 10.0.13 ref/net10.0.");
        var core = Environment.GetEnvironmentVariable("OFFICIAL_CORE_REF") ?? throw new ArgumentException("Set OFFICIAL_CORE_REF to genuine core 10.0.13 ref/net10.0.");
        var directory = Path.GetDirectoryName(path)!;
        if (Path.GetFullPath(directory) != Path.GetFullPath(desktop))
            foreach (var assembly in new[] { "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp" })
                if (!File.Exists(Path.Combine(directory, assembly + ".dll")))
                    throw new FileNotFoundException("Physical eight-assembly candidate closure required; desktop fallback forbidden", assembly);
        var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var type = context.LoadFromAssemblyPath(path).GetType(args[2], true)!;
        var nullable = new NullabilityInfoContext();
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly || m.IsFamilyAndAssembly;
        object Nullability(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Nullability(n.ElementType), arguments = n.GenericTypeArguments.Select(Nullability).ToArray() };
        object Argument(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.FullName, value = a.Value is IEnumerable<CustomAttributeTypedArgument> array ? (object)array.Select(Argument).ToArray() : a.Value is Type t ? t.FullName : a.Value };
        object[] Attributes(IEnumerable<CustomAttributeData> data) => data.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).ThenBy(a => a.ToString(), StringComparer.Ordinal).Select(a => (object)new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(Argument).ToArray(), named = a.NamedArguments.OrderBy(n => n.MemberName, StringComparer.Ordinal).Select(n => new { n.MemberName, n.IsField, value = Argument(n.TypedValue) }).ToArray() }).ToArray();
        object Parameter(ParameterInfo p) => new { p.Name, p.Position, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), nullability = Nullability(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
        object Generic(Type t) => new { t.Name, t.GenericParameterPosition, flags = t.GenericParameterAttributes.ToString(), constraints = t.GetGenericParameterConstraints().Select(x => x.FullName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(t.GetCustomAttributesData()) };
        object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), convention = m.CallingConvention.ToString(), virtualSlot = new { isVirtual = m.IsVirtual, isNewSlot = (m.Attributes & MethodAttributes.NewSlot) != 0, isFinal = m.IsFinal, isAbstract = m.IsAbstract }, attributes = Attributes(m.GetCustomAttributesData()), generics = m is MethodInfo genericMethod ? genericMethod.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), parameters = m.GetParameters().Select(Parameter).ToArray(), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
        var contract = new {
            name = type.FullName, assembly = type.Assembly.GetName().Name, flags = type.Attributes.ToString(), baseType = type.BaseType?.FullName, attributes = Attributes(type.GetCustomAttributesData()), generics = type.GetGenericArguments().Select(Generic).ToArray(), interfaces = type.GetInterfaces().Select(t => t.FullName).Order(StringComparer.Ordinal).ToArray(),
            constructors = type.GetConstructors(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            methods = type.GetMethods(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            fields = type.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly || f.IsFamilyAndAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = f.FieldType.FullName, flags = f.Attributes.ToString(), attributes = Attributes(f.GetCustomAttributesData()), requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), constant = f.IsLiteral ? f.GetRawConstantValue()?.ToString() : null, nullability = Nullability(nullable.Create(f)) }).ToArray(),
            properties = type.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.FullName, flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), accessors = p.GetAccessors(true).Where(Visible).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method).ToArray(), indexes = p.GetIndexParameters().Select(Parameter).ToArray(), nullability = Nullability(nullable.Create(p)) }).ToArray(),
            events = type.GetEvents(flags).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Visible(m))).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType?.FullName, flags = e.Attributes.ToString(), attributes = Attributes(e.GetCustomAttributesData()), accessors = new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Where(m => m is not null && Visible(m)).Select(m => Method(m!)).ToArray() }).ToArray(),
            nestedTypes = type.GetNestedTypes(flags).Where(t => t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem || t.IsNestedFamANDAssem).OrderBy(t => t.FullName, StringComparer.Ordinal).Select(t => new { name = t.FullName, flags = t.Attributes.ToString(), baseType = t.BaseType?.FullName, attributes = Attributes(t.GetCustomAttributesData()) }).ToArray()
        };
        Console.WriteLine(JsonSerializer.Serialize(new { source = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = type.Module.ModuleVersionId, contract }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static IEnumerable<string[]> Arrays(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var pair in obj)
                if (pair.Value is not null)
                    foreach (var suffix in Arrays(pair.Value)) yield return [pair.Key, ..suffix];
        }
        else if (node is JsonArray array)
        {
            yield return [];
            for (var i = 0; i < array.Count; i++)
                if (array[i] is not null)
                    foreach (var suffix in Arrays(array[i]!)) yield return [i.ToString(), ..suffix];
        }
    }

    private static IEnumerable<string[]> Leaves(JsonNode? node)
    {
        if (node is JsonObject obj)
            foreach (var pair in obj)
            foreach (var suffix in Leaves(pair.Value)) yield return [pair.Key, ..suffix];
        else if (node is JsonArray array)
            for (var i = 0; i < array.Count; i++)
            foreach (var suffix in Leaves(array[i])) yield return [i.ToString(), ..suffix];
        else yield return [];
    }

    private static JsonNode? Child(JsonNode node, string part) => node is JsonArray array ? array[int.Parse(part)] : node[part];
}
