// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

const int NativeRidCount = 6;

var expectedIds = new HashSet<string>(StringComparer.Ordinal)
{
    "RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.PresentationCore", "RPF.PresentationFramework",
    "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml", "RPF.Wpf.Compatibility",
    "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Sdk",
};

var files = Directory.GetFiles(Path.GetFullPath("artifacts/packages"), "*.nupkg");

if (files.Length != expectedIds.Count)
{
    throw new InvalidDataException($"Expected {expectedIds.Count} packages; found {files.Length}.");
}

string? packageVersion = null;

foreach (var file in files)
{
    using var archive = ZipFile.OpenRead(file);
    var metadata = ReadMetadata(archive);
    var ns = metadata.Name.Namespace;
    var id = metadata.Element(ns + "id")?.Value ?? throw new InvalidDataException("Package ID is missing.");
    var version = metadata.Element(ns + "version")?.Value ?? throw new InvalidDataException("Package version is missing.");
    if (!expectedIds.Remove(id))
    {
        throw new InvalidDataException($"Unexpected or duplicate package: {id}");
    }

    packageVersion ??= version;
    if (version != packageVersion)
    {
        throw new InvalidDataException($"{id} version {version} differs from {packageVersion}.");
    }

    ValidatePayload(archive, id, version);
}

await Console.Out.WriteLineAsync($"All packages share version {packageVersion}; package IDs and payloads verified.");

static XElement ReadMetadata(ZipArchive archive)
{
    foreach (var entry in archive.Entries)
    {
        if (!entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
        {
            continue;
        }

        using var stream = entry.Open();
        var xml = XDocument.Load(stream);
        return xml.Root?.Element(xml.Root.Name.Namespace + "metadata") ?? throw new InvalidDataException("Package metadata is missing.");
    }

    throw new InvalidDataException("Package specification is missing.");
}

static void ValidatePayload(ZipArchive archive, string id, string version)
{
    var native = 0;
    foreach (var entry in archive.Entries)
    {
        if (entry.FullName.Contains("/native/", StringComparison.Ordinal))
        {
            native++;
        }

        if (entry.FullName.StartsWith("lib/", StringComparison.Ordinal) && entry.FullName.EndsWith(".dll", StringComparison.Ordinal))
        {
            ValidateAssembly(entry);
        }
    }

    if (id is "RPF.Native" or "RPF.Platform.Rust" && native != NativeRidCount)
    {
        throw new InvalidDataException($"{id} lacks {NativeRidCount} native RID assets.");
    }

    if (id != "RPF.Sdk")
    {
        return;
    }

    ValidateSdk(archive, version);
}

static void ValidateAssembly(ZipArchiveEntry entry)
{
    using var stream = entry.Open();
    using var copy = new MemoryStream();
    stream.CopyTo(copy);
    copy.Position = 0;
    using var pe = new PEReader(copy);
    var metadata = pe.GetMetadataReader();
    var assembly = metadata.GetString(metadata.GetAssemblyDefinition().Name);
    if (assembly.StartsWith("RPF.", StringComparison.Ordinal) || assembly is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml")
    {
        return;
    }

    throw new InvalidDataException($"Unexpected managed payload {assembly}.");
}

static void ValidateSdk(ZipArchive archive, string version)
{
    foreach (var expected in new[]
    {
        "Sdk/Sdk.props", "Sdk/Sdk.targets", "Sdk/WpfBootstrap.cs",
        "tools/net10.0/RPF.Xaml.Compiler.dll", "tools/net10.0/RPF.Xaml.Compiler.runtimeconfig.json",
    })
    {
        if (archive.GetEntry(expected) is null)
        {
            throw new InvalidDataException($"SDK payload missing {expected}.");
        }
    }

    foreach (var entry in archive.Entries)
    {
        if (entry.FullName.StartsWith("lib/", StringComparison.Ordinal))
        {
            throw new InvalidDataException("SDK must delegate runtime dependencies to first-party packages.");
        }
    }

    ValidateSdkVersion(archive, version);
}

static void ValidateSdkVersion(ZipArchive archive, string version)
{
    using var props = archive.GetEntry("Sdk/Sdk.props")!.Open();
    var document = XDocument.Load(props);
    string? bakedVersion = null;
    foreach (var group in document.Root?.Elements("PropertyGroup") ?? [])
    {
        bakedVersion = group.Element("RPFVersion")?.Value ?? bakedVersion;
    }

    if (bakedVersion == version)
    {
        return;
    }

    throw new InvalidDataException($"SDK package version {version} differs from baked runtime version {bakedVersion}.");
}
