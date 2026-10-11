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

    /// <summary>Checks the engine, notices, and explicit dependencies selected for build and publish.</summary>
    /// <param name="rid">The target desktop RID.</param>
    /// <param name="engineName">The canonical engine filename.</param>
    /// <param name="stageEngine">Whether to stage the canonical engine.</param>
    /// <param name="supplyEngine">Whether the canonical engine exists.</param>
    /// <param name="supplyNotices">Whether the notice directory contains a notice.</param>
    /// <param name="diagnostic">The expected error code, if any.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("win-x64", "servo_capi.dll", true, true, true, "")]
    [Arguments("linux-arm64", "libservo_capi.so", true, true, true, "")]
    [Arguments("osx-arm64", "libservo_capi.dylib", true, true, true, "")]
    [Arguments("linux-x64", "libservo_capi.so", true, false, true, "RPF0102")]
    [Arguments("linux-x64", "libservo_capi.so", true, true, false, "RPF0101")]
    [Arguments("linux-x64", "libservo_capi.so", false, false, true, "")]
    public async Task ServoStagingSelectsReviewedAssets(string rid, string engineName, bool stageEngine, bool supplyEngine, bool supplyNotices, string diagnostic)
    {
        var root = FindRoot();
        var directory = Directory.CreateTempSubdirectory("rpf-servo-staging-");
        try
        {
            var engineDirectory = directory.CreateSubdirectory($"engines/{rid}");
            var noticesDirectory = directory.CreateSubdirectory("notices/servo");
            if (supplyEngine)
            {
                await File.WriteAllTextAsync(Path.Combine(engineDirectory.FullName, engineName), "engine fixture");
            }

            if (supplyNotices)
            {
                await File.WriteAllTextAsync(Path.Combine(noticesDirectory.FullName, "NOTICE.txt"), "notice fixture");
            }

            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "dependency.bin"), "dependency fixture");
            var project = await WriteServoStagingProjectAsync(root, directory, rid, engineName, stageEngine);
            using var process = CreateProcess(root, project);
            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            var exitCode = await WaitForNormalExitAsync(process);
            var output = (await stdout + await stderr).Replace('\\', '/');
            if (diagnostic.Length != 0)
            {
                await Assert.That(exitCode).IsNotEqualTo(0);
                await Assert.That(output).Contains(diagnostic);
                return;
            }

            await Assert.That(exitCode).IsEqualTo(0);
            const string copyMetadata = "|PreserveNewest|PreserveNewest";
            await Assert.That(output).Contains($"dependency.bin{copyMetadata}");
            await Assert.That(output).Contains($"licenses/optional-native/servo/NOTICE.txt{copyMetadata}");
            var engineEntries = output.Split($"{engineName}{copyMetadata}").Length - 1;
            await Assert.That(engineEntries).IsEqualTo(stageEngine ? 1 : 0);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Writes a package-free project that imports the SDK and reports deployment items.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="directory">The fixture directory.</param>
    /// <param name="rid">The target desktop RID.</param>
    /// <param name="engineName">The canonical engine filename.</param>
    /// <param name="stageEngine">Whether to stage the canonical engine.</param>
    /// <returns>The path to the probe project.</returns>
    private static async Task<string> WriteServoStagingProjectAsync(string root, DirectoryInfo directory, string rid, string engineName, bool stageEngine)
    {
        var sdk = Path.Combine(root, "src", "RPF.Sdk", "Sdk");
        var project = Path.Combine(directory.FullName, "BrowserProbe.csproj");
        await File.WriteAllTextAsync(project, $"""
            <Project>
              <Import Project="{sdk}/Sdk.props" />
              <PropertyGroup>
                <TargetFramework>net10.0-windows</TargetFramework>
                <UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>Exe</OutputType>
                <RuntimeIdentifier>{rid}</RuntimeIdentifier>
                <RPFStageServoEngine>{stageEngine}</RPFStageServoEngine>
                <RPFOptionalNativeAssetsRoot>{directory.FullName}/engines</RPFOptionalNativeAssetsRoot>
                <RPFOptionalNativeNoticesRoot>{directory.FullName}/notices</RPFOptionalNativeNoticesRoot>
              </PropertyGroup>
              <ItemGroup>
                <RPFOptionalNativeDependency Include="{directory.FullName}/dependency.bin" />
                <RPFOptionalNativeDependency Include="engines/{rid}/{engineName}" Condition="'{rid}' == 'win-x64'" />
              </ItemGroup>
              <Import Project="{sdk}/Sdk.targets" />
              <Target Name="PrepareForBuild" />
              <Target Name="ReportBrowser" DependsOnTargets="PrepareForBuild">
                <Message Importance="high" Text="assets=@(Content->'%(Link)|%(CopyToOutputDirectory)|%(CopyToPublishDirectory)')" />
              </Target>
            </Project>
            """);
        return project;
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
