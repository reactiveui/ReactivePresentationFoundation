// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks adapter release inputs using isolated source and binary-header fixtures.</summary>
public sealed class ServoAdapterProvenanceTests
{
    /// <summary>The Windows x64 fixture target.</summary>
    private const string WindowsX64Rid = "win-x64";

    /// <summary>The native source directory.</summary>
    private const string NativeDirectory = "native";

    /// <summary>The adapter project directory.</summary>
    private const string AdapterDirectory = "rpf-servo";

    /// <summary>A deterministic source mutation.</summary>
    private const string SourceChange = "// changed\n";

    /// <summary>The fixture repository.</summary>
    private readonly string _root = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));

    /// <summary>Accepts each desktop binary format and architecture without executing native code.</summary>
    /// <param name="rid">The fixture target.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(WindowsX64Rid)]
    [Arguments("win-arm64")]
    [Arguments("linux-x64")]
    [Arguments("linux-arm64")]
    [Arguments("osx-x64")]
    [Arguments("osx-arm64")]
    public async Task ValidateMatchingDesktopHeaderAcceptsAdapter(string rid)
    {
        var directory = CreateFixture(rid);
        var fingerprint = Fingerprint();
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, rid, fingerprint);
        RPF.BuildTools.ServoAdapterProvenance.Validate(directory, rid, fingerprint);
        await Assert.That(File.Exists(Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.ManifestName))).IsTrue();
    }

    /// <summary>Rejects an existing adapter binary without build provenance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateMissingManifestRejectsAdapter()
    {
        var directory = CreateFixture(WindowsX64Rid);
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Validate(directory, WindowsX64Rid, Fingerprint())).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a source tree missing a required NativeAOT input.</summary>
    /// <param name="input">The removed input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Rpf.Servo.csproj")]
    [Arguments("src/Adapter.cs")]
    public async Task ComputeSourceFingerprintMissingInputRejectsAdapter(string input)
    {
        _ = CreateFixture(WindowsX64Rid);
        File.Delete(Path.Combine(_root, NativeDirectory, AdapterDirectory, input));
        await Assert.That(() => Fingerprint()).Throws<InvalidDataException>();
    }

    /// <summary>Rejects source and project-file changes after an adapter build.</summary>
    /// <param name="input">The modified source input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("src/Adapter.cs")]
    [Arguments("Rpf.Servo.csproj")]
    [Arguments("Adapter.Extensions.cs")]
    [Arguments("engine-extension.rs")]
    public async Task ValidateStaleSourceRejectsAdapter(string input)
    {
        var directory = CreateFixture(WindowsX64Rid);
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, WindowsX64Rid, Fingerprint());
        await File.AppendAllTextAsync(Path.Combine(_root, NativeDirectory, AdapterDirectory, input), SourceChange);
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Validate(directory, WindowsX64Rid, Fingerprint())).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a root configuration change that changes Native AOT compilation.</summary>
    /// <param name="input">The changed build configuration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Directory.Build.props")]
    [Arguments("Directory.Build.targets")]
    [Arguments("Directory.Packages.props")]
    [Arguments("global.json")]
    public async Task ValidateStaleBuildConfigurationRejectsAdapter(string input)
    {
        var directory = CreateFixture(WindowsX64Rid);
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, WindowsX64Rid, Fingerprint());
        await File.AppendAllTextAsync(Path.Combine(_root, input), SourceChange);
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Validate(directory, WindowsX64Rid, Fingerprint())).Throws<InvalidDataException>();
    }

    /// <summary>Rejects publishing provenance after compilation inputs have changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriteManifestSourceChangesDuringBuildRejectsAdapter()
    {
        var directory = CreateFixture(WindowsX64Rid);
        var fingerprint = Fingerprint();
        await File.AppendAllTextAsync(Path.Combine(_root, NativeDirectory, AdapterDirectory, "src", "Adapter.cs"), SourceChange);
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, WindowsX64Rid, fingerprint)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects a different machine architecture even when its binary digest matches the manifest.</summary>
    /// <param name="rid">The manifest target.</param>
    /// <param name="otherRid">The wrong binary architecture.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(WindowsX64Rid, "win-arm64")]
    [Arguments("linux-arm64", "linux-x64")]
    [Arguments("osx-x64", "osx-arm64")]
    public async Task ValidateWrongArchitectureRejectsMatchingDigest(string rid, string otherRid)
    {
        var directory = CreateFixture(rid);
        var fingerprint = Fingerprint();
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, rid, fingerprint);
        var path = Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.LibraryName(rid));
        await File.WriteAllBytesAsync(path, Header(otherRid));
        var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(path)));
        var manifest = Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.ManifestName);
        var value = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(manifest)) ?? throw new InvalidDataException("Missing fixture manifest.");
        value["sha256"] = digest;
        await File.WriteAllTextAsync(manifest, value.ToJsonString());
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Validate(directory, rid, fingerprint)).Throws<InvalidDataException>();
    }

    /// <summary>Keeps validated package bytes isolated from later changes to the artifact directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SnapshotRemainsValidAfterOriginalBinaryChanges()
    {
        const string Rid = "linux-arm64";
        var directory = CreateFixture(Rid);
        var fingerprint = Fingerprint();
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, Rid, fingerprint);
        var snapshot = Path.Combine(_root, "snapshot");
        RPF.BuildTools.ServoAdapterProvenance.Snapshot(directory, snapshot, Rid, fingerprint);
        await File.WriteAllTextAsync(Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.LibraryName(Rid)), "tampered");
        RPF.BuildTools.ServoAdapterProvenance.Validate(snapshot, Rid, fingerprint);
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Validate(directory, Rid, fingerprint)).Throws<InvalidDataException>();
    }

    /// <summary>Rejects missing or tampered binaries before creating package inputs.</summary>
    /// <param name="missing">Whether the source binary is missing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SnapshotInvalidBinaryCreatesNoPackageInputs(bool missing)
    {
        const string Rid = "osx-arm64";
        var directory = CreateFixture(Rid);
        var fingerprint = Fingerprint();
        RPF.BuildTools.ServoAdapterProvenance.WriteManifest(_root, directory, Rid, fingerprint);
        var binary = Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.LibraryName(Rid));
        if (missing)
        {
            File.Delete(binary);
        }
        else
        {
            await File.WriteAllTextAsync(binary, "tampered");
        }

        var snapshot = Path.Combine(_root, "snapshot");
        await Assert.That(() => RPF.BuildTools.ServoAdapterProvenance.Snapshot(directory, snapshot, Rid, fingerprint)).Throws<InvalidDataException>();
        await Assert.That(Directory.Exists(snapshot)).IsFalse();
    }

    /// <summary>Excludes generated build output from adapter fingerprints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComputeSourceFingerprintIgnoresBuildOutputs()
    {
        _ = CreateFixture(WindowsX64Rid);
        var before = Fingerprint();
        foreach (var name in new[] { "target", "bin", "obj", "artifacts" })
        {
            var output = Path.Combine(_root, NativeDirectory, AdapterDirectory, name);
            _ = Directory.CreateDirectory(output);
            await File.WriteAllTextAsync(Path.Combine(output, "generated"), "output");
        }

        await Assert.That(Fingerprint()).IsEqualTo(before);
    }

    /// <summary>Removes isolated fixture files.</summary>
    [After(Test)]
    public void Cleanup()
    {
        if (!Directory.Exists(_root))
        {
            return;
        }

        Directory.Delete(_root, recursive: true);
    }

    /// <summary>Produces a header fixture, without claiming a loadable native library.</summary>
    /// <param name="rid">The fixture RID.</param>
    /// <returns>The format and architecture header bytes.</returns>
    private static byte[] Header(string rid)
    {
        const int HeaderLength = 128;
        const int PeOffsetPosition = 60;
        const byte PeHeaderOffset = 64;
        const int PeMachineOffset = 68;
        const int ElfClassOffset = 4;
        const byte Elf64Class = 2;
        const int ElfMachineOffset = 18;
        const ushort ElfArm64Machine = 183;
        const ushort ElfX64Machine = 62;
        const int MachMachineOffset = 4;
        var header = new byte[HeaderLength];
        var arm = rid.EndsWith("arm64", StringComparison.Ordinal);
        if (rid.StartsWith("win-", StringComparison.Ordinal))
        {
            header[0] = (byte)'M';
            header[1] = (byte)'Z';
            header[PeOffsetPosition] = PeHeaderOffset;
            "PE\0\0"u8.CopyTo(header.AsSpan(PeHeaderOffset));
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(PeMachineOffset), arm ? (ushort)0xaa64 : (ushort)0x8664);
        }
        else if (rid.StartsWith("linux-", StringComparison.Ordinal))
        {
            "\u007fELF"u8.CopyTo(header);
            header[ElfClassOffset] = Elf64Class;
            header[5] = 1;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(ElfMachineOffset), arm ? ElfArm64Machine : ElfX64Machine);
        }
        else
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header, 0xfeedfacf);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(MachMachineOffset), arm ? 0x0100000cU : 0x01000007U);
        }

        return header;
    }

    /// <summary>Creates a minimal adapter project and one binary-header fixture.</summary>
    /// <param name="rid">The fixture RID.</param>
    /// <returns>The artifact directory.</returns>
    private string CreateFixture(string rid)
    {
        var crate = Path.Combine(_root, NativeDirectory, AdapterDirectory);
        _ = Directory.CreateDirectory(Path.Combine(crate, "src"));
        foreach (var name in new[] { "Rpf.Servo.csproj", "src/Adapter.cs", "Adapter.Extensions.cs", "engine-extension.rs" })
        {
            File.WriteAllText(Path.Combine(crate, name), "// fixture\n");
        }

        foreach (var name in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json" })
        {
            File.WriteAllText(Path.Combine(_root, name), "// fixture\n");
        }

        var directory = Path.Combine(_root, "assets");
        _ = Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, RPF.BuildTools.ServoAdapterProvenance.LibraryName(rid)), Header(rid));
        return directory;
    }

    /// <summary>Computes the current fixture source digest.</summary>
    /// <returns>The source digest.</returns>
    private string Fingerprint() => RPF.BuildTools.ServoAdapterProvenance.ComputeSourceFingerprint(_root);
}
