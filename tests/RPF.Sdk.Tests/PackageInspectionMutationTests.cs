// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises package inspection against disposable copies of a real release feed.</summary>
[NotInParallel]
public sealed class PackageInspectionMutationTests
{
    /// <summary>The expected number of packages in the release feed.</summary>
    private const int PackageCount = 41;

    /// <summary>The maximum inspector runtime in minutes.</summary>
    private const int TimeoutMinutes = 5;

    /// <summary>The buffer size for asynchronous fixture copies.</summary>
    private const int CopyBufferSize = 4_096;

    /// <summary>Rejects corruptions through the real inspection command.</summary>
    /// <param name="mutation">The payload corruption to introduce.</param>
    /// <param name="diagnostic">The expected actionable diagnostic.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("duplicate", "Duplicate managed payload")]
    [Arguments("misplaced", "Unexpected or duplicate PresentationUI DLL")]
    [Arguments("satellite", "Unexpected or duplicate UI Automation DLL entry")]
    [Arguments("culture", "Unexpected satellite identity")]
    [Arguments("browser-native", "cannot bundle native assets")]
    [Arguments("macos-duplicate", "Duplicate macOS framework")]
    [Arguments("dependency", "RPF.Missing")]
    [Arguments("baseline", "All packages share version")]
    public async Task InspectsDisposableFeed(string mutation, string diagnostic, CancellationToken cancellationToken)
    {
        var feed = Environment.GetEnvironmentVariable("RPF_INSPECTION_FEED");
        if (string.IsNullOrWhiteSpace(feed))
        {
            Skip.Test("Set RPF_INSPECTION_FEED to a complete 41-package release feed.");
            return;
        }

        var root = FindRoot();
        var fixture = Directory.CreateTempSubdirectory("rpf-inspection-mutation-");
        try
        {
            var packages = await PrepareFixture(root, fixture.FullName, feed, cancellationToken);
            Mutate(packages, mutation);
            var result = await Run(root, fixture.FullName, cancellationToken);
            if (mutation == "baseline")
            {
                await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Output);
                await Assert.That(result.Output).Contains(diagnostic);
            }
            else
            {
                await Assert.That(result.ExitCode).IsNotEqualTo(0).Because(result.Output);
                await Assert.That(result.Output).Contains(diagnostic);
            }
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }

    /// <summary>Copies the feed and required inspection inputs into a private fixture.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="fixture">The private fixture root.</param>
    /// <param name="feed">The source package feed.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The copied package directory.</returns>
    private static async Task<string> PrepareFixture(string root, string fixture, string feed, CancellationToken cancellationToken)
    {
        var packages = Path.Combine(fixture, "artifacts", "packages");
        _ = Directory.CreateDirectory(packages);
        var sources = Directory.GetFiles(Path.GetFullPath(feed), "*.nupkg");
        await Assert.That(sources.Length).IsEqualTo(PackageCount).Because("The integration fixture requires the complete release cohort.");
        Copy(root, fixture, "LICENSE");
        Copy(root, fixture, "assets/branding/rpf-icon.png");
        Copy(root, fixture, "Directory.Packages.props");
        Copy(root, fixture, "build/TargetFrameworkPackageVersions.targets");
        Copy(root, fixture, "build/keys/microsoft-wpf-public.snk");
        foreach (var source in sources)
        {
            var destination = Path.Combine(packages, Path.GetFileName(source));
            File.Copy(source, destination);
            await using var archive = await ZipFile.OpenReadAsync(destination, cancellationToken);
            var metadata = ReadMetadata(archive);
            var identity = metadata.Element(metadata.Name.Namespace + "id")!.Value;
            var project = identity switch
            {
                "RPF.WindowsBase.Canonical" => "RPF.WindowsBase",
                "RPF.WindowsBase" => "RPF.WindowsBase.LegacyShim",
                _ => identity,
            };
            await CopyPackageReadme(archive, fixture, project, cancellationToken);
        }

        return packages;
    }

