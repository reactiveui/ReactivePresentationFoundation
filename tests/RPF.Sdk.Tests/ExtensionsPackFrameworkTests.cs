// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security;
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks selection of a restored framework for the extensions pack input.</summary>
public sealed class ExtensionsPackFrameworkTests
{
    /// <summary>The maximum duration of the MSBuild probe.</summary>
    private const int TimeoutMinutes = 2;

    /// <summary>The outer build selects a framework included in the restore.</summary>
    /// <param name="frameworks">The configured framework list.</param>
    /// <param name="expected">The expected first framework.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("net10.0", "net10.0")]
    [Arguments("net11.0", "net11.0")]
    [Arguments("net10.0;net11.0", "net10.0")]
    [Arguments("net11.0;net10.0", "net11.0")]
    public async Task OuterPackUsesConfiguredRestoredFramework(string frameworks, string expected, CancellationToken cancellationToken)
    {
        var root = FindRoot();
        var temporary = Directory.CreateTempSubdirectory("rpf-extensions-framework-");
        try
        {
            var targets = SecurityElement.Escape(Path.Combine(root, "build", "SystemWindowsExtensions.Official.targets"));
            var project = Path.Combine(temporary.FullName, "probe.proj");
            var fixture = $$"""
                <Project>
                  <PropertyGroup><TargetFrameworks>{{frameworks}}</TargetFrameworks></PropertyGroup>
                  <PropertyGroup Condition="'$(TargetFramework)' == 'net10.0'"><PkgSystem_Windows_Extensions>restored-net10</PkgSystem_Windows_Extensions></PropertyGroup>
                  <PropertyGroup Condition="'$(TargetFramework)' == 'net11.0'"><PkgSystem_Windows_Extensions>restored-net11</PkgSystem_Windows_Extensions></PropertyGroup>
                  <Import Project="{{targets}}" />
                </Project>
                """;
            await File.WriteAllTextAsync(project, fixture, cancellationToken);
            var output = await RunProbe(root, project, cancellationToken);
            using var json = JsonDocument.Parse(output);
            var properties = json.RootElement.GetProperty("Properties");
            await Assert.That(properties.GetProperty("_RPFExtensionsRestoreFramework").GetString()).IsEqualTo(expected);
            await Assert.That(properties.GetProperty("_RPFExtensionsInput").GetString()).IsEqualTo(expected == "net10.0" ? "restored-net10" : "restored-net11");
        }
        finally
        {
            DeleteTemporaryDirectory(temporary);
        }
    }

    /// <summary>Runs the outer-input resolver on a small project importing the real target.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="project">The temporary project.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The MSBuild property JSON.</returns>
    private static async Task<string> RunProbe(string root, string project, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new("dotnet") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true },
        };
        foreach (var argument in new[] { "msbuild", project, "-nologo", "-target:RPFResolveOfficialExtensionsOuterInput", "-getProperty:_RPFExtensionsInput,_RPFExtensionsRestoreFramework" })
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

    /// <summary>Removes only the temporary directory created for this test.</summary>
    /// <param name="directory">The generated directory.</param>
    private static void DeleteTemporaryDirectory(DirectoryInfo directory)
    {
        var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var actual = Path.GetFullPath(directory.FullName);
        if (string.Equals(Path.GetDirectoryName(actual), tempRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) &&
            Path.GetFileName(actual).StartsWith("rpf-extensions-framework-", StringComparison.Ordinal))
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Finds the checkout from the test process.</summary>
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
