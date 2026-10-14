using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace ViewportDesktopCapture;

internal static class Fingerprints
{
    internal static readonly string[] RuntimeProjects =
    [
        "RPF.Core", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework",
        "RPF.System.Xaml", "RPF.Wpf.Skia", "RPF.Viewport.Rust", "RPF.Platform.Rust",
    ];

    internal static string Sha(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    internal static SortedDictionary<string, string> Sources(Settings settings)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in new[] { "Program.cs", "OwnerLoop.cs", "ProbeChecks.cs", "ProbeScene.cs", "RetainingHostFactory.cs", "ViewportDesktopProbe.csproj" })
        {
            Add(Path.Combine(settings.ProbeSource, name));
        }
        foreach (var name in RuntimeProjects)
        {
            foreach (var path in Directory.EnumerateFiles(Path.Combine(settings.RuntimeSource, "src", name), "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(settings.RuntimeSource, path);
                if (relative.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                {
                    continue;
                }
                if (Path.GetExtension(path) is ".cs" or ".csproj" or ".props" or ".targets")
                {
                    Add(path);
                }
            }
        }
        foreach (var relative in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", "src/Directory.Build.props" })
        {
            var path = Path.Combine(settings.RuntimeSource, relative);
            if (File.Exists(path))
            {
                Add(path);
            }
        }
        foreach (var relative in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json" })
        {
            var path = Path.Combine(settings.Root, relative);
            if (File.Exists(path))
            {
                Add(path);
            }
        }
        return result;

        void Add(string path) => result.Add(Path.GetRelativePath(settings.Root, path), Sha(path));
    }

    internal static object[] GuardRuntimeBundle(Settings settings)
    {
        var bundle = Path.GetDirectoryName(settings.ProbeBinary)!;
        return new[]
        {
            "PresentationFramework.dll", "PresentationCore.dll", "RPF.Core.dll", "RPF.WindowsBase.dll",
            "System.Xaml.dll", "RPF.Wpf.Skia.dll", "RPF.Platform.Rust.dll", "RPF.Viewport.Rust.dll",
        }.Select(name =>
        {
            var project = name == "RPF.Viewport.Rust.dll" ? "RPF.Viewport.Rust" : "RPF.Platform.Rust";
            var reference = Path.Combine(settings.RuntimeSource, "src", project, "bin", "Release", "net10.0", name);
            var deployed = Path.Combine(bundle, name);
            var expected = Sha(reference);
            if (Sha(deployed) != expected)
            {
                throw new InvalidOperationException($"Refresh deployed {name} from {reference} before final capture.");
            }
            return (object)new { name, deployed, reference, sha256 = expected };
        }).ToArray();
    }

    internal static object[] Binaries(Settings settings)
    {
        var bundle = Path.GetDirectoryName(settings.ProbeBinary)!;
        return Directory.EnumerateFiles(bundle, "*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".dll" or ".so" or ".json")
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => (object)new { path, sha256 = Sha(path), bytes = new FileInfo(path).Length, module = Module(path) }).ToArray();
    }

    internal static object Png(string path)
    {
        using var input = File.OpenRead(path);
        Span<byte> header = stackalloc byte[24];
        input.ReadExactly(header);
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (!header[..8].SequenceEqual(signature) || !header[12..16].SequenceEqual("IHDR"u8))
        {
            throw new InvalidDataException($"No actual PNG header in {path}.");
        }
        var width = BinaryPrimitives.ReadInt32BigEndian(header[16..20]);
        var height = BinaryPrimitives.ReadInt32BigEndian(header[20..24]);
        if (width != 320 || height != 320)
        {
            throw new InvalidDataException($"Capture {path} is {width}x{height}, expected the real probe's 320x320 client.");
        }
        return new { path, sha256 = Sha(path), bytes = input.Length, width, height };
    }

    private static object? Module(string path)
    {
        if (Path.GetExtension(path) != ".dll")
        {
            return null;
        }
        using var input = File.OpenRead(path);
        using var image = new PEReader(input);
        if (!image.HasMetadata)
        {
            return null;
        }
        var metadata = image.GetMetadataReader();
        var module = metadata.GetModuleDefinition();
        var assembly = metadata.GetAssemblyDefinition();
        return new { name = metadata.GetString(assembly.Name), version = assembly.Version.ToString(), mvid = metadata.GetGuid(module.Mvid) };
    }
}
