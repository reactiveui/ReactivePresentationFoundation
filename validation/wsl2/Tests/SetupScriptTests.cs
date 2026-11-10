// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using TUnit.Assertions;
using TUnit.Core;

/// <summary>Exercises fail-closed Windows installer boundaries without importing a distro.</summary>
[RunOn(TUnit.Core.Enums.OS.Windows)]
[NotInParallel]
public sealed class SetupScriptTests
{
    [Test]
    public async Task PreviewDoesNotCreateInstallation()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--what-if");
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Output);
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task BundleAndManifestCannotAlias()
    {
        using var fixture = new Fixture();
        var bundle = Path.Combine(fixture.Root, "reference.tar");
        var result = await fixture.Run("--bundle-path", bundle, "--manifest-path", bundle.ToUpperInvariant(), "--what-if");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("different files");
        await Assert.That(File.Exists(bundle)).IsFalse();
    }

    [Test]
    public async Task ExportCannotOverwriteDistributionDisk()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--bundle-path", Path.Combine(fixture.Install, "ext4.vhdx"), "--what-if");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("outside the distribution installation directory");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task IncorrectBaseImageIsRejected()
    {
        using var fixture = new Fixture();
        var image = fixture.Write("base.wsl", "not a Fedora image");
        var result = await fixture.Run("--image-path", image, "--what-if");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Fedora image checksum mismatch");
        await Assert.That(File.ReadAllText(image)).IsEqualTo("not a Fedora image");
    }

    [Test]
    public async Task ImportRequiresTrustedManifestDigest()
    {
        using var fixture = new Fixture();
        var bundle = fixture.Write("reference.tar", "image");
        fixture.Write("reference.tar.manifest.json", "{}");
        var result = await fixture.Run("--action", "Import", "--bundle-path", bundle);
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("ManifestSha256 obtained through a trusted channel");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task IncorrectManifestDigestIsRejected()
    {
        using var fixture = new Fixture();
        var bundle = fixture.Write("reference.tar", "image");
        fixture.Write("reference.tar.manifest.json", "{}");
        var result = await fixture.Run("--action", "Import", "--bundle-path", bundle, "--manifest-sha256", new string('0', 64));
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Manifest checksum mismatch");
    }

    [Test]
    public async Task IncorrectBundleDigestIsRejected()
    {
        using var fixture = new Fixture();
        var bundle = fixture.Write("reference.tar", "wrong image");
        var profile = Path.Combine(FindRepository(), "validation", "wsl2", "profile.json");
        var manifest = fixture.Write("reference.tar.manifest.json", JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            profileSha256 = Hash(profile),
            imageSha256 = new string('0', 64),
            rpmInventorySha256 = new string('0', 64),
        }));
        var result = await fixture.Run("--action", "Import", "--bundle-path", bundle, "--manifest-sha256", Hash(manifest));
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Bundle checksum mismatch");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task ExistingInstallationIsPreserved()
    {
        using var fixture = new Fixture();
        Directory.CreateDirectory(fixture.Install);
        var sentinel = Path.Combine(fixture.Install, "keep.txt");
        File.WriteAllText(sentinel, "keep");
        var result = await fixture.Run("--what-if");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Output already exists");
        await Assert.That(File.ReadAllText(sentinel)).IsEqualTo("keep");
    }

    [Test]
    public async Task UnknownOptionIsRejectedBeforeImport()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--unknown", "value");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Unknown, duplicate or incomplete option");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task IncompleteOptionIsRejectedBeforeImport()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--bundle-path");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Unknown, duplicate or incomplete option");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task ManifestWithoutBundleIsRejected()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--manifest-path", Path.Combine(fixture.Root, "manifest.json"), "--what-if");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("ManifestPath requires BundlePath");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task ActionAndOptionNamesAreCaseInsensitive()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("--ACTION", "cReAtE", "--what-if");
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Output);
        await Assert.That(result.Output).Contains("What if: Create");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    internal static string FindRepository()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "tools", "Wsl2", "SetupWsl2.cs"))) return dir.FullName;
        }

        throw new DirectoryNotFoundException("Cannot locate installer.");
    }

    private sealed class Fixture : IDisposable
    {
        private static readonly Lazy<Task> InstallerBuild = new(BuildInstaller);

        private static async Task BuildInstaller()
        {
            using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            foreach (var argument in new[] { "build", Path.Combine(FindRepository(), "tools", "Wsl2", "SetupWsl2.cs") })
                process.StartInfo.ArgumentList.Add(argument);
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            try { await process.WaitForExitAsync(timeout.Token); }
            finally { if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); } }
            if (process.ExitCode != 0) throw new InvalidOperationException(await stdout + await stderr);
        }

        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "RpfWslSetupTests", Guid.NewGuid().ToString("N"));
        internal string Install => Path.Combine(Root, "distribution");

        internal Fixture() => Directory.CreateDirectory(Root);
        public void Dispose() => Directory.Delete(Root, true);

        internal string Write(string name, string content)
        {
            var path = Path.Combine(Root, name);
            File.WriteAllText(path, content);
            return path;
        }

        internal async Task<(int ExitCode, string Output)> Run(params string[] arguments)
        {
            await InstallerBuild.Value;
            using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            foreach (var argument in new[] { "run", "--no-build", Path.Combine(FindRepository(), "tools", "Wsl2", "SetupWsl2.cs"), "--", "--distro-name", "RPF-Guard-" + Guid.NewGuid().ToString("N"), "--install-location", Install }.Concat(arguments))
                process.StartInfo.ArgumentList.Add(argument);
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            try { await process.WaitForExitAsync(timeout.Token); }
            finally { if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); } }
            return (process.ExitCode, await stdout + await stderr);
        }
    }
}
