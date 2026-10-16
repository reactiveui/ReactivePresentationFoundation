// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var observations = args.Select(path =>
{
    using var stream = File.OpenRead(path);
    using var image = new PEReader(stream);
    var reader = image.GetMetadataReader();
    var references = reader.AssemblyReferences.Select(handle =>
    {
        var reference = reader.GetAssemblyReference(handle);
        return new { name = reader.GetString(reference.Name), version = reference.Version.ToString(), flags = reference.Flags.ToString(),
            publicKeyOrToken = Convert.ToHexString(reader.GetBlobBytes(reference.PublicKeyOrToken)) };
    }).OrderBy(reference => reference.name, StringComparer.Ordinal).ToArray();
    var namedSerializerTypes = reader.TypeDefinitions.Select(handle => reader.GetTypeDefinition(handle)).Where(type =>
        reader.GetString(type.Namespace) == "System.Windows.Markup" && reader.GetString(type.Name) is "StringValueSerializer" or "DateTimeValueSerializer" or "TimeSpanValueSerializer")
        .Select(type => new { name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name), flags = type.Attributes.ToString() }).ToArray();
    return new { path = Path.GetFullPath(path), sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), references, namedSerializerTypes };
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { observations }));
