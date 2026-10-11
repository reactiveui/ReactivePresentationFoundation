// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks the System.Xaml permission assembly package inputs.</summary>
public sealed class SecurityPermissionsPackTests
{
    /// <summary>The maximum duration of the MSBuild probe.</summary>
    private const int TimeoutMinutes = 2;

    /// <summary>The temporary fixture prefix.</summary>
    private const string FixturePrefix = "rpf-permission-pack-";

    /// <summary>The permissions library filename.</summary>
    private const string PermissionsDll = "System.Security.Permissions.dll";

    /// <summary>The permissions documentation filename.</summary>
    private const string PermissionsXml = "System.Security.Permissions.xml";

    /// <summary>The package notices filename.</summary>
    private const string NoticesFile = "THIRD-PARTY-NOTICES.TXT";

    /// <summary>The restored package version used by these fixtures.</summary>
    private const string CurrentPermissionsVersion = "10.0.15";

    /// <summary>The NuGet package directory name.</summary>
    private const string PermissionsPackage = "system.security.permissions";

    /// <summary>The package's library framework.</summary>
    private const string Net10 = "net10.0";

    /// <summary>Collects package files when the NuGet cache path has either separator form.</summary>
    /// <param name="trailingSeparator">Whether the cache path ends in a directory separator.</param>
    /// <param name="frameworks">The configured package frameworks.</param>
    /// <param name="framework">An explicitly selected inner framework, or an empty string for the outer build.</param>
    /// <param name="destinations">The expected library destinations.</param>
    /// <param name="packageVersion">The overridden permissions package version, or empty for the configured default.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "net10.0;net11.0", "", "lib/net10.0/;lib/net11.0/", CurrentPermissionsVersion)]
    [Arguments(true, "net10.0;net11.0", "", "lib/net10.0/;lib/net11.0/", CurrentPermissionsVersion)]
    [Arguments(false, "net11.0", "", "lib/net11.0/", CurrentPermissionsVersion)]
    [Arguments(false, Net10, "", "lib/net10.0/", CurrentPermissionsVersion)]
    [Arguments(false, "net10.0;net11.0", "net11.0", "lib/net11.0/", CurrentPermissionsVersion)]
    [Arguments(false, "net10.0;net11.0", Net10, "lib/net10.0/", CurrentPermissionsVersion)]
    [Arguments(false, "net11.0", "", "lib/net11.0/", "42.1.2")]
    [Arguments(false, "net11.0", "", "lib/net11.0/", "")]
    public async Task PermissionInputsUseNuGetRootWithOrWithoutTrailingSeparator(
        bool trailingSeparator,
        string frameworks,
        string framework,
        string destinations,
        string packageVersion,
        CancellationToken cancellationToken)
    {
        var root = FindRoot();
        var expectedVersion = string.IsNullOrEmpty(packageVersion)
            ? XDocument.Load(Path.Combine(root, "Directory.Packages.props")).Root?.Element("PropertyGroup")?.Element("RPFPermissionsVersion")?.Value
                ?? throw new InvalidDataException("RPFPermissionsVersion is missing from Directory.Packages.props.")
            : packageVersion;
        var temporary = Directory.CreateTempSubdirectory(FixturePrefix);
        try
        {
            var package = Path.Combine(temporary.FullName, PermissionsPackage, expectedVersion);
            var library = Path.Combine(package, "lib", Net10);
            _ = Directory.CreateDirectory(library);
            await File.WriteAllTextAsync(Path.Combine(library, PermissionsDll), string.Empty, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(library, PermissionsXml), string.Empty, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(package, NoticesFile), string.Empty, cancellationToken);

            var cache = temporary.FullName + (trailingSeparator ? Path.DirectorySeparatorChar : string.Empty);
            var request = new TargetRequest(cache, frameworks, framework, packageVersion, package, false);
            var output = await RunTarget(root, request, cancellationToken);
            await AssertPackageItems(output, library, package, destinations, expectedVersion);
        }
        finally
        {
            var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var actual = Path.GetFullPath(temporary.FullName);
            if (string.Equals(Path.GetDirectoryName(actual), tempRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
                Path.GetFileName(actual).StartsWith(FixturePrefix, StringComparison.Ordinal))
            {
                temporary.Delete(recursive: true);
            }
        }
    }

    /// <summary>Pack uses the restored fallback path and rejects stale version overrides.</summary>
    /// <param name="framework">The selected inner framework, or empty for an outer build.</param>
    /// <param name="requestedVersion">The requested package version.</param>
    /// <param name="expectFailure">Whether the restored version should be rejected.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Net10, "10.0.13", true)]
    [Arguments("", "10.0.13", true)]
    [Arguments("net11.0", "10.0.15.0", false)]
    [Arguments("", "10.0.015", false)]
    [Arguments("", "10.0.15+build.1", false)]
    public async Task RestoredVersionIsValidatedAndFallbackPathIsUsed(string framework, string requestedVersion, bool expectFailure, CancellationToken cancellationToken)
    {
        var temporary = Directory.CreateTempSubdirectory(FixturePrefix);
        try
        {
            var primary = Path.Combine(temporary.FullName, "primary");
            var package = Path.Combine(temporary.FullName, "fallback", PermissionsPackage, CurrentPermissionsVersion);
            var library = Path.Combine(package, "lib", Net10);
            _ = Directory.CreateDirectory(library);
            await File.WriteAllTextAsync(Path.Combine(library, PermissionsDll), "dll", cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(library, PermissionsXml), "xml", cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(package, NoticesFile), "notice", cancellationToken);
            var request = new TargetRequest(primary, "net10.0;net11.0", framework, requestedVersion, package, expectFailure);
            var output = await RunTarget(FindRoot(), request, cancellationToken);
            if (expectFailure)
            {
                await Assert.That(output).Contains("RPF0010");
                await Assert.That(output).Contains(CurrentPermissionsVersion);
            }
            else
            {
                var destinations = string.IsNullOrEmpty(framework) ? "lib/net10.0/;lib/net11.0/" : $"lib/{framework}/";
                await AssertPackageItems(output, library, package, destinations, CurrentPermissionsVersion);
            }
        }
        finally
        {
            var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var actual = Path.GetFullPath(temporary.FullName);
            if (string.Equals(Path.GetDirectoryName(actual), tempRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
                Path.GetFileName(actual).StartsWith(FixturePrefix, StringComparison.Ordinal))
            {
                temporary.Delete(recursive: true);
            }
        }
    }

    /// <summary>Outer pack uses each framework's restored cache and rejects inconsistent inputs.</summary>
    /// <param name="reverse">Whether target frameworks are configured in reverse order.</param>
    /// <param name="different">Whether the second restored DLL has different bytes.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task OuterBuildUsesEachRestoredPathAndRejectsDifferentBytes(bool reverse, bool different, CancellationToken cancellationToken)
    {
        var temporary = Directory.CreateTempSubdirectory(FixturePrefix);
        try
        {
            var first = Path.Combine(temporary.FullName, "cache-a", PermissionsPackage, CurrentPermissionsVersion);
            var second = Path.Combine(temporary.FullName, "cache-b", PermissionsPackage, CurrentPermissionsVersion);
            foreach (var package in new[] { first, second })
            {
                var library = Path.Combine(package, "lib", Net10);
                _ = Directory.CreateDirectory(library);
                await File.WriteAllTextAsync(Path.Combine(library, PermissionsDll), different && package == second ? "different" : "same", cancellationToken);
                await File.WriteAllTextAsync(Path.Combine(library, PermissionsXml), "same", cancellationToken);
                await File.WriteAllTextAsync(Path.Combine(package, NoticesFile), "same", cancellationToken);
            }

            var extensions = Path.Combine(temporary.FullName, "obj");
            _ = Directory.CreateDirectory(extensions);
            var document = new XDocument(new XElement(
                "Project",
                RestoredProperty(Net10, first),
                RestoredProperty("net11.0", second)));
            await File.WriteAllTextAsync(Path.Combine(extensions, "RPF.System.Xaml.csproj.nuget.g.props"), document.ToString(), cancellationToken);
            var frameworks = reverse ? "net11.0;net10.0" : "net10.0;net11.0";
            var request = new TargetRequest(temporary.FullName, frameworks, string.Empty, CurrentPermissionsVersion, string.Empty, different, extensions);
            var output = await RunTarget(FindRoot(), request, cancellationToken);
            if (different)
            {
                await Assert.That(output).Contains("RPF0010");
                await Assert.That(output).Contains("differ across target frameworks");
            }
            else
            {
                await AssertOuterItems(output, first, second);
            }
        }
        finally
        {
            DeleteFixture(temporary);
        }
    }

    /// <summary>Checks each framework receives its own restored DLL.</summary>
    /// <param name="output">The MSBuild item JSON.</param>
    /// <param name="first">The net10 package root.</param>
    /// <param name="second">The net11 package root.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOuterItems(string output, string first, string second)
    {
        using var json = JsonDocument.Parse(output);
        var items = json.RootElement.GetProperty("Items").GetProperty("None");
        foreach (var (path, target) in new[] { (first, Net10), (second, "net11.0") })
        {
            var expected = Path.GetFullPath(Path.Combine(path, "lib", Net10, PermissionsDll));
            var found = false;
            foreach (var item in items.EnumerateArray())
            {
                if (string.Equals(
                    Path.GetFullPath(item.GetProperty("Identity").GetString()!),
                    expected,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
                    item.GetProperty("PackagePath").GetString() == $"lib/{target}/")
                {
                    found = true;
                    break;
                }
            }

            await Assert.That(found).IsTrue().Because(expected);
        }
    }

    /// <summary>Deletes only a fixture created directly in the process temporary directory.</summary>
    /// <param name="temporary">The fixture directory.</param>
    private static void DeleteFixture(DirectoryInfo temporary)
    {
        var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var actual = Path.GetFullPath(temporary.FullName);
        if (string.Equals(Path.GetDirectoryName(actual), tempRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
            Path.GetFileName(actual).StartsWith(FixturePrefix, StringComparison.Ordinal))
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>Creates a simulated framework-specific NuGet property.</summary>
    /// <param name="framework">The framework whose restore selected the path.</param>
    /// <param name="path">The restored package root.</param>
    /// <returns>The generated-property group.</returns>
    private static XElement RestoredProperty(string framework, string path) => new(
        "PropertyGroup",
        new XAttribute("Condition", $"'$(TargetFramework)' == '{framework}'"),
        new XElement("PkgSystem_Security_Permissions", path));

    /// <summary>Runs the real package-input target with an explicit cache path.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="request">The target input and expected result.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The MSBuild item JSON.</returns>
    private static async Task<string> RunTarget(string root, TargetRequest request, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new("dotnet") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true },
        };
        foreach (var argument in new[]
        {
            "msbuild", Path.Combine(root, "src", "RPF.System.Xaml", "RPF.System.Xaml.csproj"), "-nologo",
            "-target:RPFCollectPermissionsPackageFiles", "-getItem:None", $"-p:TargetFramework={request.Framework}", $"-p:NuGetPackageRoot={request.Cache}",
            $"-p:TargetFrameworks={request.Frameworks.Replace(";", "%3B", StringComparison.Ordinal)}",
        })
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrEmpty(request.RestoredPath))
        {
            process.StartInfo.ArgumentList.Add($"-p:PkgSystem_Security_Permissions={request.RestoredPath}");
        }

        if (request.ExtensionsPath is not null)
        {
            process.StartInfo.ArgumentList.Add($"-p:MSBuildProjectExtensionsPath={request.ExtensionsPath}{Path.DirectorySeparatorChar}");
        }

        if (!string.IsNullOrEmpty(request.PackageVersion))
        {
            process.StartInfo.ArgumentList.Add($"-p:RPFPermissionsVersion={request.PackageVersion}");
        }

        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(TimeoutMinutes));
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            var output = await stdout;
            var diagnostics = output + await stderr;
            await Assert.That(status.Canceled).IsFalse().Because(diagnostics);
            await Assert.That(status.Signal).IsNull().Because(diagnostics);
            await Assert.That(status.ExitCode == 0).IsEqualTo(!request.ExpectFailure).Because(diagnostics);
#else
            await process.WaitForExitAsync(timeout.Token);
            var output = await stdout;
            var diagnostics = output + await stderr;
            await Assert.That(process.ExitCode == 0).IsEqualTo(!request.ExpectFailure).Because(diagnostics);
#endif
            return request.ExpectFailure ? diagnostics : output;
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

    /// <summary>Checks the collected source files and destination metadata.</summary>
    /// <param name="output">The MSBuild item JSON.</param>
    /// <param name="library">The package library directory.</param>
    /// <param name="package">The package root directory.</param>
    /// <param name="destinations">The expected library destinations.</param>
    /// <param name="packageVersion">The configured permissions package version.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPackageItems(string output, string library, string package, string destinations, string packageVersion)
    {
        using var json = JsonDocument.Parse(output);
        var items = json.RootElement.GetProperty("Items").GetProperty("None");
        foreach (var (expectedPath, expectedPackagePath) in new[]
        {
            (Path.Combine(library, PermissionsDll), destinations),
            (Path.Combine(library, PermissionsXml), destinations),
            (Path.Combine(package, NoticesFile), $"third-party/System.Security.Permissions/{packageVersion}/"),
        })
        {
            var found = new List<string>();
            foreach (var item in items.EnumerateArray())
            {
                var identity = item.GetProperty("Identity").GetString();
                if (!string.Equals(Path.GetFullPath(identity!), expectedPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                {
                    continue;
                }

                await Assert.That(item.GetProperty("Pack").GetString()).IsEqualTo("true");
                found.Add(item.GetProperty("PackagePath").GetString()!);
            }

            await Assert.That(found).IsEquivalentTo(expectedPackagePath.Split(';', StringSplitOptions.RemoveEmptyEntries)).Because(expectedPath);
        }
    }

    /// <summary>Finds the checkout from the test's working directory.</summary>
    /// <returns>The repository root.</returns>
    private static string FindRoot()
    {
        var overrideRoot = Environment.GetEnvironmentVariable("RPF_TEST_REPOSITORY_ROOT");
        foreach (var start in new[] { overrideRoot, Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            if (string.IsNullOrWhiteSpace(start))
            {
                continue;
            }

            var directory = new DirectoryInfo(start);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                directory = directory.Parent;
            }

            if (directory is not null)
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }

    /// <summary>Inputs for one isolated package target invocation.</summary>
    /// <param name="Cache">The primary NuGet cache.</param>
    /// <param name="Frameworks">The configured target frameworks.</param>
    /// <param name="Framework">The selected inner framework, or empty for an outer build.</param>
    /// <param name="PackageVersion">The requested version override.</param>
    /// <param name="RestoredPath">The simulated restored path, or empty to use generated properties.</param>
    /// <param name="ExpectFailure">Whether the target should fail.</param>
    /// <param name="ExtensionsPath">An optional simulated generated-properties directory.</param>
    private sealed record TargetRequest(string Cache, string Frameworks, string Framework, string PackageVersion, string RestoredPath, bool ExpectFailure, string? ExtensionsPath = null);
}
