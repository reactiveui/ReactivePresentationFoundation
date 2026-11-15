// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises the desktop native staging targets through the .NET SDK build and publish pipeline.</summary>
public sealed class DesktopNativeAssetsTests
{
    /// <summary>Checks output and publish layouts and errors for incomplete or unsafe declarations.</summary>
    /// <param name="destination">The output destination for the reviewed plugin file.</param>
    /// <param name="supplyFile">Whether the reviewed plugin file exists.</param>
    /// <param name="supplyRoot">Whether the reviewed native assets root is declared.</param>
    /// <param name="supplyNotice">Whether the reviewed notices are supplied.</param>
    /// <param name="diagnostic">The expected error code, or an empty string for a valid publish.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("lib/gstreamer-1.0/plugin.bin", true, true, true, "")]
    [Arguments("lib/libgstreamer-1.0.so.0", true, true, true, "")]
    [Arguments("lib/gstreamer-1.0/plugin.bin", false, true, true, "RPF0106")]
    [Arguments("lib/gstreamer-1.0/plugin.bin", true, false, true, "RPF0105")]
    [Arguments("lib/gstreamer-1.0/plugin.bin", true, true, false, "RPF0101")]
    [Arguments("../plugin.bin", true, true, true, "RPF0107")]
    [Arguments("lib/../plugin.bin", true, true, true, "RPF0107")]
    [Arguments("C:/plugin.bin", true, true, true, "RPF0107")]
    [Arguments("/plugin.bin", true, true, true, "RPF0107")]
    [Arguments("", true, true, true, "RPF0107")]
    [Arguments("libexec/gstreamer-1.0/gst-plugin-scanner.exe", true, true, true, "RPF0108")]
    [Arguments("DEPENDENCY.bin", true, true, true, "RPF0108")]
    [Arguments("licenses/optional-native/vendor/NOTICE.txt", true, true, true, "RPF0108")]
    [Arguments("servo_capi.dll", true, true, true, "RPF0108")]
    public async Task PublishExplicitNativeTreeStagesOrReportsInvalidDeclaration(string destination, bool supplyFile, bool supplyRoot, bool supplyNotice, string diagnostic)
    {
        var root = FindRoot();
        var targets = Path.Combine(root, "src", "RPF.Sdk", "Sdk", "DesktopNativeAssets.targets");
        var directory = Directory.CreateTempSubdirectory("rpf-native-staging-");
        try
        {
            var linuxPayload = destination.EndsWith(".so.0", StringComparison.Ordinal);
            var rid = linuxPayload ? "linux-x64" : "win-x64";
            var (project, engine) = await WriteProbeAsync(directory, targets, rid, destination, supplyFile, supplyRoot, supplyNotice);
            var publishDirectory = Path.Combine(directory.FullName, "published");
            var (exitCode, output) = await PublishAsync(root, project, publishDirectory);
            if (diagnostic.Length != 0)
            {
                await Assert.That(exitCode).IsNotEqualTo(0);
                await Assert.That(output).Contains(diagnostic);
                return;
            }

            await Assert.That(exitCode).IsEqualTo(0).Because(output);
            var buildDirectory = Path.Combine(directory.FullName, "bin", "Release", $"net{Environment.Version.Major}.0", rid);
            foreach (var outputDirectory in new[] { buildDirectory, publishDirectory })
            {
                await Assert.That(File.Exists(Path.Combine(outputDirectory, destination))).IsTrue();
                await Assert.That(File.Exists(Path.Combine(outputDirectory, "libexec/gstreamer-1.0/gst-plugin-scanner.exe"))).IsTrue();
                await Assert.That(File.Exists(Path.Combine(outputDirectory, "dependency.bin"))).IsTrue();
                await Assert.That(File.Exists(Path.Combine(outputDirectory, engine))).IsTrue();
                await Assert.That(File.Exists(Path.Combine(outputDirectory, "licenses/optional-native/vendor/NOTICE.txt"))).IsTrue();
                await Assert.That(File.Exists(Path.Combine(outputDirectory, "plugin.bin"))).IsFalse();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Writes an isolated project and the reviewed inputs selected by the test case.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <param name="targets">The imported SDK staging targets.</param>
    /// <param name="rid">The native payload RID.</param>
    /// <param name="destination">The plugin destination.</param>
    /// <param name="supplyFile">Whether to create the reviewed plugin.</param>
    /// <param name="supplyRoot">Whether to declare the optional native staging root.</param>
    /// <param name="supplyNotice">Whether to create a notice.</param>
    /// <returns>The probe project filename and staged Servo engine filename.</returns>
    private static async Task<(string Project, string Engine)> WriteProbeAsync(
        DirectoryInfo directory,
        string targets,
        string rid,
        string destination,
        bool supplyFile,
        bool supplyRoot,
        bool supplyNotice)
    {
        var engine = rid == "linux-x64" ? "libservo_capi.so" : "servo_capi.dll";
        var runtime = $"reviewed/{rid}";
        _ = directory.CreateSubdirectory(runtime);
        _ = directory.CreateSubdirectory("notices/vendor");
        if (supplyFile)
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, runtime, "plugin.bin"), "plugin fixture");
        }

        if (supplyNotice)
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "notices", "vendor", "NOTICE.txt"), "notice fixture");
        }

        await File.WriteAllTextAsync(Path.Combine(directory.FullName, runtime, "scanner.bin"), "scanner fixture");
        await File.WriteAllTextAsync(Path.Combine(directory.FullName, runtime, "dependency.bin"), "flat fixture");
        await File.WriteAllTextAsync(Path.Combine(directory.FullName, runtime, engine), "engine fixture");
        var project = Path.Combine(directory.FullName, "StagingProbe.csproj");
        await File.WriteAllTextAsync(project, $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                <RuntimeIdentifier>{rid}</RuntimeIdentifier>
                <SelfContained>false</SelfContained>
                <NuGetAudit>false</NuGetAudit>
                <RPFEnableWebBrowser>true</RPFEnableWebBrowser>
                <RPFStageServoEngine>{supplyRoot}</RPFStageServoEngine>
                <RPFOptionalNativeAssetsRoot>{(supplyRoot ? "reviewed" : string.Empty)}</RPFOptionalNativeAssetsRoot>
                <RPFOptionalNativeNoticesRoot>notices</RPFOptionalNativeNoticesRoot>
              </PropertyGroup>
              <ItemGroup>
                <RPFOptionalNativeDependency Include="{runtime}/dependency.bin" />
                <RPFOptionalNativeTreeFile Include="{runtime}/plugin.bin" DestinationPath="{destination}" />
                <RPFOptionalNativeTreeFile Include="{runtime}/scanner.bin" DestinationPath="libexec/gstreamer-1.0/gst-plugin-scanner.exe" />
              </ItemGroup>
              <Import Project="{targets}" />
            </Project>
            """);
        return (project, engine);
    }

    /// <summary>Publishes the project with the repository-selected .NET SDK.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="project">The project to publish.</param>
    /// <param name="publishDirectory">The output destination.</param>
    /// <returns>The exit code and combined build output.</returns>
    private static async Task<(int ExitCode, string Output)> PublishAsync(string root, string project, string publishDirectory)
    {
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                ArgumentList = { "publish", project, "-c", "Release", "-o", publishDirectory, "--nologo" },
            },
        };
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        var exitCode = status.ExitCode;
#else
        await process.WaitForExitAsync();
        var exitCode = process.ExitCode;
#endif
        var output = await stdout + await stderr;
        return (exitCode, output);
    }

    /// <summary>Finds the repository containing the targets being exercised.</summary>
    /// <returns>The repository path.</returns>
    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}
