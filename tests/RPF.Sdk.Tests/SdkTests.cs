// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks SDK evaluation against real MSBuild projects.</summary>
public sealed class SdkTests
{
    /// <summary>The optional geometry package identity.</summary>
    private const string GeometryPackage = "RPF.Native";

    /// <summary>The binary markup package identity.</summary>
    private const string BamlPackage = "RPF.Baml";

    /// <summary>The isolated assembly host package identity.</summary>
    private const string CompatibilityPackage = "RPF.Wpf.Compatibility";

    /// <summary>The native designer property report.</summary>
    private const string NativeDesignerReport = "backend=WindowsWpf;wpf=true;tfm=net10.0-windows";

    /// <summary>Ensures Windows retains native WPF intent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWpfProjectSelectsCompatibleBackend()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains(OperatingSystem.IsWindows() ? "backend=WindowsWpf;wpf=true" : "backend=Portable;wpf=false");
    }

    /// <summary>Preserves an absolute XAML output path used by external build directories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableGeneratedDirectoryAcceptsAbsolutePaths()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RpfExternalGenerated");
        var result = await EvaluateAsync($"<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><RPFGeneratedDirectory>{directory}</RPFGeneratedDirectory>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($"generated={directory}");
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
        await Assert.That(result.Output).Contains(NativeDesignerReport);
        await Assert.That(result.Output).DoesNotContain("RPF.Baml");
        await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Compatibility");
        await Assert.That(result.Output).DoesNotContain("WpfBootstrap.cs");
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
        await Assert.That(result.Output).Contains(OperatingSystem.IsWindows() ? NativeDesignerReport : "backend=Portable;wpf=false;tfm=net10.0");
    }

    /// <summary>Ensures Visual Studio host detection survives an empty OS property.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task VisualStudioDesignTimeWithEmptyOsSelectsHostBackend()
    {
        var result = await EvaluateAsync(
            "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><DesignTimeBuild>true</DesignTimeBuild>" +
            "<BuildingInsideVisualStudio>true</BuildingInsideVisualStudio><OS></OS>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        var expected = OperatingSystem.IsWindows()
            ? NativeDesignerReport
            : "backend=Portable;wpf=false;tfm=net10.0";
        await Assert.That(result.Output).Contains(expected);
    }

    /// <summary>Ensures portable libraries avoid native renderer bootstrap dependencies.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PortableLibraryReferencesPresentationOnly()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>Library</OutputType>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("packages=RPF.PresentationFramework;");
        await Assert.That(result.Output).Contains("RPF.WindowsBase.Facade");
        await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Skia");
        await Assert.That(result.Output).DoesNotContain("RPF.Baml");
        await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Compatibility");
        await Assert.That(result.Output).DoesNotContain(GeometryPackage);
        await Assert.That(result.Output).DoesNotContain("WpfBootstrap.cs");
    }

    /// <summary>Ensures geometry packages require an explicit application option.</summary>
    /// <param name="geometry">Whether the optional package is requested.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PortableApplicationIncludesGeometryOnlyWhenRequested(bool geometry)
    {
        var properties = "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>WinExe</OutputType>";
        if (geometry)
        {
            properties += "<RPFIncludeNativeGeometry>true</RPFIncludeNativeGeometry>";
        }

        var result = await EvaluateAsync(properties);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("RPF.Wpf.Skia");
        await Assert.That(result.Output).Contains("RPF.Platform.Rust");
        await Assert.That(result.Output).Contains(CompatibilityPackage);
        await Assert.That(result.Output).Contains(BamlPackage);
        await Assert.That(result.Output).Contains("RPF.WindowsBase.Facade|");
        if (geometry)
        {
            await Assert.That(result.Output).Contains(GeometryPackage);
        }
        else
        {
            await Assert.That(result.Output).DoesNotContain(GeometryPackage);
        }
    }

    /// <summary>Ensures central package management preserves compatibility runtime assets.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PortableApplicationCentralVersionsIncludeCompatibilityPackages()
    {
        var result = await EvaluateAsync(
            "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>Exe</OutputType>" +
            "<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally><RPFVersion>1.2.3</RPFVersion>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("RPF.Wpf.Compatibility||1.2.3");
        await Assert.That(result.Output).Contains("RPF.Baml||1.2.3");
        await Assert.That(result.Output).Contains("RPF.WindowsBase.Facade||1.2.3");
        await Assert.That(result.Output).Contains("RPF.WindowsBase.Facade|");
    }

    /// <summary>Ensures backend package replacement items retain NuGet version metadata.</summary>
    /// <param name="backend">The selected backend.</param>
    /// <param name="package">The expected replacement package.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("Portable", "Widgets.Portable")]
    [Arguments("WindowsWpf", "Widgets.Windows")]
    public async Task BackendPackageItemsSelectMatchingReplacement(string backend, string package)
    {
        var result = await EvaluateAsync(
            $"<UseWPF>true</UseWPF><RPFBackend>{backend}</RPFBackend>",
            items: "<RPFWindowsPackageReference Include=\"Widgets.Windows\" Version=\"1.2.3\" />" +
                "<RPFPortablePackageReference Include=\"Widgets.Portable\" VersionOverride=\"4.5.6\" />");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains(package);
        await Assert.That(result.Output).Contains(backend == "Portable" ? "Widgets.Portable||4.5.6" : "Widgets.Windows|1.2.3|");
    }

    /// <summary>Preserves managed symbols while omitting optional native symbols from release distributions.</summary>
    /// <param name="includeNativeSymbols">Whether native symbols are requested.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PortableReleaseNativeSymbolsAreOptional(bool includeNativeSymbols)
    {
        const string properties = "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><Configuration>Release</Configuration>";
        var result = await EvaluateAsync(
            $"{properties}<RPFIncludeNativeDebugSymbols>{includeNativeSymbols}</RPFIncludeNativeDebugSymbols>",
            items: "<ResolvedFileToPublish Include=\"libSkiaSharp.pdb\" AssetType=\"native\" />" +
                "<ResolvedFileToPublish Include=\"Application.pdb\" AssetType=\"runtime\" />");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("Application.pdb");
        if (includeNativeSymbols)
        {
            await Assert.That(result.Output).Contains("libSkiaSharp.pdb");
        }
        else
        {
            await Assert.That(result.Output).DoesNotContain("libSkiaSharp.pdb");
        }
    }

    /// <summary>Ensures portable IDE evaluation includes existing generated XAML members.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [Test]
    public async Task PortableDesignTimeIncludesGeneratedView()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><DesignTimeBuild>true</DesignTimeBuild><OS>Unix</OS>", generatedView: true);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        if (OperatingSystem.IsWindows())
        {
            await Assert.That(result.Output).Contains("backend=WindowsWpf;wpf=true");
        }
        else
        {
            await Assert.That(result.Output).Contains("View.g.cs");
            await Assert.That(result.Output).Contains("backend=Portable;wpf=false");
        }
    }

    /// <summary>Evaluates SDK compatibility properties in a temporary MSBuild project.</summary>
    /// <param name="properties">The properties to evaluate.</param>
    /// <param name="generatedView">Whether an existing generated view is included.</param>
    /// <param name="items">The backend-specific package items.</param>
    /// <returns>The process exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Output)> EvaluateAsync(string properties, bool generatedView = false, string items = "")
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
                  <ItemGroup>{items}</ItemGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                  <Target Name="ReportBackend" AfterTargets="RPFValidateCompatibility" DependsOnTargets="RPFFilterNativeDebugSymbols">
                    <Message Importance="high"
                             Text="backend=$(RPFEffectiveBackend);wpf=$(UseWPF);tfm=$(TargetFramework);portable=$(RPFPortableWpf);packages=@(PackageReference);compile=@(Compile)" />
                    <Message Importance="high" Text="versions=@(PackageReference->'%(Identity)|%(Version)|%(VersionOverride)')" />
                    <Message Importance="high" Text="assets=@(PackageReference->'%(Identity)|%(ExcludeAssets)')" />
                    <Message Importance="high" Text="generated=$(RPFGeneratedFullPath)" />
                    <Message Importance="high" Text="publish=@(ResolvedFileToPublish)" />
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
