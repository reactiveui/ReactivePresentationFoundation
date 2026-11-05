// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;

namespace RPF.Validation;

/// <summary>Verifies strict-publish invalidation using the real MSBuild target.</summary>
public sealed class StrictAotAnalysisTests
{
    /// <summary>Strict AOT repeats analysis while other builds retain incremental outputs.</summary>
    /// <param name="publishAot">Whether Native AOT is enabled.</param>
    /// <param name="warningsAsErrors">Whether strict analysis is enabled.</param>
    /// <param name="fail">Whether the simulated compiler fails after writing its output.</param>
    /// <param name="expectedRuns">Expected compiler invocations after two builds.</param>
    /// <param name="secondExit">The expected exit status of the second build.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, true, false, 2, 0)]
    [Arguments(true, false, false, 1, 0)]
    [Arguments(false, true, false, 1, 0)]
    [Arguments(true, true, true, 2, 1)]
    [Arguments(true, false, true, 1, 0)]
    public async Task StrictPublishDoesNotReuseNativeObject(bool publishAot, bool warningsAsErrors, bool fail, int expectedRuns, int secondExit)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-strict-aot-");
        try
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "StrictAotAnalysis.targets"), Path.Combine(directory.FullName, "StrictAotAnalysis.targets"));
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, "input.txt"), "input");
            var project = Path.Combine(directory.FullName, "probe.proj");
            await File.WriteAllTextAsync(project, """
                <Project>
                  <Target Name="ComputeIlcCompileInputs">
                    <ItemGroup>
                      <ManagedBinary Include="input"><IlcOutputFile>$(MSBuildThisFileDirectory)native.o</IlcOutputFile></ManagedBinary>
                    </ItemGroup>
                  </Target>
                  <Target Name="IlcCompile" DependsOnTargets="ComputeIlcCompileInputs" Inputs="$(MSBuildThisFileDirectory)input.txt" Outputs="$(MSBuildThisFileDirectory)native.o">
                    <WriteLinesToFile File="$(MSBuildThisFileDirectory)runs.txt" Lines="run" Overwrite="false" />
                    <WriteLinesToFile File="$(MSBuildThisFileDirectory)native.o" Lines="object" Overwrite="true" />
                    <Error Condition="'$(SimulateFailure)' == 'true'" Text="Simulated analysis failure after writing the object." />
                  </Target>
                  <Import Project="$(MSBuildThisFileDirectory)StrictAotAnalysis.targets" />
                </Project>
                """);
            await Assert.That(await Build(project, publishAot, warningsAsErrors, fail)).IsEqualTo(fail ? 1 : 0);
            await Assert.That(await Build(project, publishAot, warningsAsErrors, fail)).IsEqualTo(secondExit);
            await Assert.That((await File.ReadAllLinesAsync(Path.Combine(directory.FullName, "runs.txt"))).Length).IsEqualTo(expectedRuns);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Invokes the real MSBuild target in a fresh process.</summary>
    /// <param name="project">The probe project.</param>
    /// <param name="publishAot">Whether Native AOT is enabled.</param>
    /// <param name="warningsAsErrors">Whether strict analysis is enabled.</param>
    /// <param name="fail">Whether the simulated compiler should fail.</param>
    /// <returns>The process exit code.</returns>
    private static async Task<int> Build(string project, bool publishAot, bool warningsAsErrors, bool fail)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("msbuild");
        start.ArgumentList.Add(project);
        start.ArgumentList.Add("-target:IlcCompile");
        start.ArgumentList.Add($"-property:PublishAot={publishAot.ToString().ToLowerInvariant()}");
        start.ArgumentList.Add($"-property:IlcTreatWarningsAsErrors={warningsAsErrors.ToString().ToLowerInvariant()}");
        start.ArgumentList.Add($"-property:SimulateFailure={fail.ToString().ToLowerInvariant()}");
        start.ArgumentList.Add("-nologo");
        start.ArgumentList.Add("-verbosity:quiet");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start MSBuild.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        await Task.WhenAll(output, errors);
        return process.ExitCode;
    }
}
