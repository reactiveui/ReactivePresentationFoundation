// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class PeContracts
{
    internal static void Verify(string path, string kind)
    {
        Require(kind is "reference" or "candidate", "explicit reference/candidate PE mode");
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();
        var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "WindowsBase" && assembly.Version == new Version(10, 0, 0, 0), "canonical defining assembly");
        var key = md.GetBlobBytes(assembly.PublicKey);
        Require(Convert.ToHexStringLower(SHA1.HashData(key)[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical public key token");
        const string name = "System.Windows.Markup.InternalTypeHelper";
        string TypeName(TypeDefinitionHandle handle)
        {
            var type = md.GetTypeDefinition(handle);
            return md.GetString(type.Namespace) + "." + md.GetString(type.Name);
        }

        var definitions = md.TypeDefinitions.Where(handle => TypeName(handle) == name).ToArray();
        Require(definitions.Length == 1, "one direct type definition");
        var declaration = md.GetTypeDefinition(definitions.Single());
        Require(declaration.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact abstract class flags");
        Require(declaration.GetInterfaceImplementations().Count == 0 && declaration.GetGenericParameters().Count == 0, "no interfaces or generic parameters");
        Require(declaration.GetMethods().Count == 6 && declaration.GetProperties().Count == 0 && declaration.GetFields().Count == 0
            && declaration.GetEvents().Count == 0 && declaration.GetNestedTypes().Count() == 0 && declaration.GetMethodImplementations().Count == 0
            && declaration.GetCustomAttributes().Count == 1, "exact unfiltered member and attribute cardinalities");
        Require(declaration.BaseType.Kind == HandleKind.TypeReference, "Object base reference");
        var baseType = md.GetTypeReference((TypeReferenceHandle)declaration.BaseType);
        Require(md.GetString(baseType.Namespace) == "System" && md.GetString(baseType.Name) == "Object", "System.Object base");
        var names = new HashSet<string>(StringComparer.Ordinal) { "CreateInstance", "GetPropertyValue", "SetPropertyValue", "CreateDelegate", "AddEventHandler" };
        var constructorCount = 0;
        foreach (var handle in declaration.GetMethods())
        {
            var method = md.GetMethodDefinition(handle);
            var methodName = md.GetString(method.Name);
            Require(method.ImplAttributes == MethodImplAttributes.IL && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "exact method implementation/generic/attribute shape: " + methodName);
            if (methodName == ".ctor")
            {
                constructorCount++;
                Require(method.Attributes == (MethodAttributes.Family | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName)
                    && method.RelativeVirtualAddress != 0 && method.GetParameters().Count == 0
                    && md.GetBlobBytes(method.Signature).SequenceEqual(new byte[] { 0x20, 0x00, 0x01 }), "protected parameterless executable constructor");
                var body = pe.GetMethodBody(method.RelativeVirtualAddress);
                Require(body.ExceptionRegions.Length == 0 && body.LocalSignature.IsNil, "constructor has no locals or exception regions");
                var il = body.GetILBytes()!;
                {
                    var position = 0;
                    while (position < il.Length && il[position] == 0x00) position++;
                    Require(position < il.Length && il[position++] == 0x02, "constructor loads this");
                    Require(position + 5 <= il.Length && il[position++] == 0x28, "constructor calls Object constructor");
                    var token = BitConverter.ToInt32(il, position);
                    position += 4;
                    var memberHandle = MetadataTokens.EntityHandle(token);
                    Require(memberHandle.Kind == HandleKind.MemberReference, "constructor calls a member reference");
                    var member = md.GetMemberReference((MemberReferenceHandle)memberHandle);
                    Require(md.GetString(member.Name) == ".ctor" && member.Parent.Kind == HandleKind.TypeReference
                        && md.GetBlobBytes(member.Signature).SequenceEqual(new byte[] { 0x20, 0x00, 0x01 }), "parameterless Object constructor call");
                    var owner = md.GetTypeReference((TypeReferenceHandle)member.Parent);
                    Require(md.GetString(owner.Namespace) == "System" && md.GetString(owner.Name) == "Object", "Object constructor owner");
                    while (position < il.Length && il[position] == 0x00) position++;
                    Require(position < il.Length && il[position++] == 0x2a, "constructor returns");
                    while (position < il.Length && il[position] == 0x00) position++;
                    Require(position == il.Length, "entire official/candidate constructor IL contains only Object construction and return");
                }
            }
            else
            {
                Require(names.Remove(methodName), "exact abstract method name");
                Require(method.Attributes == (MethodAttributes.FamORAssem | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract)
                    && method.RelativeVirtualAddress == 0, "abstract protected internal method has no executable body: " + methodName);
            }
        }

        Require(names.Count == 0 && constructorCount == 1, "one constructor and all five abstract methods");
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) + "." + md.GetString(exported.Name) != name, "no type forwarder");
        }

        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "WindowsBase", kind, constructors = 1, abstractMethods = 5, constructorBodyChecked = true, productionCoverageRequired = kind == "candidate" }));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
