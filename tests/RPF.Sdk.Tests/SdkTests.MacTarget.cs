// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Covers the macOS target framework that a Mac gives to portable applications.</summary>
public sealed partial class SdkTests
{
    /// <summary>The properties of a portable application.</summary>
    private const string PortableApplication = "<UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend><OutputType>WinExe</OutputType>";

    /// <summary>A Mac builds an application for macOS, and any other host keeps the plain framework.</summary>
    /// <param name="framework">The requested framework.</param>
    /// <param name="portable">The plain framework.</param>
    /// <param name="minimum">The oldest macOS the application supports.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("net10.0-windows", "net10.0", "12.0")]
    [Arguments("net10.0", "net10.0", "12.0")]
    [Arguments("net11.0", "net11.0", "14.0")]
    public async Task ApplicationTargetsMacOSOnAMacOnly(string framework, string portable, string minimum)
    {
        var result = await EvaluateAsync(PortableApplication, globalProperties: [$"TargetFramework={framework}"]);
        var isMac = OperatingSystem.IsMacOS();
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($"wpf=false;tfm={(isMac ? $"{portable}-macos" : portable)};portable=true");
        await Assert.That(result.Output).Contains($"supportedversion={(isMac ? minimum : string.Empty)}");
    }

    /// <summary>A switch, another runtime and a library keep the plain framework on a Mac.</summary>
    /// <param name="properties">The properties that differ.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("<RPFUseMacTargetFramework>false</RPFUseMacTargetFramework>")]
    [Arguments("<RuntimeIdentifier>linux-x64</RuntimeIdentifier>")]
    [Arguments("<OutputType>Library</OutputType>")]
    public async Task OtherProjectsKeepThePlainFramework(string properties)
    {
        var result = await EvaluateAsync(PortableApplication + properties);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("backend=Portable;wpf=false;tfm=net10.0;portable=true");
    }