    /// <summary>Uses the feed's own README bytes as the fixture's comparison source.</summary>
    /// <param name="archive">The copied package.</param>
    /// <param name="fixture">The fixture root.</param>
    /// <param name="project">The package source directory name.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The copy task.</returns>
    private static async Task CopyPackageReadme(ZipArchive archive, string fixture, string project, CancellationToken cancellationToken)
    {
        var path = Path.Combine(fixture, "src", project, "README.md");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var source = await archive.GetEntry("README.md")!.OpenAsync(cancellationToken);
        await using var destination = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: CopyBufferSize, useAsync: true);
        await source.CopyToAsync(destination, cancellationToken);
    }

    /// <summary>Copies a checked-in inspection input into the owned fixture.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="fixture">The owned fixture root.</param>
    /// <param name="relative">The input path relative to both roots.</param>
    private static void Copy(string root, string fixture, string relative)
    {
        var destination = Path.Combine(fixture, relative);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(Path.Combine(root, relative), destination, overwrite: true);
    }

    /// <summary>Loads the package metadata while retaining its containing document.</summary>
    /// <param name="archive">The package archive.</param>
    /// <returns>The package metadata.</returns>
    private static XElement ReadMetadata(ZipArchive archive)
    {
        using var stream = FindNuspec(archive).Open();
        var root = XDocument.Load(stream).Root ?? throw new InvalidDataException("Package specification has no root.");
        return root.Element(root.Name.Namespace + "metadata") ?? throw new InvalidDataException("Package metadata is missing.");
    }

    /// <summary>Finds the package specification.</summary>
    /// <param name="archive">The package archive.</param>
    /// <returns>The specification entry.</returns>
    private static ZipArchiveEntry FindNuspec(ZipArchive archive)
    {
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
            {
                return entry;
            }
        }

        throw new InvalidDataException("Package specification is missing.");
    }

    /// <summary>Modifies only the selected package in the disposable feed.</summary>
    /// <param name="packages">The disposable package directory.</param>
    /// <param name="mutation">The selected mutation.</param>
    private static void Mutate(string packages, string mutation)
    {
        if (mutation == "baseline")
        {
            return;
        }

        var id = mutation switch
        {
            "satellite" or "culture" => "RPF.UIAutomationTypes",
            "dependency" => "RPF.PresentationFramework",
            "browser-native" => "RPF.Browser.Servo",
            "macos-duplicate" => "RPF.Platform",
            _ => "RPF.PresentationUI",
        };
        var package = FindPackage(packages, id);
        using var archive = ZipFile.Open(package, ZipArchiveMode.Update);
        if (mutation == "dependency")
        {
            AddMissingDependency(archive);
            return;
        }

        if (mutation == "culture")
        {
            ReplaceSatelliteCulture(archive);
            return;
        }

        if (mutation == "browser-native")
        {
            using var native = archive.CreateEntry("runtimes/linux-x64/native/librpf_servo.so").Open();
            native.WriteByte(0);
            return;
        }

        if (mutation == "macos-duplicate")
        {
            AddDuplicateMacFramework(archive);
            return;
        }

        var entryName = mutation switch
        {
            "duplicate" => "lib/net11.0/PresentationUI.dll",
            "misplaced" => "ref/net11.0/PresentationUI.dll",
            _ => "ref/net11.0/Evil.resources.dll",
        };
        byte[] bytes = [0, 1, 2, 3];
        if (mutation != "satellite")
        {
            using var source = archive.GetEntry("lib/net11.0/PresentationUI.dll")!.Open();
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            bytes = buffer.ToArray();
        }

        // CreateEntry deliberately preserves the existing entry in the duplicate scenario.
        using var added = archive.CreateEntry(entryName).Open();
        added.Write(bytes);
    }

    /// <summary>Adds a missing first-party dependency to the package specification.</summary>
    /// <param name="archive">The copied package.</param>
    private static void AddMissingDependency(ZipArchive archive)
    {
        var metadata = ReadMetadata(archive);
        var ns = metadata.Name.Namespace;
        metadata.Element(ns + "dependencies")!.Element(ns + "group")!
            .Add(new XElement(ns + "dependency", new XAttribute("id", "RPF.Missing"), new XAttribute("version", "0.0.0")));
        var nuspec = FindNuspec(archive);
        var name = nuspec.FullName;
        nuspec.Delete();
        using var output = archive.CreateEntry(name).Open();
        metadata.Document!.Save(output);
    }

    /// <summary>Adds a second macOS asset for the same base framework.</summary>
    /// <param name="archive">The copied platform package.</param>
    private static void AddDuplicateMacFramework(ZipArchive archive)
    {
        const string Source = "lib/net10.0/RPF.Platform.dll";
        const string First = "lib/net10.0-macos98.0/RPF.Platform.dll";
        const string Second = "lib/net10.0-macos99.0/RPF.Platform.dll";
        using var buffer = new MemoryStream();
        using (var source = archive.GetEntry(Source)!.Open())
        {
            source.CopyTo(buffer);
        }

        using (var output = archive.CreateEntry(First).Open())
        {
            output.Write(buffer.ToArray());
        }

        using var second = archive.CreateEntry(Second).Open();
        second.Write(buffer.ToArray());
    }

    /// <summary>Places a German satellite in the French culture directory.</summary>
    /// <param name="archive">The copied UI Automation package.</param>
    private static void ReplaceSatelliteCulture(ZipArchive archive)
    {
        const string French = "lib/net11.0/fr/UIAutomationTypes.resources.dll";
        const string German = "lib/net11.0/de/UIAutomationTypes.resources.dll";
        using var buffer = new MemoryStream();
        using (var source = archive.GetEntry(German)!.Open())
        {
            source.CopyTo(buffer);
        }

        archive.GetEntry(French)!.Delete();
        using var output = archive.CreateEntry(French).Open();
        output.Write(buffer.ToArray());
    }

    /// <summary>Finds a package by its metadata identity.</summary>
    /// <param name="packages">The copied package directory.</param>
    /// <param name="id">The package identity.</param>
    /// <returns>The package path.</returns>
    private static string FindPackage(string packages, string id)
    {
        foreach (var path in Directory.GetFiles(packages, $"{id}.*.nupkg"))
        {
            using var candidate = ZipFile.OpenRead(path);
            var metadata = ReadMetadata(candidate);
            if (metadata.Element(metadata.Name.Namespace + nameof(id))?.Value == id)
            {
                return path;
            }
        }

        throw new FileNotFoundException($"Package {id} was not found.");
    }

    /// <summary>Runs the actual inspection command with bounded execution and captured diagnostics.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="fixture">The disposable working directory.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The process exit code and diagnostics.</returns>
    private static async Task<(int ExitCode, string Output)> Run(string root, string fixture, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = fixture,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add(Path.Combine(root, "tools", "InspectPackages.cs"));
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        _ = start.Environment.Remove("RPF_INSPECTION_FEED");
        foreach (var credential in new[]
        {
            "NUGET_API_KEY", "GH_TOKEN", "GITHUB_TOKEN", "CERTUM_USER_ID", "CERTUM_OTP_URI", "CERTUM_SIMPLYSIGN_EMAIL",
            "CERTUM_SIMPLYSIGN_TOTP_SECRET", "CERTUM_SIMPLYSIGN_OTP", "CERTUM_SIMPLYSIGN_REFRESH_TOKEN",
            "CERTUM_SIMPLYSIGN_ACCESS_TOKEN", "CERTUM_CERT_FINGERPRINT",
        })
        {
            _ = start.Environment.Remove(credential);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Inspection process could not start.");
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(TimeoutMinutes));
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            var output = await stdout + await stderr;
            await Assert.That(status.Canceled).IsFalse().Because(output);
            await Assert.That(status.Signal).IsNull().Because(output);
            return (status.ExitCode, output);
#else
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await stdout + await stderr);
#endif
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }

    /// <summary>Finds the checkout containing the inspection source.</summary>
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
