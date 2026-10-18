// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks SDK evaluation against real MSBuild projects.</summary>
public sealed partial class SdkTests
{
    /// <summary>The optional geometry package identity.</summary>
    private const string GeometryPackage = "RPF.Native";

    /// <summary>The binary markup package identity.</summary>
    private const string BamlPackage = "RPF.Baml";

    /// <summary>The isolated assembly host package identity.</summary>
    private const string CompatibilityPackage = "RPF.Wpf.Compatibility";

    /// <summary>The portable manipulation package identity.</summary>
    private const string ManipulationsPackage = "RPF.Input.Manipulations";

    /// <summary>The physical canonical WindowsBase implementation package.</summary>
    private const string CanonicalFoundationPackage = "RPF.WindowsBase.Canonical";

    /// <summary>The package-only foundation compatibility entry point.</summary>
    private const string FoundationFacadePackage = "RPF.WindowsBase.Facade";

    /// <summary>The source project supplying the old unsigned assembly identity.</summary>
    private const string LegacyFoundationProject = "RPF.WindowsBase.LegacyShim.csproj";

    /// <summary>The SDK project directory name.</summary>
    private const string SdkProjectName = "RPF.Sdk";

    /// <summary>The Linux x64 runtime identifier.</summary>
    private const string LinuxX64Rid = "linux-x64";

    /// <summary>The Linux native window host file.</summary>
    private const string LinuxNativeWindowFile = "librpf_window.so";

    /// <summary>The native window fixture contents.</summary>
    private const string NativeWindowFixtureContent = "native-window-host";

    /// <summary>The shared portable executable project properties.</summary>
    private const string PortableWinExeProperties = "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>WinExe</OutputType>";

    /// <summary>The native designer property report.</summary>
    private const string NativeDesignerReport = "backend=WindowsWpf;wpf=true;tfm=net10.0-windows";

