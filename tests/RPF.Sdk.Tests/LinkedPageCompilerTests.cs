// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies authoritative linked page inputs, logical resources, diagnostics, and stable SDK manifests.</summary>
[NotInParallel]
public sealed class LinkedPageCompilerTests
{
    /// <summary>The presentation and language declarations used by the synthetic source fixtures.</summary>
    private const string Namespaces = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

    /// <summary>The fixture application definition's physical path.</summary>
    private const string ProjectApplicationPath = "Project/App.xaml";

    /// <summary>The page deliberately excluded from authoritative fixture inputs.</summary>
    private const string ExcludedPagePath = "Project/Excluded.xaml";

    /// <summary>The unsupported source used to detect accidental page discovery.</summary>
    private const string InvalidMarkup = "<unsupported>";

    /// <summary>The generated partial source file pattern.</summary>
    private const string GeneratedSourcePattern = "*.g.cs";

    /// <summary>The directory containing external fixture source pages.</summary>
    private const string SharedDirectory = "Shared";

    /// <summary>The external main page's physical fixture path.</summary>
    private const string SharedMainPath = "Shared/Main.xaml";

    /// <summary>An authoritative manifest includes external pages and dictionaries while preserving their declared classes and logical URIs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkedPagesAndDictionariesUseLogicalPathsAndOriginalClasses()
    {
        const int GeneratedSourceCount = 3;
        using var fixture = new SourceFixture();
        var application = fixture.Write(ProjectApplicationPath, $"""
            <Application {Namespaces} x:Class="Host.App" StartupUri="InteractionLab/MainWindow.xaml">
              <Application.Resources><ResourceDictionary><ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="../Shared/Themes/Controls.xaml" />
              </ResourceDictionary.MergedDictionaries></ResourceDictionary></Application.Resources>
            </Application>
            """);
        var window = fixture.Write("Shared/MainWindow.xaml", $"<Window {Namespaces} x:Class=\"External.MainWindow\"><Button Content=\"Linked\" /></Window>");
        var colors = fixture.Write("Shared/Themes/Colors.xaml", $"<ResourceDictionary {Namespaces}><SolidColorBrush x:Key=\"Accent\" Color=\"Blue\" /></ResourceDictionary>");
        var controls = fixture.Write("Shared/Themes/Controls.xaml", $$"""
            <ResourceDictionary {{Namespaces}}>
              <ResourceDictionary.MergedDictionaries><ResourceDictionary Source="Colors.xaml" /></ResourceDictionary.MergedDictionaries>
              <Style TargetType="Button"><Setter Property="Background" Value="{StaticResource Accent}" /></Style>
            </ResourceDictionary>
            """);
        _ = fixture.Write(ExcludedPagePath, InvalidMarkup);
        var manifest = fixture.Manifest($"{application}|App.xaml", $"{window}|InteractionLab/MainWindow.xaml", $"{colors}|Themes/Colors.xaml", $"{controls}|Themes/Controls.xaml");
        Compiler.Compile(fixture.Project, fixture.Output, "HostAssembly", manifest);
        var appSource = await File.ReadAllTextAsync(Path.Combine(fixture.Output, "Host.App.g.cs"));
        var windowSource = await File.ReadAllTextAsync(Path.Combine(fixture.Output, "External.MainWindow.g.cs"));
        var registry = await File.ReadAllTextAsync(Path.Combine(fixture.Output, "RpfResourceRegistry.g.cs"));
        await Assert.That(appSource).Contains("RegisterPage(\"InteractionLab/MainWindow.xaml\", static () => new global::External.MainWindow())");
        await Assert.That(appSource).Contains("/HostAssembly;component/Themes/Controls.xaml");
        await Assert.That(windowSource).Contains("namespace External;");
        await Assert.That(windowSource).Contains("public partial class MainWindow");
        await Assert.That(registry).Contains("/HostAssembly;component/Themes/Colors.xaml");
        await Assert.That(registry).Contains("/HostAssembly;component/Themes/Controls.xaml");
        await Assert.That(registry).DoesNotContain(";component/../Shared/");
        await Assert.That(Directory.GetFiles(fixture.Output, GeneratedSourcePattern).Length).IsEqualTo(GeneratedSourceCount);
    }

