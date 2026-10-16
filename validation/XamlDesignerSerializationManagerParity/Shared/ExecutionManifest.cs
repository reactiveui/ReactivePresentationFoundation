using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace XamlDesignerSerializationManagerParity.Validation;

public sealed record FrozenFile(string Role, string Path, string Sha256, Guid? Mvid)
{
    public static FrozenFile Capture(string role, string path)
    {
        path = System.IO.Path.GetFullPath(path);
        Guid? mvid = null;
        if (System.IO.Path.GetExtension(path) == ".dll")
        {
            using var pe = new PEReader(File.OpenRead(path));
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
    public static ExecutionManifest Read(string path) => JsonSerializer.Deserialize<ExecutionManifest>(File.ReadAllText(path)) ?? throw new InvalidOperationException("Missing execution manifest.");
    public FrozenFile Find(string role) => Files.Single(file => file.Role == role);
    public void VerifyFiles()
    {
        foreach (var file in Files)
            if (FrozenFile.Capture(file.Role, file.Path) != file) throw new InvalidOperationException("Frozen input changed: " + file.Path);
        foreach (var name in new[] { "PresentationFramework", "PresentationCore", "RPF.WindowsBase", "WindowsBase", "System.Xaml", "RPF.Core" })
            foreach (var extension in new[] { ".dll", ".pdb" }) Compare("actor/" + name + extension, "runner/" + name + extension);
        Compare("canonical-caller", "runner/XamlDesignerSerializationManagerParity.Genuine.dll");
        Compare("canonical-caller-pdb", "runner/XamlDesignerSerializationManagerParity.Genuine.pdb");
    }
    public void VerifyOriginalsDuringCollection()
    {
        foreach (var file in Files.Where(file => file.Role.StartsWith("actor/", StringComparison.Ordinal) || file.Role.StartsWith("canonical-caller", StringComparison.Ordinal)))
            if (FrozenFile.Capture(file.Role, file.Path) != file) throw new InvalidOperationException("Original changed during collection: " + file.Path);
    }
    public void VerifyLoaded(Assembly assembly)
    {
        var file = Find("runner/" + System.IO.Path.GetFileName(assembly.Location));
        if (System.IO.Path.GetFullPath(assembly.Location) != file.Path || assembly.ManifestModule.ModuleVersionId != file.Mvid)
            throw new InvalidOperationException("Runtime path/MVID mismatch: " + assembly.FullName);
        // Instrumentation temporarily changes runner bytes; the prelaunch and
        // post-restoration hashes establish identity. Runtime checks bind paths/MVIDs.
    }
    private void Compare(string first, string second)
    {
        if (Find(first).Sha256 != Find(second).Sha256 || Find(first).Mvid != Find(second).Mvid)
            throw new InvalidOperationException("Original/copy mismatch: " + first + " / " + second);
    }
}