    /// <summary>An application for a Mac runtime targets macOS when a Mac builds it and keeps a version that the project sets for macOS.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ExplicitMacFrameworkKeepsItsVersion()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("The macOS SDK resolves on a Mac only.");
            return;
        }

        var result = await EvaluateAsync(
            $"{PortableApplication}<SupportedOSPlatformVersion>13.0</SupportedOSPlatformVersion>",
            globalProperties: ["TargetFramework=net10.0-macos", "RuntimeIdentifier=osx-arm64"]);
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("tfm=net10.0-macos;portable=true");
        await Assert.That(result.Output).Contains("supportedversion=13.0");
    }

    /// <summary>A list of frameworks is mapped as a whole, because NuGet names the build files of a package after each listed framework.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FrameworkListTargetsMacOSOnAMacOnly()
    {
        var output = await RunApplicationTargetAsync("<TargetFramework /><TargetFrameworks>net10.0;net11.0</TargetFrameworks>", string.Empty, string.Empty, "frameworks=$(TargetFrameworks);");
        await Assert.That(output).Contains(OperatingSystem.IsMacOS() ? "frameworks=net10.0-macos;net11.0-macos;" : "frameworks=net10.0;net11.0;");
    }

    /// <summary>The macOS trimmer stays out of a build that does not ask for trimming, and the values that a project sets are kept.</summary>
    /// <param name="properties">The properties of the project.</param>
    /// <param name="expected">The resulting values on a Mac.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("", "prepare=true;post=true;")]
    [Arguments("<LinkMode>None</LinkMode>", "prepare=true;post=true;")]
    [Arguments("<PrepareAssemblies>false</PrepareAssemblies>", "prepare=false;post=false;")]
    public async Task MacApplicationPreparesItsAssembliesWithoutTheTrimmer(string properties, string expected)
    {
        var output = await RunApplicationTargetAsync(
            $"<TargetFramework>net10.0</TargetFramework>{properties}",
            string.Empty,
            string.Empty,
            "prepare=$(PrepareAssemblies);post=$(PostProcessAssemblies);");
        await Assert.That(output).Contains(OperatingSystem.IsMacOS() ? expected : $"prepare={(properties.Contains("false", StringComparison.Ordinal) ? "false" : string.Empty)};post=;");
    }

    /// <summary>A macOS application that is not trimmed gets no trim warnings, as on the other systems; one that asks for trimming keeps them.</summary>
    /// <param name="properties">The properties of the project.</param>
    /// <param name="expected">Whether the analyzer runs on a Mac.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("", "false")]
    [Arguments("<LinkMode>None</LinkMode>", "false")]
    [Arguments("<LinkMode>SdkOnly</LinkMode>", "true")]
    [Arguments("<EnableTrimAnalyzer>true</EnableTrimAnalyzer>", "true")]
    public async Task MacApplicationRunsTheTrimAnalyzerOnlyWhenItIsTrimmed(string properties, string expected)
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Only a Mac maps an application to macOS.");
        }

        var output = await RunApplicationTargetAsync($"<TargetFramework>net10.0</TargetFramework>{properties}", string.Empty, string.Empty, "analyzer=$(EnableTrimAnalyzer);");
        await Assert.That(output).Contains($"analyzer={expected};");
    }

    /// <summary>Apple namespaces hide WPF types, so a WPF project reaches them through an alias, and a macOS project keeps them.</summary>
    /// <param name="framework">The framework that the project names.</param>
    /// <param name="usings">The global usings that remain.</param>
    /// <param name="alias">The alias of the Apple assembly.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("net10.0", "usings=Own|;", "alias=macos;")]
    [Arguments("net10.0-windows", "usings=Own|;", "alias=macos;")]
    [Arguments("net10.0-macos", "usings=Own|;Apple|macOS;", "alias=;")]
    public async Task AppleNamespacesStayOutOfWpfSources(string framework, string usings, string alias)
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Only a Mac maps an application to macOS.");
            return;
        }

        var output = await RunApplicationTargetAsync(
            $"<TargetFramework>{framework}</TargetFramework><ImplicitUsings>disable</ImplicitUsings>",
            """<Using Include="Own" /><Using Include="Apple" Platform="macOS" /><ReferencePathWithRefAssemblies Include="Microsoft.macOS.dll" />""",
            "RPFRemoveMacGlobalUsings;RPFHideMacNamespaces",
            "usings=@(Using->'%(Identity)|%(Platform)');alias=@(ReferencePathWithRefAssemblies->'%(Aliases)');");
        await Assert.That(output).Contains(usings);
        await Assert.That(output).Contains(alias);
    }

    /// <summary>Loose files keep their folder beside the assemblies of the bundle, and a library keeps the place that the macOS SDK chooses.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LooseFilesLieBesideTheBundledAssemblies()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Only a Mac builds an application bundle.");
            return;
        }

        var output = await RunApplicationTargetAsync(
            "<TargetFramework>net10.0</TargetFramework><_AssemblyPublishDir>App.app/Contents/MonoBundle/</_AssemblyPublishDir>",
            """
            <_SourceItemsToCopyToPublishDirectory Include="Assets/deep/a.bin" TargetPath="Assets/deep/a.bin" />
            <_SourceItemsToCopyToPublishDirectoryAlways Include="Library.dll" TargetPath="Library.dll" />
            <ResolvedFileToPublish Include="Assets/deep/a.bin;Library.dll" RelativePath="first" />
            """,
            "RPFTakeLooseFiles;RPFPlaceLooseFiles",
            "placed=@(ResolvedFileToPublish->'%(Identity)|%(RelativePath)');");
        await Assert.That(output).Contains("placed=Library.dll|first;Assets/deep/a.bin|App.app/Contents/MonoBundle/Assets/deep/a.bin;");
    }

    /// <summary>A missing bundle needs every signature again, so the records of the last ones are deleted with it.</summary>
    /// <param name="bundleExists">Whether the last bundle still exists.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SignatureRecordsLiveAsLongAsTheirBundle(bool bundleExists)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-signatures-");
        try
        {
            var record = Path.Combine(directory.FullName, "obj", "codesign", "App.app", "library");
            _ = Directory.CreateDirectory(Path.GetDirectoryName(record)!);
            await File.WriteAllTextAsync(record, string.Empty);
            var bundle = Path.Combine(directory.FullName, "App.app");
            if (bundleExists)
            {
                _ = Directory.CreateDirectory(bundle);
            }

            var project = Path.Combine(directory.FullName, "Probe.proj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <PropertyGroup><AppBundleDir>{bundle}</AppBundleDir><DeviceSpecificIntermediateOutputPath>obj/</DeviceSpecificIntermediateOutputPath></PropertyGroup>
                  <Import Project="{Path.Combine(FindRoot(), "build", "MacDesktopHost.targets")}" />
                </Project>
                """);
            var (exitCode, text) = await RunEvaluationAsync(project, "ForgetSignaturesOfMissingBundle");
            await Assert.That(exitCode).IsEqualTo(0).Because(text);
            await Assert.That(File.Exists(record)).IsEqualTo(bundleExists);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>The publish check rejects an application that loses code, and accepts the macOS trimmer when it keeps every assembly whole.</summary>
    /// <param name="framework">The target framework.</param>
    /// <param name="properties">The publish properties.</param>
    /// <param name="rejected">Whether the check stops the publish.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("net10.0-macos", "<PublishTrimmed>true</PublishTrimmed><TrimMode>copy</TrimMode>", false)]
    [Arguments("net10.0-macos", "<PublishTrimmed>true</PublishTrimmed><TrimMode>partial</TrimMode>", true)]
    [Arguments("net10.0-macos", "<PublishAot>true</PublishAot><TrimMode>copy</TrimMode>", true)]
    [Arguments("net10.0", "<PublishTrimmed>true</PublishTrimmed><TrimMode>copy</TrimMode>", true)]
    [Arguments("net10.0", "", false)]
    public async Task PublishCheckRejectsRealTrimmingOnly(string framework, string properties, bool rejected)
    {
        const string Check = "RPFValidateExtensionsPublish";
        var root = FindRoot();
        var directory = Directory.CreateTempSubdirectory("rpf-publish-check-");
        try
        {
            var project = Path.Combine(directory.FullName, "Probe.proj");
            var targets = Path.Combine(root, "src", "RPF.System.Xaml", "buildTransitive", "RPF.System.Xaml.targets");

            // The package assembly of the later ownership check is replaced, so that only the publish modes decide.
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <PropertyGroup><TargetFramework>{framework}</TargetFramework>{properties}</PropertyGroup>
                  <Import Project="{targets}" />
                  <Target Name="RPFInitializeExtensionsValidation" />
                </Project>
                """);
            var (_, text) = await RunEvaluationAsync(project, Check);
            await Assert.That(text.Contains("RPF0011", StringComparison.Ordinal)).IsEqualTo(rejected).Because(text);

            // Without the package assembly, the ownership check that follows an accepted mode cannot load.
            await Assert.That(text.Contains("MSB4062", StringComparison.Ordinal)).IsEqualTo(!rejected).Because(text);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Runs targets of a portable application and returns the values they leave behind.</summary>
    /// <param name="properties">The properties of the project.</param>
    /// <param name="items">The items of the project.</param>
    /// <param name="targets">The targets to run.</param>
    /// <param name="report">The text that reports the values.</param>
    /// <returns>The output of the build.</returns>
    private static async Task<string> RunApplicationTargetAsync(string properties, string items, string targets, string report)
    {
        var sdk = Path.Combine(FindRoot(), "src", SdkProjectName, "Sdk");
        var directory = Directory.CreateTempSubdirectory("rpf-mac-target-");
        try
        {
            var project = Path.Combine(directory.FullName, "Probe.csproj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{sdk}/Sdk.props" />
                  <PropertyGroup>{PortableApplication}{properties}</PropertyGroup>
                  <ItemGroup>{items}</ItemGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                  <Target Name="Report" DependsOnTargets="{targets}"><Message Importance="high" Text="{report}" /></Target>
                </Project>
                """);
            var (exitCode, text) = await RunEvaluationAsync(project, "Report");
            await Assert.That(exitCode).IsEqualTo(0).Because(text);
            return text;
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Runs one target of a project file.</summary>
    /// <param name="project">The project file.</param>
    /// <param name="target">The target to run.</param>
    /// <returns>The exit code and the combined output.</returns>
    private static async Task<(int ExitCode, string Output)> RunEvaluationAsync(string project, string target)
    {
        using var process = CreateEvaluationProcess(FindRoot(), project, null, target);
        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        return (await WaitForNormalExitAsync(process), await output + await error);
    }
}
