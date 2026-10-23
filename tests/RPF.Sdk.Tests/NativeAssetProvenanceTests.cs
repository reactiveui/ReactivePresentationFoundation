// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks native artifact provenance against isolated native source trees.</summary>
public sealed class NativeAssetProvenanceTests
{
    /// <summary>The native source directory.</summary>
    private const string NativeDirectory = "native";

    /// <summary>The fixture runtime identifier.</summary>
    private const string RuntimeIdentifier = "win-x64";

    /// <summary>The ARM64 Windows fixture runtime identifier.</summary>
    private const string ArmRuntimeIdentifier = "win-arm64";

    /// <summary>The fixture window library name.</summary>
    private const string WindowLibrary = "rpf_window.dll";

    /// <summary>The fixture geometry library name.</summary>
    private const string GeometryLibrary = "rpf_native.dll";

    /// <summary>The fixture window crate source input.</summary>
    private const string WindowSource = "native/rpf-window/src/lib.rs";

    /// <summary>The number of hexadecimal characters in a SHA256 digest.</summary>
    private const int HashLength = 64;

    /// <summary>The manifest files collection property.</summary>
    private const string ManifestFiles = "files";

    /// <summary>The manifest byte limit.</summary>
    private const int ManifestByteLimit = 16 * 1024;

    /// <summary>The source file byte limit.</summary>
    private const int SourceByteLimit = 4 * 1024 * 1024;

    /// <summary>The native source tree entry limit.</summary>
    private const int SourceEntryLimit = 1024;

