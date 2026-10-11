// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks SDK evaluation against real MSBuild projects.</summary>
public sealed class SdkTests
{
    /// <summary>Ensures Windows retains native WPF intent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWpfProjectSelectsCompatibleBackend()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains(OperatingSystem.IsWindows() ? "backend=WindowsWpf;wpf=true" : "backend=Portable;wpf=false");
    }

    /// <summary>Ensures ordinary portable projects can use the SDK foundation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildPortableProjectPassesCompatibilityCheck()
    {
        var result = await EvaluateAsync(string.Empty);
        await Assert.That(result.ExitCode).IsEqualTo(0);
    }

    /// <summary>Ensures portable WinForms integration emits a compatibility warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWinFormsProjectWarnsForPortableHost()
    {
        var result = await EvaluateAsync("<RPFBackend>Portable</RPFBackend><UseWindowsForms>true</UseWindowsForms>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("RPF0002");
    }

    /// <summary>Ensures a Windows RID uses native WPF even on a non-Windows host.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task WindowsRidSelectsNativeBackend()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RuntimeIdentifier>win-x64</RuntimeIdentifier><OS>Unix</OS>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=WindowsWpf;wpf=true;tfm=net10.0-windows");
    }

    /// <summary>Ensures portable builds remove Windows platform assumptions.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task PortableWpfNormalizesEffectiveFramework()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=Portable;wpf=false;tfm=net10.0;portable=true");
    }

    /// <summary>Ensures Windows designer evaluations retain native WPF.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task WindowsDesignTimeUsesNativeWpf()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><DesignTimeBuild>true</DesignTimeBuild><OS>Windows_NT</OS>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=WindowsWpf;wpf=true;tfm=net10.0-windows");
    }

    /// <summary>Ensures portable IDE evaluation includes existing generated XAML members.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task PortableDesignTimeIncludesGeneratedView()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><DesignTimeBuild>true</DesignTimeBuild><OS>Unix</OS>", generatedView: true);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("View.g.cs");
        await Assert.That(result.Output).Contains("backend=Portable;wpf=false");
    }

    /// <summary>Evaluates SDK compatibility properties in a temporary MSBuild project.</summary>
    /// <param name="properties">The properties to evaluate.</param>
    /// <param name="generatedView">Whether an existing generated view is included.</param>
    /// <returns>The process exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Output)> EvaluateAsync(string properties, bool generatedView = false)
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            if (generatedView)
            {
                var generated = Path.Combine(directory, "obj", "ide");
                _ = Directory.CreateDirectory(generated);
                await File.WriteAllTextAsync(Path.Combine(generated, "View.g.cs"), "partial class View { }");
                properties += "<RPFGeneratedDirectory>obj/ide</RPFGeneratedDirectory>";
            }

            var sdk = Path.Combine(root, "src", "RPF.Sdk", "Sdk");
            var project = Path.Combine(directory, "Probe.csproj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{sdk}/Sdk.props" />
                  <PropertyGroup><TargetFramework>net10.0-windows</TargetFramework>{properties}</PropertyGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                  <Target Name="ReportBackend" AfterTargets="RPFValidateCompatibility">
                    <Message Importance="high"
                             Text="backend=$(RPFEffectiveBackend);wpf=$(UseWPF);tfm=$(TargetFramework);portable=$(RPFPortableWpf);packages=@(PackageReference);compile=@(Compile)" />
                  </Target>
                </Project>
                """);
            using var process = new Process()
            {
                StartInfo = new("dotnet")
                {
                    WorkingDirectory = root,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }
            };
            process.StartInfo.ArgumentList.Add("msbuild");
            process.StartInfo.ArgumentList.Add(project);
            process.StartInfo.ArgumentList.Add("-t:RPFValidateCompatibility");
            process.StartInfo.ArgumentList.Add("-nologo");
            _ = process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            return (process.ExitCode, await output + await error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Finds the repository root containing the SDK solution.</summary>
    /// <returns>The repository root path.</returns>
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
