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
        var result = await fixture.Run("-WhatIf");
        await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Output);
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task BundleAndManifestCannotAlias()
    {
        using var fixture = new Fixture();
        var bundle = Path.Combine(fixture.Root, "reference.tar");
        var result = await fixture.Run("-BundlePath", bundle, "-ManifestPath", bundle.ToUpperInvariant(), "-WhatIf");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("different files");
        await Assert.That(File.Exists(bundle)).IsFalse();
    }

    [Test]
    public async Task ExportCannotOverwriteDistributionDisk()
    {
        using var fixture = new Fixture();
        var result = await fixture.Run("-BundlePath", Path.Combine(fixture.Install, "ext4.vhdx"), "-WhatIf");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("outside the distribution installation directory");
        await Assert.That(Directory.Exists(fixture.Install)).IsFalse();
    }

    [Test]
    public async Task IncorrectBaseImageIsRejected()
    {
        using var fixture = new Fixture();
        var image = fixture.Write("base.wsl", "not a Fedora image");
        var result = await fixture.Run("-ImagePath", image, "-WhatIf");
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
        var result = await fixture.Run("-Action", "Import", "-BundlePath", bundle);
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
        var result = await fixture.Run("-Action", "Import", "-BundlePath", bundle, "-ManifestSha256", new string('0', 64));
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
        var result = await fixture.Run("-Action", "Import", "-BundlePath", bundle, "-ManifestSha256", Hash(manifest));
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
        var result = await fixture.Run("-WhatIf");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("Output already exists");
        await Assert.That(File.ReadAllText(sentinel)).IsEqualTo("keep");
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    internal static string FindRepository()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "validation", "SetupWsl2.ps1"))) return dir.FullName;
        }

        throw new DirectoryNotFoundException("Cannot locate installer.");
    }

    private sealed class Fixture : IDisposable
    {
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
            using var process = new Process { StartInfo = new("pwsh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            foreach (var argument in new[] { "-NoProfile", "-File", Path.Combine(FindRepository(), "validation", "SetupWsl2.ps1"), "-DistroName", "RPF-Guard-" + Guid.NewGuid().ToString("N"), "-InstallLocation", Install }.Concat(arguments))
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
