using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

internal static class ProbeEvidence
{
    internal sealed record FileIdentity(string Path, bool Exists, long Bytes, string? Sha256);
    internal sealed record AssemblyIdentity(string Name, FileIdentity File, Guid Mvid, string? TargetFramework);
    internal sealed record Identity(FileIdentity[] Source, FileIdentity[] ProbeSource, AssemblyIdentity[] Assemblies, string Framework, string RuntimeVersion, string Os, string ProcessArchitecture, bool ServerGc, int ProcessId);

    internal static Identity Capture(string sourceRoot)
    {
        var source = new[]
        {
            "src/RPF.PresentationFramework/ProgressBar.cs",
            "src/RPF.PresentationFramework/ProgressBar.Indeterminate.cs",
            "src/RPF.PresentationFramework/FrameworkElement.cs",
            "src/RPF.PresentationFramework/FrameworkElement.Lifecycle.cs",
            "src/RPF.PresentationCore/UIElement.cs",
            "src/RPF.PresentationCore/Visual.cs",
        }.Select(relative => FileGuard(Path.Combine(sourceRoot, relative))).ToArray();
        if (!source[0].Exists) throw new InvalidDataException("Actual ProgressBar source input is missing.");
        var authored = Path.GetDirectoryName(CallerSource())!;
        var probeSource = new[] { "Program.cs", "ProbeEvidence.cs", "ProgressConstructionProbe.csproj" }
            .Select(name => FileGuard(Path.Combine(authored, name))).ToArray();
        if (probeSource.Any(file => !file.Exists)) throw new InvalidDataException("Actual compiled probe's source/project guard is missing.");
        var adjacent = Path.GetDirectoryName(typeof(ProgressBar).Assembly.Location)!;
        var runtime = new[] { "RPF.Core.dll", "RPF.WindowsBase.dll", "PresentationCore.dll", "PresentationFramework.dll" }
            .Select(name => ReadAssembly(Path.Combine(adjacent, name))).ToArray();
        return new(source, probeSource, [ReadAssembly(typeof(ProbeEvidence).Assembly.Location), .. runtime],
            RuntimeInformation.FrameworkDescription, Environment.Version.ToString(), RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(), System.Runtime.GCSettings.IsServerGC, Environment.ProcessId);
    }

    internal static void RequireSame(Identity before, Identity after)
    {
        if (!before.Source.SequenceEqual(after.Source) || !before.ProbeSource.SequenceEqual(after.ProbeSource) || !before.Assemblies.SequenceEqual(after.Assemblies))
            throw new InvalidDataException("Probe source, selected control context, compiled probe or referenced runtime identity changed during measurement.");
    }

    private static string CallerSource([CallerFilePath] string path = "") => path;

    private static FileIdentity FileGuard(string path)
    {
        path = Path.GetFullPath(path);
        if (!File.Exists(path)) return new(path, false, 0, null);
        using var input = File.OpenRead(path);
        return new(path, true, input.Length, Convert.ToHexStringLower(SHA256.HashData(input)));
    }

    private static AssemblyIdentity ReadAssembly(string path)
    {
        var file = FileGuard(path);
        if (!file.Exists) throw new InvalidDataException("Genuine runtime/probe DLL is missing: " + path);
        var assembly = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(candidate => !candidate.IsDynamic && candidate.Location == file.Path);
        if (assembly is null)
        {
            // Core is a referenced genuine input but may remain unopened by default construction.
            return ReadMetadata(file);
        }

        return new(assembly.GetName().Name!, file, assembly.ManifestModule.ModuleVersionId,
            assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName);
    }

    private static AssemblyIdentity ReadMetadata(FileIdentity file)
    {
        using var input = File.OpenRead(file.Path);
        using var pe = new System.Reflection.PortableExecutable.PEReader(input);
        var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
        var module = metadata.GetModuleDefinition();
        return new(metadata.GetString(metadata.GetAssemblyDefinition().Name), file, metadata.GetGuid(module.Mvid), ReadTargetFramework(metadata));
    }

    private static string? ReadTargetFramework(System.Reflection.Metadata.MetadataReader metadata)
    {
        foreach (var handle in metadata.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = metadata.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != System.Reflection.Metadata.HandleKind.MemberReference) continue;
            var constructor = metadata.GetMemberReference((System.Reflection.Metadata.MemberReferenceHandle)attribute.Constructor);
            if (constructor.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference) continue;
            var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)constructor.Parent);
            if (metadata.GetString(type.Name) != nameof(TargetFrameworkAttribute) || metadata.GetString(type.Namespace) != "System.Runtime.Versioning") continue;
            var blob = metadata.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() != 1) throw new InvalidDataException("Target-framework metadata prolog differs.");
            return blob.ReadSerializedString();
        }

        return null;
    }
}
