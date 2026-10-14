// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks the automatic portable browser package selection.</summary>
public sealed class BrowserPackagingTests
{
    /// <summary>Checks browser selection for executable, library, native, and opted-out projects.</summary>
    /// <param name="backend">The requested backend.</param>
    /// <param name="outputType">The project output type.</param>
    /// <param name="enabled">The optional browser selection.</param>
    /// <param name="central">Whether central package management is enabled.</param>
    /// <param name="expected">Whether the browser package should be present.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Portable", "Exe", "", false, true)]
    [Arguments("Portable", "WinExe", "", true, true)]
    [Arguments("Portable", "Exe", "false", false, false)]
    [Arguments("Portable", "Exe", "false", true, false)]
    [Arguments("Portable", "Library", "", false, false)]
    [Arguments("WindowsWpf", "WinExe", "", false, false)]
    public async Task BrowserReferenceFollowsBackendAndOptOut(string backend, string outputType, string enabled, bool central, bool expected)
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var sdk = Path.Combine(root, "src", "RPF.Sdk", "Sdk");
            var project = Path.Combine(directory, "BrowserProbe.csproj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{sdk}/Sdk.props" />
                  <PropertyGroup>
                    <TargetFramework>net10.0-windows</TargetFramework>
                    <UseWPF>true</UseWPF><RPFBackend>{backend}</RPFBackend><OutputType>{outputType}</OutputType>
                    <RPFVersion>0.1.0-browser-test</RPFVersion>
                    <RPFEnableWebBrowser>{enabled}</RPFEnableWebBrowser>
                    <ManagePackageVersionsCentrally>{central}</ManagePackageVersionsCentrally>
                  </PropertyGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                  <Target Name="ReportBrowser">
                    <Message Importance="high" Text="packages=@(PackageReference->'%(Identity)|%(Version)|%(VersionOverride)');defines=$(DefineConstants)" />
                  </Target>
                </Project>
                """);
            using var process = CreateProcess(root, project);
            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            var exitCode = await WaitForNormalExitAsync(process);
            var output = await stdout + await stderr;
            await Assert.That(exitCode).IsEqualTo(0);
            await Assert.That(output.Contains("RPF.Browser.Servo", StringComparison.Ordinal)).IsEqualTo(expected);
            await Assert.That(output.Contains("RPF_ENABLE_WEB_BROWSER", StringComparison.Ordinal)).IsEqualTo(expected);
            if (expected)
            {
                await Assert.That(output).Contains(central ? "RPF.Browser.Servo||0.1.0-browser-test" : "RPF.Browser.Servo|0.1.0-browser-test|");
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Creates the SDK evaluation process without a shell.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="project">The evaluated project.</param>
    /// <returns>The owned process.</returns>
    private static Process CreateProcess(string root, string project)
    {
        var process = new Process
        {
            StartInfo = new("dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(project);
        process.StartInfo.ArgumentList.Add("-t:ReportBrowser");
        process.StartInfo.ArgumentList.Add("-nologo");
        return process;
    }

    /// <summary>Waits for the SDK evaluation process to exit normally.</summary>
    /// <param name="process">The owned evaluation process.</param>
    /// <returns>The normal exit code.</returns>
    private static async Task<int> WaitForNormalExitAsync(Process process)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        if (status.Signal is not null || status.Canceled)
        {
            throw new InvalidOperationException("SDK evaluation did not exit normally.");
        }

        return status.ExitCode;
#else
        await process.WaitForExitAsync();
        return process.ExitCode;
#endif
    }

    /// <summary>Locates the repository containing the SDK sources.</summary>
    /// <returns>The repository path.</returns>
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
