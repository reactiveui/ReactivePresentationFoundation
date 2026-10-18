using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Evidence
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal static void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
    internal static object FileIdentity(string path) => new { path = Path.GetFullPath(path), bytes = new FileInfo(path).Length, sha256 = Hash(path) };
    internal static object AssemblyIdentity(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var name = AssemblyName.GetAssemblyName(path);
        var version = FileVersionInfo.GetVersionInfo(path);
        return new
        {
            file = FileIdentity(path), fullName = name.FullName,
            publicKeyToken = Convert.ToHexStringLower(name.GetPublicKeyToken() ?? []),
            mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid),
            fileVersion = version.FileVersion, productVersion = version.ProductVersion,
            peMachine = pe.PEHeaders.CoffHeader.Machine.ToString(),
            references = reader.AssemblyReferences.Select(h => reader.GetAssemblyReference(h)).Select(r => new
            {
                name = reader.GetString(r.Name), version = r.Version.ToString(),
                publicKeyOrToken = Convert.ToHexStringLower(reader.GetBlobBytes(r.PublicKeyOrToken)), flags = r.Flags.ToString()
            }).ToArray()
        };
    }
    internal static object Error(Exception error) => new
    {
        type = error.GetType().FullName, assemblyQualifiedType = error.GetType().AssemblyQualifiedName,
        message = error.Message, hResult = error.HResult, stackTrace = error.StackTrace,
        inner = error.InnerException is null ? null : Error(error.InnerException)
    };
    internal static void RetainCaller(string binary, string destination)
    {
        Directory.CreateDirectory(destination);
        var documents = new List<object>();
        var pdb = Path.ChangeExtension(binary, ".pdb");
        using var stream = File.OpenRead(pdb);
        using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
        var reader = provider.GetMetadataReader();
        var sources = Path.Combine(destination, "pdb-sources");
        Directory.CreateDirectory(sources);
        foreach (var handle in reader.Documents)
        {
            var document = reader.GetDocument(handle);
            var original = reader.GetString(document.Name);
            var bytes = File.ReadAllBytes(original);
            var algorithm = reader.GetGuid(document.HashAlgorithm);
            var expected = reader.GetBlobBytes(document.Hash);
            if (algorithm != new Guid("8829d00f-11b8-4213-878b-770e8597ac16")) throw new InvalidDataException("Expected SHA256 portable PDB source checksum: " + original);
            if (!SHA256.HashData(bytes).SequenceEqual(expected)) throw new InvalidDataException("PDB/source bytes differ: " + original);
            var retained = Path.Combine(sources, documents.Count.ToString("D4") + "-" + Path.GetFileName(original));
            File.WriteAllBytes(retained, bytes);
            documents.Add(new { original, retained = Path.GetRelativePath(destination, retained), algorithm, checksum = Convert.ToHexStringLower(expected) });
        }
        foreach (var extension in new[] { ".dll", ".pdb", ".deps.json", ".runtimeconfig.json" })
        {
            var source = Path.ChangeExtension(binary, extension);
            File.Copy(source, Path.Combine(destination, Path.GetFileName(source)));
        }
        Write(Path.Combine(destination, "pdb-sources.json"), new { caller = AssemblyIdentity(binary), pdb = FileIdentity(pdb), documents });
    }
}
