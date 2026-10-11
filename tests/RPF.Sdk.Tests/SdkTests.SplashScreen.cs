// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks the SplashScreen build action of the SDK against a real MSBuild evaluation.</summary>
public sealed partial class SdkTests
{
    /// <summary>The name of the probe target that reports the splash screen items.</summary>
    private const string SplashProbeTarget = "ReportSplashScreen";

    /// <summary>A SplashScreen item is embedded under the lower-case relative path and the first one is recorded for the bootstrap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SplashScreenItemIsEmbeddedAndRecordedForTheBootstrap()
    {
        var result = await RunSplashProbeAsync("Exe", """<SplashScreen Include="Images\Splash.PNG" /><SplashScreen Include="Other.png" />""");

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("resources=Probe.splash.images/splash.png;Probe.splash.other.png");
        await Assert.That(result.Output).Contains("metadata=RPF.SplashScreen=images/splash.png");
    }

    /// <summary>A library does not embed or record a SplashScreen item, because only an application shows one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LibraryIgnoresSplashScreenItems()
    {
        var result = await RunSplashProbeAsync("Library", """<SplashScreen Include="Splash.png" />""");

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("resources=;");
        await Assert.That(result.Output).Contains("metadata=;");
    }

    /// <summary>Runs the splash screen target of an isolated portable project and reports the items it adds.</summary>
    /// <param name="outputType">The output type of the project.</param>
    /// <param name="items">The SplashScreen items.</param>
    /// <returns>The process exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Output)> RunSplashProbeAsync(string outputType, string items)
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var sdk = Path.Combine(root, "src", SdkProjectName, "Sdk");
            var project = Path.Combine(directory, "Probe.csproj");
            await File.WriteAllTextAsync(project, $$"""
                <Project>
                  <Import Project="{{sdk}}/Sdk.props" />
                  <PropertyGroup>
                    <TargetFramework>net10.0-windows</TargetFramework>
                    <UseWPF>true</UseWPF>
                    <RPFBackend>Portable</RPFBackend>
                    <OutputType>{{outputType}}</OutputType>
                    <AssemblyName>Probe</AssemblyName>
                  </PropertyGroup>
                  <ItemGroup>{{items}}</ItemGroup>
                  <Import Project="{{sdk}}/Sdk.targets" />
                  <Target Name="{{SplashProbeTarget}}" DependsOnTargets="RPFSplashScreen">
                    <Message Importance="high" Text="resources=@(EmbeddedResource->'%(LogicalName)');" />
                    <Message Importance="high" Text="metadata=@(AssemblyAttribute->'%(_Parameter1)=%(_Parameter2)');" />
                  </Target>
                </Project>
                """);
            using var process = CreateEvaluationProcess(root, project, null, SplashProbeTarget);
            _ = process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            return (await WaitForNormalExitAsync(process), await output + await error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
