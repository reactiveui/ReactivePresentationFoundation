// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises release planning and precredential package rejection through the real CLI.</summary>
[NotInParallel]
public sealed class ReleaseTests
{
    /// <summary>The standalone release helper source.</summary>
    private const string ReleaseSource = "Release.cs";

    /// <summary>The repository SDK configuration filename.</summary>
    private const string GlobalJson = "global.json";

    /// <summary>The planned release output filename.</summary>
    private const string OutputFile = "release-output.txt";

    /// <summary>The release version planning command and malformed-version scenario.</summary>
    private const string VersionCommand = "version";

    /// <summary>The first-party package identities.</summary>
    private static readonly string[] PackageIds =
    [
        "RPF.Core", "RPF.Reactive", "RPF.WindowsBase", "RPF.WindowsBase.Canonical", "RPF.PresentationCore", "RPF.PresentationFramework", "RPF.WindowsBase.Facade", "RPF.System.Xaml", "RPF.Baml",
        "RPF.Ribbon",
        "RPF.PresentationFramework.Aero", "RPF.PresentationFramework.Aero2", "RPF.PresentationFramework.AeroLite",
        "RPF.PresentationFramework.Classic", "RPF.PresentationFramework.Luna", "RPF.PresentationFramework.Royale", "RPF.PresentationUI",
        "RPF.PresentationFramework.Fluent",
        "RPF.UIAutomationTypes",
        "RPF.UIAutomationClient", "RPF.UIAutomationProvider", "RPF.ReachFramework", "RPF.System.Printing",
        "RPF.Input.Manipulations",
        "RPF.Wpf.Compatibility", "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native", "RPF.Wpf.Skia", "RPF.Platform.Input", "RPF.Platform", "RPF.Wayland", "RPF.Platform.Linux", "RPF.Linux.DBus",
        "RPF.Gpu", "RPF.Accessibility", "RPF.Linux.AtSpi",
        "RPF.Media", "RPF.Viewport", "RPF.Browser.Servo", "ReactiveUI.RPF.Sdk"
    ];