    /// <summary>A linked application definition rebases its physical-relative startup page to the manifest's logical name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkedApplicationDefinitionRebasesStartupWindow()
    {
        using var fixture = new SourceFixture();
        var app = fixture.Write("Shared/App.xaml", $"<Application {Namespaces} x:Class=\"Shared.App\" StartupUri=\"MainWindow.xaml\" />");
        var window = fixture.Write("Shared/MainWindow.xaml", $"<Window {Namespaces} x:Class=\"Shared.MainWindow\" />");
        var manifest = fixture.Manifest($"{app}|App.xaml", $"{window}|Views/MainWindow.xaml");
        Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest);
        var source = await File.ReadAllTextAsync(Path.Combine(fixture.Output, "Shared.App.g.cs"));
        await Assert.That(source).Contains("StartupUri = new global::System.Uri(\"Views/MainWindow.xaml\"");
        await Assert.That(source).Contains("RegisterPage(\"Views/MainWindow.xaml\", static () => new global::Shared.MainWindow())");
    }

    /// <summary>Directory-based calls retain recursive project discovery and exclude generated build directories.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyDirectoryCallStillLoadsLocalPages()
    {
        const int GeneratedSourceCount = 2;
        using var fixture = new SourceFixture();
        _ = fixture.Write(ProjectApplicationPath, $"<Application {Namespaces} x:Class=\"Legacy.App\" StartupUri=\"Views/Main.xaml\" />");
        _ = fixture.Write("Project/Views/Main.xaml", $"<Window {Namespaces} x:Class=\"Legacy.Main\" />");
        _ = fixture.Write("Project/obj/Generated.xaml", InvalidMarkup);
        _ = fixture.Write("Shared/Other.xaml", InvalidMarkup);
        Compiler.Compile(fixture.Project, fixture.Output);
        var source = await File.ReadAllTextAsync(Path.Combine(fixture.Output, "Legacy.App.g.cs"));
        await Assert.That(source).Contains("RegisterPage(\"Views/Main.xaml\", static () => new global::Legacy.Main())");
        await Assert.That(Directory.GetFiles(fixture.Output, GeneratedSourcePattern).Length).IsEqualTo(GeneratedSourceCount);
    }

    /// <summary>Missing selected sources report both their physical location and manifest entry without deleting previous generated output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingLinkedPageReportsInputLocationAndPreservesPreviousOutput()
    {
        using var fixture = new SourceFixture();
        var existing = fixture.Write("Project/Main.xaml", $"<Window {Namespaces} x:Class=\"Host.Main\" />");
        var missing = Path.Combine(fixture.Root, SharedDirectory, "Missing.xaml");
        var manifest = fixture.Manifest($"{existing}|Main.xaml", $"{missing}|Linked/Missing.xaml");
        _ = Directory.CreateDirectory(fixture.Output);
        var previous = Path.Combine(fixture.Output, "Previous.g.cs");
        await File.WriteAllTextAsync(previous, "previous generated output");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{missing}(1,1): error RPF1001:");
        await Assert.That(exception.Message).Contains($"{manifest}(2,1)");
        await Assert.That(File.Exists(previous)).IsTrue();
    }

    /// <summary>Lexically equivalent physical aliases cannot emit the same source twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateNormalizedPhysicalPageReportsManifestLine()
    {
        using var fixture = new SourceFixture();
        var window = fixture.Write(SharedMainPath, $"<Window {Namespaces} x:Class=\"Shared.Main\" />");
        var alias = Path.Combine(fixture.Root, SharedDirectory, "..", SharedDirectory, "Main.xaml");
        var manifest = fixture.Manifest($"{window}|First.xaml", $"{alias}|Second.xaml");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{manifest}(2,1): error RPF1001:");
        await Assert.That(exception.Message).Contains("Duplicate source page");
    }

    /// <summary>Distinct physical sources cannot occupy the same normalized logical resource path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateLogicalPageReportsActionableLinkDiagnostic()
    {
        using var fixture = new SourceFixture();
        var first = fixture.Write("Shared/First.xaml", $"<Window {Namespaces} x:Class=\"Shared.First\" />");
        var second = fixture.Write("Shared/Second.xaml", $"<Window {Namespaces} x:Class=\"Shared.Second\" />");
        var manifest = fixture.Manifest($"{first}|Views/Main.xaml", $"{second}|Views/./Main.xaml");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{manifest}(2,1): error RPF1001:");
        await Assert.That(exception.Message).Contains("Set distinct Link metadata");
    }

    /// <summary>Different linked files cannot overwrite one generated partial class and report the duplicate's physical XAML location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateLinkedClassReportsPhysicalSource()
    {
        using var fixture = new SourceFixture();
        var first = fixture.Write("Shared/First.xaml", $"<Window {Namespaces} x:Class=\"Shared.Duplicate\" />");
        var second = fixture.Write("Shared/Second.xaml", $"<Window {Namespaces} x:Class=\"Shared.Duplicate\" />");
        var manifest = fixture.Manifest($"{first}|First.xaml", $"{second}|Second.xaml");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{second}(1,");
        await Assert.That(exception.Message).Contains("Duplicate x:Class");
        await Assert.That(exception.Message).Contains(first);
    }

    /// <summary>An explicitly requested missing manifest produces a diagnostic instead of compiling directory-discovered pages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingManifestDoesNotFallBackToDirectoryDiscovery()
    {
        using var fixture = new SourceFixture();
        _ = fixture.Write("Project/Local.xaml", $"<Window {Namespaces} x:Class=\"Host.Local\" />");
        var manifest = Path.Combine(fixture.Project, "missing.inputs");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{manifest}(1,1): error RPF1001:");
        await Assert.That(exception.Message).Contains("page input manifest does not exist");
    }

    /// <summary>Invalid logical names report the original manifest entry instead of falling back to directory discovery.</summary>
    /// <param name="link">The unsupported logical resource path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("../Outside.xaml")]
    [Arguments("/Root.xaml")]
    [Arguments("Views/Main.xaml?query")]
    [Arguments(".")]
    [Arguments("Path|unexpected-column")]
    public async Task InvalidLinkReportsManifestLocation(string link)
    {
        using var fixture = new SourceFixture();
        var window = fixture.Write(SharedMainPath, $"<Window {Namespaces} x:Class=\"Shared.Main\" />");
        var manifest = fixture.Manifest($"{window}|{link}");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{manifest}(1,1): error RPF1001:");
    }

    /// <summary>Invalid linked markup retains the physical page and literal source line for the diagnostic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidLinkedMarkupKeepsPhysicalSourceLine()
    {
        using var fixture = new SourceFixture();
        var window = fixture.Write(SharedMainPath, $"""
            <Window {Namespaces}
                    x:Class="Shared.Main"
                    Width="invalid" />
            """);
        var manifest = fixture.Manifest($"{window}|Virtual/Main.xaml");
        var exception = await Assert.That(() => Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains($"{window}(3,");
        await Assert.That(exception.Message).Contains("Expected a finite number");
    }

    /// <summary>An empty authoritative manifest excludes local files rather than triggering legacy discovery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyManifestRemainsAuthoritative()
    {
        using var fixture = new SourceFixture();
        _ = fixture.Write(ExcludedPagePath, InvalidMarkup);
        var manifest = fixture.Manifest();
        Compiler.Compile(fixture.Project, fixture.Output, "Host", manifest);
        await Assert.That(Directory.GetFiles(fixture.Output, GeneratedSourcePattern).Length).IsEqualTo(0);
    }

    /// <summary>The SDK captures linked Page/ApplicationDefinition items, honors removals and flags, and preserves an unchanged manifest timestamp.</summary>
    /// <param name="disabledDefault">The default item feature disabled in the fixture.</param>
    /// <param name="expectDefaultPage">Whether default page discovery remains enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("none", true)]
    [Arguments("items", false)]
    [Arguments("pages", false)]
    [Arguments("application", true)]
    public async Task SdkManifestUsesEvaluatedItemsAndWritesOnlyWhenDifferent(string disabledDefault, bool expectDefaultPage)
    {
        using var fixture = new SourceFixture();
        _ = fixture.Write(ProjectApplicationPath, $"<Application {Namespaces} x:Class=\"Local.App\" />");
        _ = fixture.Write("Project/Default.xaml", $"<Window {Namespaces} x:Class=\"Local.Default\" />");
        _ = fixture.Write(ExcludedPagePath, InvalidMarkup);
        _ = fixture.Write("Project/obj/Generated.xaml", InvalidMarkup);
        var app = fixture.Write("Shared/App.xaml", $"<Application {Namespaces} x:Class=\"Shared.App\" />");
        var linked = fixture.Write(SharedMainPath, $"<Window {Namespaces} x:Class=\"Shared.Main\" />");
        var sdk = Path.Combine(FindRoot(), "src", "RPF.Sdk", "Sdk");
        var defaultFlags = disabledDefault switch
        {
            "items" => "<EnableDefaultItems>false</EnableDefaultItems>",
            "pages" => "<EnableDefaultPageItems>false</EnableDefaultPageItems>",
            "application" => "<EnableDefaultApplicationDefinition>false</EnableDefaultApplicationDefinition>",
            _ => string.Empty,
        };
        var project = fixture.Write("Project/Probe.csproj", $"""
            <Project>
              <Import Project="{sdk}/Sdk.props" />
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework><UseWPF>true</UseWPF><RPFBackend>Portable</RPFBackend>
                {defaultFlags}
              </PropertyGroup>
              <ItemGroup>
                <ApplicationDefinition Remove="App.xaml" />
                <Page Remove="App.xaml;Excluded.xaml" />
                <ApplicationDefinition Include="../Shared/App.xaml" Link="App.xaml" />
                <Page Include="../Shared/Main.xaml" Link="Linked/Main.xaml" />
                <Page Update="Default.xaml" Link="Updated/Default.xaml" />
              </ItemGroup>
              <Import Project="{sdk}/Sdk.targets" />
            </Project>
            """);
        var first = await WriteSdkManifestAsync(project);
        var manifest = Path.Combine(fixture.Project, "obj", "rpf-xaml", "Debug", "net10.0", "rpf-pages.inputs");
        await AssertSdkExitAsync(project, first);
        await Assert.That(first.Output).DoesNotContain("error ");
        var content = await File.ReadAllTextAsync(manifest);
        await Assert.That(content).Contains($"{app}|App.xaml");
        await Assert.That(content).Contains($"{linked}|Linked/Main.xaml");
        await Assert.That(content).DoesNotContain("Excluded.xaml");
        await Assert.That(content).DoesNotContain("Generated.xaml");
        await Assert.That(content.Contains("Default.xaml|Updated/Default.xaml", StringComparison.Ordinal)).IsEqualTo(expectDefaultPage);
        await Assert.That(content).DoesNotContain($"{Path.Combine(fixture.Project, "App.xaml")}|");
        File.SetLastWriteTimeUtc(manifest, DateTime.UnixEpoch);
        var previousWrite = File.GetLastWriteTimeUtc(manifest);
        var second = await WriteSdkManifestAsync(project);
        var unchangedWrite = File.GetLastWriteTimeUtc(manifest);
        await AssertSdkExitAsync(project, second);
        await Assert.That(unchangedWrite).IsEqualTo(previousWrite);
    }

    /// <summary>Reports the complete SDK process diagnostics when its manifest target fails.</summary>
    /// <param name="project">The evaluated fixture project.</param>
    /// <param name="result">The process exit code and captured output.</param>
    /// <returns>The asynchronous exit assertion.</returns>
    private static async Task AssertSdkExitAsync(string project, (int ExitCode, string Output) result) =>
        await Assert.That(result.ExitCode).IsEqualTo(0).Because($"SDK input-manifest target for {project} must succeed. Process output:{Environment.NewLine}{result.Output}");

    /// <summary>Runs only the SDK's input-manifest target without restore, referenced-project builds, or code compilation.</summary>
    /// <param name="project">The isolated fixture project.</param>
    /// <returns>The process exit code and diagnostics.</returns>
    private static async Task<(int ExitCode, string Output)> WriteSdkManifestAsync(string project)
    {
        const int ManifestTimeoutSeconds = 30;
        using var process = new Process()
        {
            StartInfo = new("dotnet")
            {
                WorkingDirectory = FindRoot(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add(project);
        process.StartInfo.ArgumentList.Add("-target:RPFWriteXamlInputs");
        process.StartInfo.ArgumentList.Add("-nodeReuse:false");
        process.StartInfo.ArgumentList.Add("-nologo");
        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ManifestTimeoutSeconds));
        int exitCode;
        try
        {
            exitCode = await WaitForNormalExitAsync(process, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (exitCode, await output + await error);
    }

    /// <summary>Waits for a normal fixture exit and preserves cancellation semantics.</summary>
    /// <param name="process">The running SDK fixture process.</param>
    /// <param name="cancellationToken">The bounded fixture wait token.</param>
    /// <returns>The normal process exit code.</returns>
    private static async Task<int> WaitForNormalExitAsync(Process process, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        if (status.Canceled)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        if (status.Signal is not null)
        {
            throw new InvalidOperationException($"SDK manifest fixture terminated by signal {status.Signal}.");
        }

        return status.ExitCode;
#else
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
#endif
    }

    /// <summary>Finds the repository root containing the SDK imports under test.</summary>
    /// <returns>The repository's absolute path.</returns>
    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx"))
                && File.Exists(Path.Combine(directory.FullName, "src", "RPF.Sdk", "Sdk", "Sdk.props")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Cannot locate the RPF SDK source tree.");
    }

    /// <summary>Owns an isolated project and external source directory, cleaning generated files after each scenario.</summary>
    private sealed class SourceFixture : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="SourceFixture"/> class.</summary>
        public SourceFixture()
        {
            Root = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
            Project = Path.Combine(Root, "Project");
            Output = Path.Combine(Project, "obj", "generated");
            _ = Directory.CreateDirectory(Project);
        }

        /// <summary>Gets the isolated source fixture root.</summary>
        public string Root { get; }

        /// <summary>Gets the project source directory.</summary>
        public string Project { get; }

        /// <summary>Gets the compiler's generated source directory.</summary>
        public string Output { get; }

        /// <summary>Deletes all fixture source and generated files.</summary>
        public void Dispose() => Directory.Delete(Root, recursive: true);

        /// <summary>Writes one fixture source relative to the isolated root.</summary>
        /// <param name="relative">The relative fixture file.</param>
        /// <param name="content">The synthetic XAML, project, or metadata content.</param>
        /// <returns>The absolute source path.</returns>
        public string Write(string relative, string content)
        {
            var file = Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));
            _ = Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
            return file;
        }

        /// <summary>Writes the authoritative input manifest.</summary>
        /// <param name="entries">The physical-path and optional logical-path entries.</param>
        /// <returns>The absolute input manifest path.</returns>
        public string Manifest(params string[] entries) => Write("Project/pages.inputs", string.Join(Environment.NewLine, entries));
    }
}
