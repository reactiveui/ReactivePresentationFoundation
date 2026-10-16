using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
namespace VectorConversionParityValidation;
public sealed record FrozenFile(string Role, string Path, string Sha256, Guid? Mvid)
{
    public static FrozenFile Capture(string role, string path)
    {
        path = System.IO.Path.GetFullPath(path);
        Guid? mvid = null;
        if (System.IO.Path.GetExtension(path) == ".dll")
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        }
        return new(role, path, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid);
    }
}
public sealed record ExecutionManifest(FrozenFile[] Files)
{
    public static ExecutionManifest Read(string path) => JsonSerializer.Deserialize<ExecutionManifest>(File.ReadAllText(path)) ?? throw new InvalidOperationException("Missing manifest.");
    public FrozenFile Find(string role) => Files.Single(f => f.Role == role);
    public void VerifyFiles(bool originalsOnly = false)
    {
        foreach (var file in Files.Where(f => !originalsOnly || f.Role.StartsWith("original:", StringComparison.Ordinal)))
            if (FrozenFile.Capture(file.Role, file.Path) != file) throw new InvalidOperationException("Frozen input changed: " + file.Path);
    }
    public void VerifyLoaded(string name, Assembly assembly)
    {
        var file = Find("copy:" + name);
        if (assembly.Location != file.Path || assembly.ManifestModule.ModuleVersionId != file.Mvid) throw new InvalidOperationException("Runtime path/MVID differs: " + name);
    }
}