    /// <summary>Uses the minimum baseline and pins the actual temporary repository commit.</summary>
    /// <param name="bump">The requested increment.</param>
    /// <param name="expected">The expected release version.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("patch", "0.1.1")]
    [Arguments("minor", "0.2.0")]
    [Arguments("major", "1.0.0")]
    public async Task VersionWithoutTagsAppliesFloor(string bump, string expected)
    {
        var directory = NewDirectory();
        try
        {
            await InitializeGit(directory.FullName);
            var sha = await Run(directory.FullName, "git", ["rev-parse", "HEAD"]);
            var result = await Release(directory.FullName, [VersionCommand, bump, "none"]);
            await Assert.That(result.ExitCode).IsEqualTo(0);
            var output = await File.ReadAllTextAsync(Path.Combine(directory.FullName, OutputFile));
            await Assert.That(output).Contains($"version={expected}\n");
            await Assert.That(output).Contains("prerelease=false\n");
            await Assert.That(output).Contains($"sha={sha.Output.Trim()}\n");
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Finds the greatest stable tag and allocates only the requested channel's next number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrereleaseIncrementsMatchingChannel()
    {
        var directory = NewDirectory();
        try
        {
            await InitializeGit(directory.FullName);
            foreach (var tag in new[] { "v0.2.3", "v0.2.4-alpha.2", "v0.2.4-alpha.7", "v0.2.4-beta.20", "v99.0.0-extra", "v0.2.4-alpha.invalid" })
            {
                var tagged = await Run(directory.FullName, "git", ["-c", "tag.gpgSign=false", "tag", tag]);
                await Assert.That(tagged.ExitCode).IsEqualTo(0);
            }

            var result = await Release(directory.FullName, [VersionCommand, "patch", "alpha"]);
            await Assert.That(result.ExitCode).IsEqualTo(0);
            var output = await File.ReadAllTextAsync(Path.Combine(directory.FullName, OutputFile));
            await Assert.That(output).Contains("version=0.2.4-alpha.8\n");
            await Assert.That(output).Contains("tag=v0.2.4-alpha.8\n");
            await Assert.That(output).Contains("prerelease=true\n");
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Rejects unsupported user inputs before inspecting source or credentials.</summary>
    /// <param name="bump">The requested increment.</param>
    /// <param name="channel">The requested channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("arbitrary", "none")]
    [Arguments("patch", "arbitrary")]
    public async Task InvalidVersionInputsFail(string bump, string channel)
    {
        var directory = NewDirectory();
        try
        {
            var result = await Release(directory.FullName, [VersionCommand, bump, channel]);
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Output).Contains("Invalid release bump or channel.");
            await Assert.That(File.Exists(Path.Combine(directory.FullName, OutputFile))).IsFalse();
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Rejects missing, mismatched, and duplicated package identities before requesting secrets.</summary>
    /// <param name="kind">The malformed package-set scenario.</param>
    /// <param name="expected">The expected refusal text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing", "exactly 41")]
    [Arguments("missing-canonical", "exactly 41")]
    [Arguments("missing-RPF.PresentationUI", "exactly 41")]
    [Arguments("missing-RPF.Gpu", "exactly 41")]
    [Arguments("missing-RPF.UIAutomationClient", "exactly 41")]
    [Arguments("missing-RPF.UIAutomationProvider", "exactly 41")]
    [Arguments("missing-RPF.ReachFramework", "exactly 41")]
    [Arguments("missing-RPF.System.Printing", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.Aero", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.Aero2", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.AeroLite", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.Classic", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.Luna", "exactly 41")]
    [Arguments("missing-RPF.PresentationFramework.Royale", "exactly 41")]
    [Arguments("extra", "exactly 41")]
    [Arguments("unknown", "identity or version")]
    [Arguments(VersionCommand, "identity or version")]
    [Arguments("duplicate", "identity or version")]
    public async Task InvalidPackageSetsFailBeforeCredentials(string kind, string expected)
    {
        var directory = NewDirectory();
        try
        {
            if (kind != "missing")
            {
                await WritePackages(directory.FullName, kind);
            }

            var result = await Release(directory.FullName, ["verify", directory.FullName, "0.1.1"]);
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Output).Contains(expected);
            await Assert.That(result.Output).DoesNotContain("environment variable");
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Writes malformed but syntactically valid package specifications.</summary>
    /// <param name="directory">The isolated fixture directory.</param>
    /// <param name="kind">The wrong-version or duplicate-identity scenario.</param>
    /// <returns>A task completing after package construction.</returns>
    private static async Task WritePackages(string directory, string kind)
    {
        for (var index = 0; index < PackageIds.Length + (kind == "extra" ? 1 : 0); index++)
        {
            var packageId = index < PackageIds.Length ? PackageIds[index] : "RPF.Unknown";
            if ((kind == "missing-canonical" && packageId == "RPF.WindowsBase.Canonical") || kind == $"missing-{packageId}")
            {
                continue;
            }

            var id = FixturePackageIdentity(packageId, index, kind);
            var version = kind == VersionCommand ? "0.1.2" : "0.1.1";
            await using var archive = await ZipFile.OpenAsync(Path.Combine(directory, $"package-{index}.nupkg"), ZipArchiveMode.Create, CancellationToken.None);
            var entry = archive.CreateEntry("package.nuspec");
            await using var stream = await entry.OpenAsync(CancellationToken.None);
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync($"<package xmlns=\"http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd\"><metadata><id>{id}</id><version>{version}</version></metadata></package>");
        }
    }

    /// <summary>Selects the requested malformed identity for a package fixture.</summary>
    /// <param name="packageId">The canonical identity selected by the fixture loop.</param>
    /// <param name="index">The package position.</param>
    /// <param name="kind">The malformed package-set scenario.</param>
    /// <returns>The identity to write in the package specification.</returns>
    private static string FixturePackageIdentity(string packageId, int index, string kind)
    {
        if (kind == "duplicate")
        {
            return PackageIds[0];
        }

        return kind == "unknown" && index == 0 ? "RPF.Unknown" : packageId;
    }

    /// <summary>Initializes a local git history without modifying the working repository.</summary>
    /// <param name="directory">The temporary git repository.</param>
    /// <returns>A task completing after the fixture commit.</returns>
    private static async Task InitializeGit(string directory)
    {
        var initialized = await Run(directory, "git", ["init", "--quiet"]);
        await Assert.That(initialized.ExitCode).IsEqualTo(0);
        var committed = await Run(
            directory,
            "git",
            ["-c", "user.name=ReleaseTests", "-c", "user.email=release-tests@example.invalid", "-c", "commit.gpgsign=false", "commit", "--quiet", "--allow-empty", "-m", "fixture"]);
        await Assert.That(committed.ExitCode).IsEqualTo(0);
    }

    /// <summary>Creates an isolated directory using the repository's SDK selection.</summary>
    /// <returns>The temporary fixture directory.</returns>
    private static DirectoryInfo NewDirectory()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-release-tests-");
        File.Copy(Path.Combine(FindRoot(), GlobalJson), Path.Combine(directory.FullName, GlobalJson));
        File.Copy(Path.Combine(FindRoot(), "tools", ReleaseSource), Path.Combine(directory.FullName, ReleaseSource));
        return directory;
    }

    /// <summary>Deletes the checked fixture directory, clearing git's read-only object attributes.</summary>
    /// <param name="directory">The fixture directory.</param>
    private static void DeleteFixture(DirectoryInfo directory)
    {
        var path = Path.GetFullPath(directory.FullName);
        var expectedParent = Path.GetFullPath(Path.GetTempPath());
        if (!path.StartsWith(expectedParent, StringComparison.OrdinalIgnoreCase) || !directory.Name.StartsWith("rpf-release-tests-", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Fixture cleanup escaped the temporary test directory.");
        }

        foreach (var file in directory.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            file.Attributes &= ~FileAttributes.ReadOnly;
        }

        directory.Delete(recursive: true);
    }

    /// <summary>Invokes the real standalone release helper.</summary>
    /// <param name="directory">The temporary fixture directory.</param>
    /// <param name="arguments">The release operation arguments.</param>
    /// <returns>The process result.</returns>
    private static async Task<(int ExitCode, string Output)> Release(string directory, string[] arguments)
    {
        var command = new List<string> { "run", Path.Combine(directory, ReleaseSource), "--" };
        command.AddRange(arguments);
        return await Run(directory, "dotnet", command);
    }

    /// <summary>Runs a fixture command with individual arguments and no release credentials.</summary>
    /// <param name="directory">The process working directory.</param>
    /// <param name="executable">The executable name.</param>
    /// <param name="arguments">The individual command arguments.</param>
    /// <returns>The process exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Output)> Run(string directory, string executable, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["GITHUB_OUTPUT"] = Path.Combine(directory, OutputFile);
        foreach (var credential in new[]
        {
            "CERTUM_USER_ID", "CERTUM_OTP_URI", "CERTUM_SIMPLYSIGN_EMAIL", "CERTUM_SIMPLYSIGN_TOTP_SECRET", "CERTUM_SIMPLYSIGN_OTP",
            "CERTUM_SIMPLYSIGN_REFRESH_TOKEN", "CERTUM_SIMPLYSIGN_ACCESS_TOKEN", "CERTUM_CERT_FINGERPRINT", "NUGET_API_KEY", "GH_TOKEN",
        })
        {
            _ = start.Environment.Remove(credential);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Fixture process could not start.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        if (status.Signal is not null || status.Canceled)
        {
            throw new InvalidOperationException("Fixture process did not exit normally.");
        }

        return (status.ExitCode, await output + await error);
#else
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await error);
#endif
    }

    /// <summary>Finds the repository containing the release helper.</summary>
    /// <returns>The repository root.</returns>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}
