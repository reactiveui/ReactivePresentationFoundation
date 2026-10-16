using System.Collections;
using System.Reflection.PortableExecutable;
using System.Reflection.Metadata;
using System.Resources;
using System.Security.Cryptography;
using System.Text.Json;
using var input = File.OpenRead(args[0]);
using var pe = new PEReader(input);
var reader = pe.GetMetadataReader();
var rows = new List<object>();
foreach (var handle in reader.ManifestResources)
{
    var resource = reader.GetManifestResource(handle);
    if (!resource.Implementation.IsNil) continue;
    if (!reader.GetString(resource.Name).EndsWith(".resources", StringComparison.Ordinal)) continue;
    var resourceData = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress).GetContent();
    var offset = checked((int)resource.Offset);
    var length = BitConverter.ToInt32(resourceData.AsSpan(offset, 4));
    using var resourceStream = new MemoryStream(resourceData.AsSpan(offset + 4, length).ToArray());
    using var resources = new ResourceReader(resourceStream);
    foreach (DictionaryEntry entry in resources)
    {
        if (entry.Key is string key && (key.Contains("IllegalToken", StringComparison.OrdinalIgnoreCase) || key.Contains("FontWeight", StringComparison.OrdinalIgnoreCase) || key == "General_BadType")) rows.Add(new { key, value = entry.Value });
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(args[0]), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[0]))), scope = "Embedded managed resource strings only; no target method bodies read", rows }, new JsonSerializerOptions { WriteIndented = true }));
