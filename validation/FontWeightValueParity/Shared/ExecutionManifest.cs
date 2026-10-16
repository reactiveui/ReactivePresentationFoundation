using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace FontWeightValueParity.Evidence;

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
            if (pe.HasMetadata)
            {
                var metadata = pe.GetMetadataReader();
                mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
            }
        }
        return new(role, path, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid);
    }
}

public sealed record ExecutionManifest(DateTime CreatedUtc, FrozenFile[] Files)
{
    public static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public static ExecutionManifest Read(string path) => JsonSerializer.Deserialize<ExecutionManifest>(File.ReadAllText(path)) ?? throw new InvalidOperationException("Missing execution manifest.");
    public FrozenFile Find(string role) => Files.Single(file => file.Role == role);

    public void VerifyAllFiles()
    {
        foreach (var frozen in Files)
            if (FrozenFile.Capture(frozen.Role, frozen.Path) != frozen)
                throw new InvalidOperationException("Frozen input differs: " + frozen.Role + " at " + frozen.Path);
        Compare("actor-dll", "loaded-product");
        Compare("actor-pdb", "loaded-product-pdb");
        Compare("canonical-caller", "loaded-caller");
        Compare("canonical-caller-pdb", "loaded-caller-pdb");
    }

    public void VerifyOriginalsDuringCollection()
    {
        foreach (var frozen in Files.Where(file => file.Role is "actor-dll" or "actor-pdb" or "canonical-caller" or "canonical-caller-pdb"))
            if (FrozenFile.Capture(frozen.Role, frozen.Path) != frozen)
                throw new InvalidOperationException("Frozen original changed during collection: " + frozen.Role);
    }

    public void VerifyLoaded(string role, Assembly assembly)
    {
        var expected = Find(role);
        if (System.IO.Path.GetFullPath(assembly.Location) != expected.Path || assembly.ManifestModule.ModuleVersionId != expected.Mvid)
            throw new InvalidOperationException("Loaded path/MVID differs from prelaunch manifest for " + role);
        // Collection temporarily instruments copied DLLs. Compare original bytes
        // before and after collection, and path/MVID while those modules execute.
    }

    private void Compare(string sourceRole, string copiedRole)
    {
        var source = Find(sourceRole); var copied = Find(copiedRole);
        if (source.Sha256 != copied.Sha256 || source.Mvid != copied.Mvid)
            throw new InvalidOperationException("Runner copy differs from frozen original: " + sourceRole + " / " + copiedRole);
    }
}