    /// <summary>The isolated fixture directory.</summary>
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));

    /// <summary>Rejects native binaries without a manifest.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateMissingManifestRejectsAssets()
    {
        CreateFixture();
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Accepts the manifest written for the current source and binaries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateMatchingManifestAcceptsAssets()
    {
        CreateFixture();
        WriteManifest();
        Validate();
        await Assert.That(File.Exists(ManifestPath())).IsTrue();
    }

    /// <summary>Rejects a source change in either crate or dependency lock file.</summary>
    /// <param name="path">The relative source input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("native/rpf-native/src/NativeExports.cs")]
    [Arguments(WindowSource)]
    [Arguments("Directory.Build.props")]
    [Arguments("Directory.Build.targets")]
    [Arguments("Directory.Packages.props")]
    [Arguments("global.json")]
    [Arguments("native/rpf-native/Rpf.Native.csproj")]
    [Arguments("native/rpf-window/Cargo.lock")]
    public async Task ValidateStaleSourceRejectsAssets(string path)
    {
        CreateFixture();
        WriteManifest();
        await File.AppendAllTextAsync(Path.Combine(_directory, path), "// modified\n");
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects missing or tampered binaries.</summary>
    /// <param name="missing">Whether to remove the binary.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValidateInconsistentBinaryRejectsAssets(bool missing)
    {
        CreateFixture();
        WriteManifest();
        var path = Path.Combine(Assets(), WindowLibrary);
        if (missing)
        {
            File.Delete(path);
        }
        else
        {
            await File.WriteAllTextAsync(path, "changed binary");
        }

        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a manifest for a different target architecture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateWrongRidRejectsAssets()
    {
        CreateFixture();
        WriteManifest();
        var json = await File.ReadAllTextAsync(ManifestPath());
        await File.WriteAllTextAsync(ManifestPath(), json.Replace(RuntimeIdentifier, ArmRuntimeIdentifier, StringComparison.Ordinal));
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a manifest file entry that escapes the artifact directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidatePathEscapeRejectsManifest()
    {
        CreateFixture();
        WriteManifest();
        var json = await File.ReadAllTextAsync(ManifestPath());
        await File.WriteAllTextAsync(ManifestPath(), json.Replace(WindowLibrary, "../rpf_window.dll", StringComparison.Ordinal));
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects malformed manifests and unsupported schema versions.</summary>
    /// <param name="json">The invalid manifest content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("{")]
    [Arguments("{}")]
    [Arguments("[]")]
    public async Task ValidateMalformedManifestRejectsAssets(string json)
    {
        CreateFixture();
        await File.WriteAllTextAsync(ManifestPath(), json);
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects an artifact set assembled from different native builds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateMixedLibrariesRejectsAssets()
    {
        CreateFixture();
        WriteManifest();
        File.Copy(Path.Combine(Assets(), GeometryLibrary), Path.Combine(Assets(), WindowLibrary), overwrite: true);
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Ignores checkout line endings and directory enumeration order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputeSourceFingerprintNormalizesCheckout()
    {
        CreateFixture();
        var first = RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory);
        foreach (var path in Directory.EnumerateFiles(Path.Combine(_directory, NativeDirectory), "*", SearchOption.AllDirectories))
        {
            var content = await File.ReadAllTextAsync(path);
            File.Delete(path);
            await File.WriteAllTextAsync(path, content.Replace("\n", "\r\n", StringComparison.Ordinal));
        }

        var second = RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory);
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(second.Length).IsEqualTo(HashLength);
    }

    /// <summary>Includes source paths in the fingerprint.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputeSourceFingerprintDetectsRenamedSource()
    {
        CreateFixture();
        var first = RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory);
        File.Move(Path.Combine(_directory, WindowSource), Path.Combine(_directory, "native/rpf-window/src/renamed.rs"));
        await Assert.That(RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory)).IsNotEqualTo(first);
    }

    /// <summary>Rejects source edits made after compilation began.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriteManifestRejectsSourceChangedDuringBuild()
    {
        CreateFixture();
        var fingerprint = RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory);
        await File.AppendAllTextAsync(Path.Combine(_directory, WindowSource), "// build-time edit\n");
        await Assert.That(() => RPF.BuildTools.NativeAssetProvenance.WriteManifest(_directory, Assets(), RuntimeIdentifier, fingerprint)).Throws<InvalidDataException>();
        await Assert.That(File.Exists(ManifestPath())).IsFalse();
    }

    /// <summary>Keeps test support libraries outside production provenance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriteManifestIncludesOnlyProductionLibraries()
    {
        CreateFixture();
        const string TestLibrary = "rpf_window_tests.dll";
        await File.WriteAllTextAsync(Path.Combine(Assets(), TestLibrary), "test support fixture");
        WriteManifest();
        Validate();
        await Assert.That(await File.ReadAllTextAsync(ManifestPath())).DoesNotContain(TestLibrary);
    }

    /// <summary>Uses a complete local set when downloaded binaries fail their manifest.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectDirectoryFallsBackFromInvalidDownload()
    {
        CreateFixture();
        WriteManifest();
        var downloaded = CreateDownloadedFixture();
        await File.WriteAllTextAsync(Path.Combine(downloaded, WindowLibrary), "outdated download");
        var selected = RPF.BuildTools.NativeAssetProvenance.SelectDirectory(
            downloaded,
            Assets(),
            RuntimeIdentifier,
            RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory));
        await Assert.That(selected).IsEqualTo(Assets());
        await Assert.That(await File.ReadAllTextAsync(Path.Combine(downloaded, WindowLibrary))).IsEqualTo("outdated download");
    }

    /// <summary>Rejects incomplete candidates instead of combining their libraries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectDirectoryDoesNotMixIncompleteCandidates()
    {
        CreateFixture();
        WriteManifest();
        var downloaded = CreateDownloadedFixture();
        File.Delete(Path.Combine(downloaded, WindowLibrary));
        File.Delete(Path.Combine(Assets(), GeometryLibrary));
        await Assert.That(() => RPF.BuildTools.NativeAssetProvenance.SelectDirectory(
            downloaded,
            Assets(),
            RuntimeIdentifier,
            RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory))).Throws<InvalidDataException>();
    }

    /// <summary>Selects platform filenames for each additional supported runtime identifier.</summary>
    /// <param name="rid">The runtime identifier.</param>
    /// <param name="geometry">The geometry filename.</param>
    /// <param name="window">The window filename.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ArmRuntimeIdentifier, GeometryLibrary, WindowLibrary)]
    [Arguments("linux-x64", "librpf_native.so", "librpf_window.so")]
    [Arguments("linux-arm64", "librpf_native.so", "librpf_window.so")]
    [Arguments("osx-x64", "librpf_native.dylib", "librpf_window.dylib")]
    [Arguments("osx-arm64", "librpf_native.dylib", "librpf_window.dylib")]
    public async Task WriteManifestSupportsPlatformFilenames(string rid, string geometry, string window)
    {
        CreateFixture();
        if (!string.Equals(geometry, GeometryLibrary, StringComparison.Ordinal))
        {
            File.Move(Path.Combine(Assets(), GeometryLibrary), Path.Combine(Assets(), geometry));
            File.Move(Path.Combine(Assets(), WindowLibrary), Path.Combine(Assets(), window));
        }

        RPF.BuildTools.NativeAssetProvenance.WriteManifest(_directory, Assets(), rid);
        RPF.BuildTools.NativeAssetProvenance.Validate(Assets(), rid, RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory));
        var manifest = await File.ReadAllTextAsync(ManifestPath());
        await Assert.That(manifest).Contains(geometry);
        await Assert.That(manifest).Contains(window);
    }

    /// <summary>Falls back when additional binary format validation rejects a download.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectDirectoryFallsBackAfterFormatValidation()
    {
        CreateFixture();
        WriteManifest();
        var downloaded = CreateDownloadedFixture();
        var selected = RPF.BuildTools.NativeAssetProvenance.SelectDirectory(
            downloaded,
            Assets(),
            RuntimeIdentifier,
            RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory),
            static (path, _) =>
            {
                if (!string.Equals(Path.GetFileName(Path.GetDirectoryName(path)), "downloaded", StringComparison.Ordinal))
                {
                    return;
                }

                throw new InvalidDataException("Downloaded binary format rejected.");
            });
        await Assert.That(selected).IsEqualTo(Assets());
    }

    /// <summary>Rejects malformed digest lengths and hexadecimal characters.</summary>
    /// <param name="invalidHex">Whether to preserve the length but use non-hexadecimal text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValidateMalformedBinaryDigestRejectsAssets(bool invalidHex)
    {
        CreateFixture();
        WriteManifest();
        var manifest = await ReadManifestAsync();
        var file = manifest[ManifestFiles]?[0]?.AsObject() ?? throw new InvalidDataException("Fixture file entry is missing.");
        file["sha256"] = invalidHex ? new string('G', HashLength) : "bad";
        await File.WriteAllTextAsync(ManifestPath(), manifest.ToJsonString());
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects duplicate JSON keys instead of accepting their last value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateDuplicateJsonKeysRejectsManifest()
    {
        CreateFixture();
        WriteManifest();
        var manifest = await File.ReadAllTextAsync(ManifestPath());
        await File.WriteAllTextAsync(ManifestPath(), manifest.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"schemaVersion\":1", StringComparison.Ordinal));
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects missing production entries and invalid file arrays.</summary>
    /// <param name="shape">The malformed file collection shape.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("null-files")]
    [Arguments("missing-library")]
    [Arguments("null-entry")]
    public async Task ValidateMalformedFileCollectionRejectsAssets(string shape)
    {
        CreateFixture();
        WriteManifest();
        var manifest = await ReadManifestAsync();
        var files = manifest[ManifestFiles]?.AsArray() ?? throw new InvalidDataException("Fixture file collection is missing.");
        if (shape is "null-files")
        {
            manifest[ManifestFiles] = null;
        }
        else if (shape is "missing-library")
        {
            files.RemoveAt(0);
        }
        else
        {
            files[0] = null;
        }

        await File.WriteAllTextAsync(ManifestPath(), manifest.ToJsonString());
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a duplicate production filename.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateDuplicateLibraryRejectsAssets()
    {
        CreateFixture();
        WriteManifest();
        var manifest = await ReadManifestAsync();
        var file = manifest[ManifestFiles]?[1]?.AsObject() ?? throw new InvalidDataException("Fixture file entry is missing.");
        file["name"] = GeometryLibrary;
        await File.WriteAllTextAsync(ManifestPath(), manifest.ToJsonString());
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects manifests exceeding the bounded input size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateOversizedManifestRejectsAssets()
    {
        CreateFixture();
        await File.WriteAllBytesAsync(ManifestPath(), new byte[ManifestByteLimit + 1]);
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects empty production binaries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateEmptyBinaryRejectsAssets()
    {
        CreateFixture();
        WriteManifest();
        await File.WriteAllBytesAsync(Path.Combine(Assets(), WindowLibrary), []);
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects missing crate inputs.</summary>
    /// <param name="relative">The file or directory to remove.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("native/rpf-native/Rpf.Native.csproj")]
    [Arguments("native/rpf-window/Cargo.lock")]
    [Arguments("native/rpf-window/src")]
    [Arguments("native/rpf-native/src")]
    public async Task ComputeSourceFingerprintRejectsMissingInputs(string relative)
    {
        CreateFixture();
        var path = Path.Combine(_directory, relative);
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
        else
        {
            File.Delete(path);
        }

        await Assert.That(() => RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects oversized crate source files.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputeSourceFingerprintRejectsOversizedInput()
    {
        CreateFixture();
        await File.WriteAllBytesAsync(Path.Combine(_directory, WindowSource), new byte[SourceByteLimit + 1]);
        await Assert.That(() => RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory)).Throws<InvalidDataException>();
    }

    /// <summary>Bounds traversal of unexpectedly large source trees.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputeSourceFingerprintRejectsOversizedTree()
    {
        CreateFixture();
        var directory = Path.GetDirectoryName(Path.Combine(_directory, WindowSource)) ?? throw new InvalidDataException("Fixture source directory is missing.");
        for (var index = 0; index <= SourceEntryLimit; index++)
        {
            await File.WriteAllTextAsync(Path.Combine(directory, $"module{index}.rs"), string.Empty);
        }

        await Assert.That(() => RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory)).Throws<InvalidDataException>();
    }

    /// <summary>Includes nested modules and optional crate build scripts.</summary>
    /// <param name="relative">The additional source input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("native/rpf-window/src/nested/module.rs")]
    [Arguments("native/rpf-native/src/nested/Geometry.cs")]
    public async Task ComputeSourceFingerprintIncludesAdditionalInputs(string relative)
    {
        CreateFixture();
        var fingerprint = RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory);
        var path = Path.Combine(_directory, relative);
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidDataException("Fixture parent directory is missing.");
        _ = Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(path, "fn extra() {}\n");
        await Assert.That(RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory)).IsNotEqualTo(fingerprint);
    }

    /// <summary>Rejects symbolic links inside an artifact set on Unix hosts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateSymbolicLinkRejectsAssets()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Symbolic-link fixtures run on Unix hosts without requiring Windows privileges.");
        }

        CreateFixture();
        WriteManifest();
        var target = Path.Combine(_directory, "external.dll");
        var path = Path.Combine(Assets(), WindowLibrary);
        File.Move(path, target);
        _ = File.CreateSymbolicLink(path, target);
        await Assert.That(() => Validate()).Throws<InvalidDataException>();
    }

    /// <summary>Removes the isolated test files.</summary>
    [After(Test)]
    public void Cleanup()
    {
        if (!Directory.Exists(_directory))
        {
            return;
        }

        Directory.Delete(_directory, recursive: true);
    }

    /// <summary>Creates two source crates and two production binary fixtures.</summary>
    private void CreateFixture()
    {
        foreach (var crate in new[] { "rpf-window" })
        {
            var directory = Path.Combine(_directory, NativeDirectory, crate);
            _ = Directory.CreateDirectory(Path.Combine(directory, "src"));
            File.WriteAllText(Path.Combine(directory, "Cargo.toml"), "[package]\nname = \"test\"\n");
            File.WriteAllText(Path.Combine(directory, "Cargo.lock"), "version = 4\n");
            File.WriteAllText(Path.Combine(directory, "src", "lib.rs"), "pub fn example() {}\n");
        }

        var geometryDirectory = Path.Combine(_directory, NativeDirectory, "rpf-native");
        _ = Directory.CreateDirectory(Path.Combine(geometryDirectory, "src"));
        File.WriteAllText(Path.Combine(geometryDirectory, "Rpf.Native.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />\n");
        File.WriteAllText(Path.Combine(geometryDirectory, "src", "NativeExports.cs"), "public static class NativeExports {}\n");
        foreach (var config in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json" })
        {
            File.WriteAllText(Path.Combine(_directory, config), "fixture configuration\n");
        }

        _ = Directory.CreateDirectory(Assets());
        File.WriteAllText(Path.Combine(Assets(), GeometryLibrary), "native fixture");
        File.WriteAllText(Path.Combine(Assets(), WindowLibrary), "window fixture");
    }

    /// <summary>Returns the native fixture directory.</summary>
    /// <returns>The fixture path.</returns>
    private string Assets() => Path.Combine(_directory, "assets");

    /// <summary>Copies the complete local fixture into a download directory.</summary>
    /// <returns>The downloaded fixture directory.</returns>
    private string CreateDownloadedFixture()
    {
        var directory = Path.Combine(_directory, "downloaded");
        _ = Directory.CreateDirectory(directory);
        foreach (var path in Directory.EnumerateFiles(Assets()))
        {
            File.Copy(path, Path.Combine(directory, Path.GetFileName(path)));
        }

        return directory;
    }

    /// <summary>Returns the manifest fixture path.</summary>
    /// <returns>The manifest path.</returns>
    private string ManifestPath() => Path.Combine(Assets(), RPF.BuildTools.NativeAssetProvenance.ManifestName);

    /// <summary>Reads the fixture manifest as a mutable JSON object.</summary>
    /// <returns>The fixture manifest object.</returns>
    private async Task<System.Text.Json.Nodes.JsonObject> ReadManifestAsync() =>
        System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(ManifestPath())) as System.Text.Json.Nodes.JsonObject ??
        throw new InvalidDataException("Fixture manifest object is missing.");

    /// <summary>Writes the fixture manifest.</summary>
    private void WriteManifest() => RPF.BuildTools.NativeAssetProvenance.WriteManifest(_directory, Assets(), RuntimeIdentifier);

    /// <summary>Checks the fixture against its current source.</summary>
    private void Validate() => RPF.BuildTools.NativeAssetProvenance.Validate(Assets(), RuntimeIdentifier, RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(_directory));
}
