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

    /// <summary>Collects package files when the NuGet cache path has either separator form.</summary>
    /// <param name="trailingSeparator">Whether the cache path ends in a directory separator.</param>
    /// <param name="frameworks">The configured package frameworks.</param>
    /// <param name="framework">An explicitly selected inner framework, or an empty string for the outer build.</param>
    /// <param name="destinations">The expected library destinations.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "net10.0;net11.0", "", "lib/net10.0/;lib/net11.0/")]
    [Arguments(true, "net10.0;net11.0", "", "lib/net10.0/;lib/net11.0/")]
    [Arguments(false, "net11.0", "", "lib/net11.0/")]
    [Arguments(false, "net10.0", "", "lib/net10.0/")]
    [Arguments(false, "net10.0;net11.0", "net11.0", "lib/net11.0/")]
    [Arguments(false, "net10.0;net11.0", "net10.0", "lib/net10.0/")]
    public async Task PermissionInputsUseNuGetRootWithOrWithoutTrailingSeparator(bool trailingSeparator, string frameworks, string framework, string destinations, CancellationToken cancellationToken)
    {
        var root = FindRoot();
        var temporary = Directory.CreateTempSubdirectory("rpf-permission-pack-");
        try
        {
            var package = Path.Combine(temporary.FullName, "system.security.permissions", "10.0.13");
            var library = Path.Combine(package, "lib", "net10.0");
            _ = Directory.CreateDirectory(library);
            await File.WriteAllTextAsync(Path.Combine(library, "System.Security.Permissions.dll"), string.Empty, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(library, "System.Security.Permissions.xml"), string.Empty, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(package, "THIRD-PARTY-NOTICES.TXT"), string.Empty, cancellationToken);

            var cache = temporary.FullName + (trailingSeparator ? Path.DirectorySeparatorChar : string.Empty);
            var output = await RunTarget(root, cache, frameworks, framework, cancellationToken);
            await AssertPackageItems(output, library, package, destinations);
        }
        finally
        {
            var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var actual = Path.GetFullPath(temporary.FullName);
            if (string.Equals(Path.GetDirectoryName(actual), tempRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
                Path.GetFileName(actual).StartsWith("rpf-permission-pack-", StringComparison.Ordinal))
            {
                temporary.Delete(recursive: true);
            }
        }
    }

    /// <summary>Runs the real package-input target with an explicit cache path.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="cache">The NuGet cache path.</param>
    /// <param name="frameworks">The configured package frameworks.</param>
    /// <param name="framework">An explicitly selected inner framework.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The MSBuild item JSON.</returns>
    private static async Task<string> RunTarget(string root, string cache, string frameworks, string framework, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new("dotnet") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true },
        };
        foreach (var argument in new[]
        {
            "msbuild", Path.Combine(root, "src", "RPF.System.Xaml", "RPF.System.Xaml.csproj"), "-nologo",
            "-target:RPFCollectPermissionsPackageFiles", "-getItem:None", $"-p:TargetFramework={framework}", $"-p:NuGetPackageRoot={cache}",
            $"-p:TargetFrameworks={frameworks.Replace(";", "%3B", StringComparison.Ordinal)}",
        })
        {
            process.StartInfo.ArgumentList.Add(argument);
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
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
#else
            await process.WaitForExitAsync(timeout.Token);
            var output = await stdout;
            var diagnostics = output + await stderr;
            await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
#endif
            return output;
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
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPackageItems(string output, string library, string package, string destinations)
    {
        using var json = JsonDocument.Parse(output);
        var items = json.RootElement.GetProperty("Items").GetProperty("None");
        foreach (var (expectedPath, expectedPackagePath) in new[]
        {
            (Path.Combine(library, "System.Security.Permissions.dll"), destinations),
            (Path.Combine(library, "System.Security.Permissions.xml"), destinations),
            (Path.Combine(package, "THIRD-PARTY-NOTICES.TXT"), "third-party/System.Security.Permissions/10.0.13/"),
        })
        {
            var found = false;
            foreach (var item in items.EnumerateArray())
            {
                var identity = item.GetProperty("Identity").GetString();
                if (!string.Equals(Path.GetFullPath(identity!), expectedPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                {
                    continue;
                }

                found = true;
                await Assert.That(item.GetProperty("Pack").GetString()).IsEqualTo("true");
                await Assert.That(item.GetProperty("PackagePath").GetString()).IsEqualTo(expectedPackagePath);
            }

            await Assert.That(found).IsTrue().Because(expectedPath);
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
}
