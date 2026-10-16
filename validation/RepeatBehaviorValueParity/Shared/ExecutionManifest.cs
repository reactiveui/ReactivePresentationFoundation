using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace RepeatBehaviorValueParityValidation;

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

public sealed record ExecutionManifest(DateTime CreatedUtc, FrozenFile[] Files)
{
    public static ExecutionManifest Read(string path) => JsonSerializer.Deserialize<ExecutionManifest>(File.ReadAllText(path)) ?? throw new InvalidOperationException("Missing execution manifest.");

    public FrozenFile Find(string role) => Files.Single(file => file.Role == role);

    public void VerifyFiles()
    {
        foreach (var frozen in Files)
        {
            var current = FrozenFile.Capture(frozen.Role, frozen.Path);
            if (current != frozen) throw new InvalidOperationException("Frozen input changed: " + frozen.Role + " at " + frozen.Path);
        }

        Compare("actor-dll", "loaded-dll");
        Compare("actor-pdb", "loaded-pdb");
        Compare("canonical-caller", "loaded-caller");
    }

    public void VerifyLoaded(string role, Assembly assembly)
    {
        var expected = Find(role);
        if (!string.Equals(System.IO.Path.GetFullPath(assembly.Location), expected.Path, StringComparison.Ordinal))
            throw new InvalidOperationException("Unexpected runtime assembly path for " + role + ": " + assembly.Location);
        if (assembly.ManifestModule.ModuleVersionId != expected.Mvid)
            throw new InvalidOperationException("Unexpected runtime MVID for " + role);
        // Microsoft coverage temporarily instruments the copied DLLs on disk. Their
        // original SHA is verified before collection and after restoration; the
        // running module remains bound to its frozen path and original MVID here.
    }

    public void VerifyOriginalsDuringCollection()
    {
        foreach (var role in new[] { "actor-dll", "actor-pdb", "canonical-caller" })
        {
            var frozen = Find(role);
            if (FrozenFile.Capture(role, frozen.Path) != frozen)
                throw new InvalidOperationException("Frozen original input changed during collection: " + role);
        }
    }

    private void Compare(string firstRole, string secondRole)
    {
        var first = Find(firstRole);
        var second = Find(secondRole);
        if (first.Sha256 != second.Sha256 || first.Mvid != second.Mvid)
            throw new InvalidOperationException("Frozen and copied inputs differ: " + firstRole + " / " + secondRole);
    }
}
