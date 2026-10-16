// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var observations = new List<object>();
foreach (var path in args)
{
    using var stream = File.OpenRead(path);
    using var image = new PEReader(stream);
    var reader = image.GetMetadataReader();
    var types = new List<object>();
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = reader.GetString(type.Name);
        if (reader.GetString(type.Namespace) != "System.Windows.Markup" || name is not ("ValueSerializer" or "IValueSerializerContext")) continue;
        var methods = new List<object>();
        foreach (var methodHandle in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access is not (MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)) continue;
            var parameters = new List<object>();
            var returnRowPresent = false;
            foreach (var parameterHandle in method.GetParameters())
            {
                var parameter = reader.GetParameter(parameterHandle);
                if (parameter.SequenceNumber == 0) returnRowPresent = true;
                var constantHandle = parameter.GetDefaultValue();
                object? constant = null;
                if (!constantHandle.IsNil)
                {
                    var value = reader.GetConstant(constantHandle);
                    constant = new { typeCode = value.TypeCode.ToString(), blobHex = Convert.ToHexString(reader.GetBlobBytes(value.Value)) };
                }
                parameters.Add(new { sequence = parameter.SequenceNumber, name = reader.GetString(parameter.Name), attributes = parameter.Attributes.ToString(), constant,
                    customAttributes = parameter.GetCustomAttributes().Select(handle => CustomAttributeName(reader, handle)).ToArray() });
            }
            methods.Add(new { name = reader.GetString(method.Name), attributes = method.Attributes.ToString(), signatureHex = Convert.ToHexString(reader.GetBlobBytes(method.Signature)), returnRowPresent, parameters });
        }
        types.Add(new { name, attributes = type.Attributes.ToString(), customAttributes = type.GetCustomAttributes().Select(handle => CustomAttributeName(reader, handle)).ToArray(), methods });
    }
    observations.Add(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), types });
}
Console.WriteLine(JsonSerializer.Serialize(new { observations }, new JsonSerializerOptions { WriteIndented = true }));

static string CustomAttributeName(MetadataReader reader, CustomAttributeHandle handle)
{
    var attribute = reader.GetCustomAttribute(handle);
    var constructor = attribute.Constructor;
    var parent = constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : default;
    if (parent.Kind == HandleKind.TypeReference)
    {
        var type = reader.GetTypeReference((TypeReferenceHandle)parent);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name) + ":" + Convert.ToHexString(reader.GetBlobBytes(attribute.Value));
    }
    return constructor.Kind.ToString() + ":" + Convert.ToHexString(reader.GetBlobBytes(attribute.Value));
}