    /// <summary>Checks the default icon for executable SDK projects.</summary>
    /// <param name="outputType">The executable output type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Exe")]
    [Arguments("WinExe")]
    public async Task ExecutableDefaultsToRpfIcon(string outputType)
    {
        var result = await EvaluateAsync($"<OutputType>{outputType}</OutputType>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($"icon={Path.Combine(FindRoot(), "src", SdkProjectName, "Sdk", "rpf-icon.ico")}");
    }

    /// <summary>Preserves the application's icon selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExecutablePreservesCustomIcon()
    {
        var result = await EvaluateAsync("<OutputType>WinExe</OutputType><ApplicationIcon>custom.ico</ApplicationIcon>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("icon=custom.ico");
    }

    /// <summary>Leaves library icon resources unset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LibraryDoesNotReceiveApplicationIcon()
    {
        var result = await EvaluateAsync("<OutputType>Library</OutputType>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("icon=;");
    }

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
        await Assert.That(result.Output).DoesNotContain("RPF.Input.Manipulations");
        await Assert.That(result.Output).DoesNotContain(CanonicalFoundationPackage);
        await Assert.That(result.Output).DoesNotContain(FoundationFacadePackage);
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
        await Assert.That(result.Output).Contains("constants=").And.Contains("RPF_PORTABLE");
    }

    /// <summary>Ensures native WPF builds do not compile portable-only application branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeWpfOmitsPortableCompilationSymbol()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=WindowsWpf");
        await Assert.That(result.Output).DoesNotContain("RPF_PORTABLE");
    }

    /// <summary>Normalizes framework and platform properties supplied by CLI or inner builds.</summary>
    /// <param name="framework">The globally requested Windows framework.</param>
    /// <param name="portableFramework">The effective portable framework.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("net8.0-windows", "net8.0")]
    [Arguments("net10.0-windows10.0.19041.0", "net10.0")]
    public async Task PortableWpfNormalizesGlobalFramework(string framework, string portableFramework)
    {
        var result = await EvaluateAsync(
            "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend>",
            globalProperties: [$"TargetFramework={framework}", "TargetPlatformIdentifier=Windows", "TargetPlatformVersion=10.0.19041.0", "SupportedOSPlatformVersion=7.0"]);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($"backend=Portable;wpf=false;tfm={portableFramework};portable=true");
        await Assert.That(result.Output).Contains($"original={framework};windows=True;platform=;platformversion=;supportedversion=");
        await Assert.That(result.Output).Contains("RPF.Reactive");
    }

    /// <summary>Preserves a globally requested framework when native WPF is selected.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativeWpfPreservesGlobalFramework()
    {
        var result = await EvaluateAsync(
            "<UseWPF>true</UseWPF><RPFBackend>WindowsWpf</RPFBackend>",
            globalProperties: ["TargetFramework=net8.0-windows"]);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=WindowsWpf;wpf=true;tfm=net8.0-windows");
        await Assert.That(result.Output).DoesNotContain("RPF.PresentationFramework");
        await Assert.That(result.Output).DoesNotContain("RPF.Input.Manipulations");
        await Assert.That(result.Output).DoesNotContain(CanonicalFoundationPackage);
        await Assert.That(result.Output).DoesNotContain(FoundationFacadePackage);
        await Assert.That(result.Output).DoesNotContain(LegacyFoundationProject);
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
        await Assert.That(result.Output).Contains(LegacyFoundationProject);
        await Assert.That(result.Output).Contains("RPF.System.Xaml");
        await Assert.That(result.Output).DoesNotContain($"{ManipulationsPackage}|RPF_SOURCE_VERSION|");
        await Assert.That(result.Output).Contains("projects=").And.Contains($"{ManipulationsPackage}.csproj");
        await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Skia");
        await Assert.That(result.Output).DoesNotContain("RPF.Baml");
        await Assert.That(result.Output).DoesNotContain("RPF.Wpf.Compatibility");
        await Assert.That(result.Output).DoesNotContain(GeometryPackage);
        await Assert.That(result.Output).DoesNotContain("WpfBootstrap.cs");
    }

    /// <summary>Replaces source foundation and manipulation packages in both version modes.</summary>
    /// <param name="centralVersions">Whether central package management is enabled.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceSdkUsesFoundationAndManipulationsProjects(bool centralVersions)
    {
        var result = await EvaluateAsync(
            $"<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>Library</OutputType><ManagePackageVersionsCentrally>{centralVersions}</ManagePackageVersionsCentrally>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).DoesNotContain($"{ManipulationsPackage}|RPF_SOURCE_VERSION|");
        await Assert.That(result.Output).DoesNotContain($"{ManipulationsPackage}||RPF_SOURCE_VERSION");
        await Assert.That(result.Output).DoesNotContain(CanonicalFoundationPackage);
        await Assert.That(result.Output).DoesNotContain(FoundationFacadePackage);
        await Assert.That(result.Output).Contains("projects=").And.Contains($"{ManipulationsPackage}.csproj");
        await Assert.That(result.Output).Contains("RPF.WindowsBase/RPF.WindowsBase.csproj");
        await Assert.That(result.Output).Contains(LegacyFoundationProject);
    }

    /// <summary>Includes canonical and compatibility entry packages with explicit release version metadata.</summary>
    /// <param name="centralVersions">Whether central package management is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InstalledSdkUsesCanonicalFoundationAndFacadePackages(bool centralVersions)
    {
        var result = await EvaluateAsync(
            "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>Library</OutputType>" +
            $"<ManagePackageVersionsCentrally>{centralVersions}</ManagePackageVersionsCentrally><RPFVersion>1.2.3</RPFVersion>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        var metadata = centralVersions ? "||1.2.3" : "|1.2.3|";
        await Assert.That(result.Output).Contains(CanonicalFoundationPackage + metadata);
        await Assert.That(result.Output).Contains(FoundationFacadePackage + metadata);
        await Assert.That(result.Output).DoesNotContain(LegacyFoundationProject);
    }

    /// <summary>Copies the source-built platform host using the package-equivalent RID name.</summary>
    /// <param name="runtimeIdentifier">The runtime identifier under test.</param>
    /// <param name="nativeFile">The expected native host file.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("win-x64", "rpf_window.dll")]
    [Arguments("win-arm64", "rpf_window.dll")]
    [Arguments(LinuxX64Rid, LinuxNativeWindowFile)]
    [Arguments("linux-arm64", LinuxNativeWindowFile)]
    [Arguments("osx-x64", "librpf_window.dylib")]
    [Arguments("osx-arm64", "librpf_window.dylib")]
    public async Task SourceSdkCopiesNativeWindowHost(string runtimeIdentifier, string nativeFile)
    {
        var nativeRoot = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        var runtimeDirectory = Path.Combine(nativeRoot, runtimeIdentifier);
        _ = Directory.CreateDirectory(runtimeDirectory);
        await File.WriteAllTextAsync(Path.Combine(runtimeDirectory, nativeFile), runtimeIdentifier);
        try
        {
            var result = await EvaluateAsync(
                PortableWinExeProperties +
                $"<RuntimeIdentifier>{runtimeIdentifier}</RuntimeIdentifier><RPFNativeAssetsRoot>{nativeRoot}</RPFNativeAssetsRoot>");
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Output).Contains($"{nativeRoot}/{runtimeIdentifier}/{nativeFile}|{nativeFile}|PreserveNewest|PreserveNewest");
        }
        finally
        {
            Directory.Delete(nativeRoot, recursive: true);
        }
    }

    /// <summary>Exercises the standard output and publish content pipelines for the source native host.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SourceSdkCopiesNativeWindowHostToBuildAndPublishOutputs()
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        var nativeRoot = Path.Combine(directory, "native");
        var nativeDirectory = Path.Combine(nativeRoot, LinuxX64Rid);
        var nativePath = Path.Combine(nativeDirectory, LinuxNativeWindowFile);
        var buildOutput = Path.Combine(directory, "build");
        var publishOutput = Path.Combine(directory, "publish");
        _ = Directory.CreateDirectory(nativeDirectory);
        await File.WriteAllTextAsync(nativePath, NativeWindowFixtureContent);
        try
        {
            var project = await CreateNativeCopyProbeAsync(root, directory, nativeRoot, buildOutput, publishOutput);
            using var process = CreateEvaluationProcess(root, project, globalProperties: null, target: "CopyNativeProbe", restore: true);
            _ = process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            var exitCode = await WaitForNormalExitAsync(process);
            var combinedOutput = await output + await error;

            await Assert.That(exitCode).IsEqualTo(0).Because(combinedOutput);
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(buildOutput, LinuxNativeWindowFile))).IsEqualTo(NativeWindowFixtureContent);
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(publishOutput, LinuxNativeWindowFile))).IsEqualTo(NativeWindowFixtureContent);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Fails source application builds when their required native host has not been built.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SourceSdkRejectsMissingNativeWindowHost()
    {
        var nativeRoot = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(nativeRoot);
        try
        {
            var result = await EvaluateAsync(
                PortableWinExeProperties +
                $"<RuntimeIdentifier>{LinuxX64Rid}</RuntimeIdentifier><RPFNativeAssetsRoot>{nativeRoot}</RPFNativeAssetsRoot>");
            await Assert.That(result.ExitCode).IsNotEqualTo(0);
            await Assert.That(result.Output).Contains("RPF0009").And.Contains($"{nativeRoot}/{LinuxX64Rid}/{LinuxNativeWindowFile}");
        }
        finally
        {
            Directory.Delete(nativeRoot, recursive: true);
        }
    }

    /// <summary>Rejects source application RIDs without a native window-library convention.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SourceSdkRejectsUnsupportedNativeWindowRid()
    {
        var result = await EvaluateAsync($"{PortableWinExeProperties}<RuntimeIdentifier>browser-wasm</RuntimeIdentifier>");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("RPF0008").And.Contains("browser-wasm");
    }

    /// <summary>Leaves installed SDK applications on NuGet runtime-asset resolution.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InstalledSdkDoesNotInjectSourceNativeWindowHost()
    {
        var isolatedPlatformProject = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"), "RPF.Platform.Rust.csproj");
        var result = await EvaluateAsync(
            PortableWinExeProperties +
            $"<RuntimeIdentifier>{LinuxX64Rid}</RuntimeIdentifier><RPFSourcePlatformProject>{isolatedPlatformProject}</RPFSourcePlatformProject>");
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("native=;");
        await Assert.That(result.Output).DoesNotContain("RPF0009");
    }

    /// <summary>Ensures geometry packages require an explicit application option.</summary>
    /// <param name="geometry">Whether the optional package is requested.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PortableApplicationIncludesGeometryOnlyWhenRequested(bool geometry)
    {
        var properties = PortableWinExeProperties;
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
        await Assert.That(result.Output).Contains(LegacyFoundationProject);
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
        await Assert.That(result.Output).Contains("RPF.WindowsBase.Canonical||1.2.3");
        await Assert.That(result.Output).Contains("RPF.System.Xaml||1.2.3");
        await Assert.That(result.Output).Contains("RPF.Input.Manipulations||1.2.3");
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
    /// <param name="globalProperties">The MSBuild global property assignments.</param>
    /// <returns>The process exit code and combined output.</returns>
    private static async Task<(int ExitCode, string Output)> EvaluateAsync(string properties, bool generatedView = false, string items = "", string[]? globalProperties = null)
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

            var sdk = Path.Combine(root, "src", SdkProjectName, "Sdk");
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
                    <Message Importance="high" Text="projects=@(ProjectReference->'%(Identity)')" />
                    <Message Importance="high" Text="generated=$(RPFGeneratedFullPath)" />
                    <Message Importance="high" Text="publish=@(ResolvedFileToPublish)" />
                    <Message Importance="high" Text="native=@(Content->'%(Identity)|%(Link)|%(CopyToOutputDirectory)|%(CopyToPublishDirectory)');" />
                    <Message Importance="high" Text="icon=$(ApplicationIcon);" />
                    <Message Importance="high" Text="constants=$(DefineConstants)" />
                    <Message Importance="high" Text="original=$(RPFOriginalTargetFramework);windows=$(RPFWindowsTarget);platform=$(TargetPlatformIdentifier);platformversion=$(TargetPlatformVersion);supportedversion=$(SupportedOSPlatformVersion)" />
                  </Target>
                </Project>
                """);
            using var process = CreateEvaluationProcess(root, project, globalProperties);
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

    /// <summary>Creates an isolated project that exercises standard native content copy targets.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="directory">The isolated fixture directory.</param>
    /// <param name="nativeRoot">The native asset root.</param>
    /// <param name="buildOutput">The build output directory.</param>
    /// <param name="publishOutput">The publish output directory.</param>
    /// <returns>The generated project path.</returns>
    private static async Task<string> CreateNativeCopyProbeAsync(
        string root,
        string directory,
        string nativeRoot,
        string buildOutput,
        string publishOutput)
    {
        var sdk = Path.Combine(root, "src", SdkProjectName, "Sdk");
        var project = Path.Combine(directory, "CopyProbe.csproj");
        await File.WriteAllTextAsync(project, $"""
            <Project>
              <Import Project="{sdk}/Sdk.props" />
              <PropertyGroup>
                <TargetFramework>net10.0-windows</TargetFramework>
                <UseWPF>true</UseWPF>
                <RPFBackend>Portable</RPFBackend>
                <OutputType>WinExe</OutputType>
                <RuntimeIdentifier>{LinuxX64Rid}</RuntimeIdentifier>
                <RPFNativeAssetsRoot>{nativeRoot}</RPFNativeAssetsRoot>
                <OutDir>{buildOutput}{Path.DirectorySeparatorChar}</OutDir>
                <PublishDir>{publishOutput}{Path.DirectorySeparatorChar}</PublishDir>
                <UseAppHost>false</UseAppHost>
                <SelfContained>false</SelfContained>
              </PropertyGroup>
              <Import Project="{sdk}/Sdk.targets" />
              <ItemGroup>
                <PackageReference Remove="@(PackageReference)" />
                <ProjectReference Remove="@(ProjectReference)" />
                <Compile Remove="@(Compile)" />
              </ItemGroup>
              <Target Name="CopyNativeProbe" DependsOnTargets="RPFValidateCompatibility;_CopySourceItemsToOutputDirectory;_ComputeCopyToPublishDirectoryItems">
                <ItemGroup>
                  <_NativePublish Include="@(ResolvedFileToPublish)" Condition="'%(Filename)%(Extension)' == '{LinuxNativeWindowFile}'" />
                </ItemGroup>
                <Error Condition="'@(_NativePublish->Count())' != '1'" Text="Expected exactly one native publish item, found @(_NativePublish->Count())." />
                <MakeDir Directories="$(PublishDir)" />
                <Copy SourceFiles="@(_NativePublish)" DestinationFiles="@(_NativePublish->'$(PublishDir)%(RelativePath)')" />
              </Target>
            </Project>
            """);
        return project;
    }

    /// <summary>Creates an MSBuild evaluation process with optional global properties.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="project">The fixture project path.</param>
    /// <param name="globalProperties">The global property assignments.</param>
    /// <param name="target">The MSBuild target to invoke.</param>
    /// <param name="restore">Whether to restore the isolated fixture before invoking its target.</param>
    /// <returns>The process ready to start.</returns>
    private static Process CreateEvaluationProcess(
        string root,
        string project,
        string[]? globalProperties,
        string target = "RPFValidateCompatibility",
        bool restore = false)
    {
        var process = new Process()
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
        if (restore)
        {
            process.StartInfo.ArgumentList.Add("-restore");
        }

        process.StartInfo.ArgumentList.Add($"-t:{target}");
        process.StartInfo.ArgumentList.Add("-nologo");
        if (globalProperties is not null)
        {
            foreach (var property in globalProperties)
            {
                process.StartInfo.ArgumentList.Add($"-p:{property}");
            }
        }

        return process;
    }

    /// <summary>Waits for a fixture process to exit normally.</summary>
    /// <param name="process">The fixture process.</param>
    /// <returns>The normal process exit code.</returns>
    private static async Task<int> WaitForNormalExitAsync(Process process)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        if (status.Signal is not null || status.Canceled)
        {
            throw new InvalidOperationException("Fixture process did not exit normally.");
        }

        return status.ExitCode;
#else
        await process.WaitForExitAsync();
        return process.ExitCode;
#endif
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
