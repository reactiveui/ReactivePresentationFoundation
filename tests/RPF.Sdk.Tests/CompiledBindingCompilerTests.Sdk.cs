// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks evaluated SDK semantic inputs without restoring or building product projects.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>Checks actual Compile items, references and preprocessor symbols reach the compiler manifest.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SdkWritesAuthoritativeSemanticInputs()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "SemanticInputs", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var sdk = Path.Combine(FindRoot(), "src", "RPF.Sdk", "Sdk");
            var source = Path.Combine(directory, "Model.cs");
            var generated = Path.Combine(directory, "Old.g.cs");
            await File.WriteAllTextAsync(source, "namespace Fixture; public class Model { }");
            await File.WriteAllTextAsync(generated, "invalid generated content");
            var reference = typeof(object).Assembly.Location;
            var project = Path.Combine(directory, "Probe.csproj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{sdk}/Sdk.props" />
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework><UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend>
                    <EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>FIRST;SECOND</DefineConstants>
                  </PropertyGroup>
                  <ItemGroup>
                    <Compile Include="{source}" /><Compile Include="{generated}" RPFGeneratedXaml="true" />
                    <ReferencePath Include="{reference}" />
                  </ItemGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                </Project>
                """);
            var result = await RunManifestAsync(project);
            await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Output);
            var manifest = await File.ReadAllTextAsync(Path.Combine(directory, "obj", "rpf-xaml", "Debug", "net10.0", "rpf-semantics.inputs"));
            await Assert.That(manifest).Contains($"S|{source}");
            await Assert.That(manifest).Contains($"R|{reference}");
            await Assert.That(manifest).Contains("D|FIRST");
            await Assert.That(manifest).Contains("D|SECOND");
            await Assert.That(manifest).DoesNotContain($"S|{generated}");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks ordinary Binding does not parse an unnecessary semantic manifest.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryBindingDoesNotLoadSemanticInputs()
    {
        using var fixture = new Fixture("<TextBlock Text=\"{Binding Name}\" />");
        await Assert.That(fixture.Compile("missing-semantic-inputs")).Contains("new global::System.Windows.Data.Binding");
    }

    /// <summary>Runs only the input target with a bounded process lifetime.</summary>
    /// <param name="project">The isolated project file.</param>
    /// <returns>The process outcome.</returns>
    private static async Task<(int ExitCode, string Output)> RunManifestAsync(string project)
    {
        using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(project);
        process.StartInfo.ArgumentList.Add("-t:RPFWriteXamlInputs");
        process.StartInfo.ArgumentList.Add("-v:q");
        return await RunProcessAsync(process);
    }

    /// <summary>Captures a bounded process outcome and cleans up timed-out children.</summary>
    /// <param name="process">The prepared process.</param>
    /// <returns>The exit status and captured output.</returns>
    private static async Task<(int ExitCode, string Output)> RunProcessAsync(Process process)
    {
        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        const int TimeoutSeconds = 30;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
#if NET11_0_OR_GREATER
            var exitCode = (await process.WaitForExitStatusAsync(CancellationToken.None)).ExitCode;
#else
            var exitCode = process.ExitCode;
#endif
            return (exitCode, $"{await output}{await error}");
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

    /// <summary>Finds the SDK source tree from the test output directory.</summary>
    /// <returns>The repository directory.</returns>
    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "src", "RPF.Sdk", "Sdk", "Sdk.targets")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("RPF SDK source directory is unavailable.");
    }
}
