// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Compiles media markup against actual portable contracts and executes its generated URI and property initialization.</summary>
public sealed class MediaElementCompilerTests
{
    /// <summary>The portable presentation XML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The linked application's published page identity, deliberately different from the physical source.</summary>
    private const string LogicalPage = "Published Views/Linked.xaml";

    /// <summary>The physical XAML filename shared by source and diagnostic fixtures.</summary>
    private const string PhysicalPage = "Physical.xaml";

    /// <summary>The bounded wait for compiling a generated contract fixture.</summary>
    private const int CompilerTimeoutSeconds = 30;

    /// <summary>The independently prepared view partial with exact runtime media event argument contracts.</summary>
    private const string ContractHandlersSource = """
        #nullable enable
        namespace MediaCompilerContract
        {
            public partial class View : global::System.Windows.Controls.UserControl
            {
                private int _routedEvents;
                private bool _correctSender = true;
                private void HandleRouted(object sender, global::System.Windows.RoutedEventArgs args)
                {
                    _routedEvents++;
                    _correctSender &= global::System.Object.ReferenceEquals(sender, Clip);
                }
                private void HandleFailed(object sender, global::System.Windows.ExceptionRoutedEventArgs args) { _ = args.ErrorException; }
                private void HandleScript(object sender, global::System.Windows.MediaScriptCommandRoutedEventArgs args)
                {
                    _ = args.ParameterType;
                    _ = args.ParameterValue;
                }
            }
        }
        """;

    /// <summary>The independently prepared view partial that verifies template resources and media-root side effects.</summary>
    private const string ContractTemplateSource = """
        namespace MediaCompilerContract
        {
            public partial class View
            {
                private static bool VerifyTemplate(View view, global::System.Uri pageUri, global::System.Uri original)
                {
                    var template = (global::System.Windows.Controls.ControlTemplate)view.Resources["MediaTemplate"];
                    var templated = (global::System.Windows.Controls.MediaElement)template.Factory!(new global::System.Windows.Controls.Button());
                    templated.Resources["MediaBalance"] = -0.2d;
                    var valid = ((global::System.Windows.Markup.IUriContext)templated).BaseUri == pageUri &&
                        templated.Source == original && templated.Volume == 0.65d && templated.Balance == -0.2d &&
                        templated.SpeedRatio == 1.5d && templated.Stretch == global::System.Windows.Media.Stretch.Fill &&
                        templated.StretchDirection == global::System.Windows.Controls.StretchDirection.DownOnly;
                    templated.Resources["MediaBalance"] = 0.1d;
                    valid &= templated.Balance == 0.1d;
                    var root = new RootMedia();
                    root.InitializeComponent();
                    valid &= root.SourceSawBase;
                    root.Close();
                    templated.Close();
                    return valid;
                }
            }
        }
        """;

    /// <summary>The independently prepared real MediaElement subclass observing context at the first source side effect.</summary>
    private const string ContractRootSource = """
        namespace MediaCompilerContract
        {
            public partial class RootMedia : global::System.Windows.Controls.MediaElement
            {
                public bool SourceSawBase { get; private set; }
                protected override void OnPropertyChanged(global::System.Windows.DependencyPropertyChangedEventArgs args)
                {
                    if (args.Property == SourceProperty)
                        SourceSawBase = ((global::System.Windows.Markup.IUriContext)this).BaseUri is { IsAbsoluteUri: true };
                    base.OnPropertyChanged(args);
                }
            }
        }
        """;

    /// <summary>Verifies typed events, scalar values, bindings, resources and templates in compiled emitted C#, including linked page URI semantics.</summary>
    /// <param name="source">The unmodified media source URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("../Assets/clip.mp4")]
    [Arguments("../Assets/clip%20one.mp4")]
    [Arguments("clip.mp4?edition=2#chapter")]
    [Arguments("https://media.example.test/clip.mp4")]
    public async Task LinkedMediaViewCompilesAndInitializesRealContracts(string source)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var project = Path.Combine(directory, "Project");
            var shared = Path.Combine(directory, "Shared");
            _ = Directory.CreateDirectory(project);
            _ = Directory.CreateDirectory(shared);
            var input = Path.Combine(shared, PhysicalPage);
            await File.WriteAllTextAsync(input, MediaMarkup(source));
            var rootInput = Path.Combine(shared, "RootMedia.xaml");
            await File.WriteAllTextAsync(rootInput, $"""
                <MediaElement xmlns="{PresentationNamespace}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                              x:Class="MediaCompilerContract.RootMedia" Source="../Assets/root.mp4"
                              LoadedBehavior="Manual" UnloadedBehavior="Close" />
                """);
            var manifest = Path.Combine(project, "pages.inputs");
            await File.WriteAllTextAsync(manifest, $"{input}|{LogicalPage}{Environment.NewLine}{rootInput}|Published Views/RootMedia.xaml");
            var output = Path.Combine(project, "generated");
            Compiler.Compile(project, output, "MediaContract", manifest);
            var generated = Path.Combine(output, "MediaCompilerContract.View.g.cs");
            var emitted = await File.ReadAllTextAsync(generated);
            await Assert.That(emitted).Contains($"Path.Combine(global::System.AppContext.BaseDirectory, \"{LogicalPage}\")");
            await Assert.That(emitted).DoesNotContain(input);
            await Assert.That(emitted).Contains("global::System.UriKind.RelativeOrAbsolute");
            await Assert.That(emitted).Contains("SetBinding(\"Source\"");
            await Assert.That(emitted).Contains("SetTemplateValue(global::System.Windows.Controls.MediaElement.SourceProperty, (global::System.Uri)");
            await Assert.That(emitted).Contains("SetTemplateResourceReference(global::System.Windows.Controls.MediaElement.BalanceProperty");
            await Assert.That(emitted).DoesNotContain("SpeedRatioProperty");

            var codeBehind = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(codeBehind, ContractSource());
            var assembly = await CompileGeneratedAsync(directory, generated, Path.Combine(output, "MediaCompilerContract.RootMedia.g.cs"), codeBehind);
            var context = new System.Runtime.Loader.AssemblyLoadContext($"MediaCompiler-{Guid.NewGuid():N}", isCollectible: true);
            try
            {
                var fixture = context.LoadFromAssemblyPath(assembly).GetType("MediaCompilerContract.View", throwOnError: true)!;
                var verify = fixture.GetMethod("Verify", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
                var result = (bool)verify.Invoke(null, [source])!;
                await Assert.That(result).IsTrue();
            }
            finally
            {
                context.Unload();
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks the URI context is emitted before source side effects, regardless of source attribute order or template storage.</summary>
    /// <param name="template">Whether initialization belongs to a template factory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BaseUriPrecedesSourceAssignment(bool template)
    {
        var element = XElement.Parse($"<MediaElement xmlns=\"{PresentationNamespace}\" Source=\"../Assets/clip.mp4\" UnloadedBehavior=\"Play\" />");
        var emitter = new XamlEmitter(new(PhysicalPage), LogicalPage);
        _ = emitter.Emit(element, null, template);
        var statements = emitter.Statements.ToString();
        var contextPosition = statements.IndexOf(").BaseUri =", StringComparison.Ordinal);
        var sourcePosition = statements.IndexOf(template ? ".SetTemplateValue(global::System.Windows.Controls.MediaElement.SourceProperty," : ".Source =", StringComparison.Ordinal);
        await Assert.That(contextPosition >= 0 && sourcePosition > contextPosition).IsTrue();
    }

    /// <summary>Checks media value and handler diagnostics remain attached to the source page and attribute line.</summary>
    /// <param name="attributes">The invalid media attribute.</param>
    /// <param name="diagnostic">The expected compiler diagnostic.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Volume=\"NaN\"", "finite number")]
    [Arguments("Balance=\"Infinity\"", "finite number")]
    [Arguments("SpeedRatio=\"Infinity\"", "finite number")]
    [Arguments("IsMuted=\"sometimes\"", "True or False")]
    [Arguments("ScrubbingEnabled=\"sometimes\"", "True or False")]
    [Arguments("MediaFailed=\"bad-handler\"", "requires a method name")]
    public async Task InvalidMediaMarkupRetainsSourceDiagnostics(string attributes, string diagnostic)
    {
        var element = XElement.Parse(
            $"""
            <MediaElement xmlns="{PresentationNamespace}"
                          {attributes} />
            """,
            LoadOptions.SetLineInfo);
        var emitter = new XamlEmitter(new("MediaValues.xaml"), LogicalPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("MediaValues.xaml(2,");
        await Assert.That(error.Message).Contains(diagnostic);
    }

    /// <summary>Checks adding the media element does not claim unsupported WPF elements.</summary>
    /// <param name="name">The unsupported presentation element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("WebBrowser")]
    [Arguments("MediaTimeline")]
    public async Task UnsupportedPresentationElementsRemainDiagnostics(string name)
    {
        var element = XElement.Parse($"<{name} xmlns=\"{PresentationNamespace}\" />");
        var emitter = new XamlEmitter(new("Unsupported.xaml"), LogicalPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains($"Unsupported element '{name}'");
    }

    /// <summary>Checks CLR types with the same local name do not acquire a portable media URI context cast.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomClrMediaElementDoesNotAcquireUriContext()
    {
        var element = XElement.Parse("<local:MediaElement xmlns:local=\"clr-namespace:Custom\" />");
        var emitter = new XamlEmitter(new("Custom.xaml"), LogicalPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).DoesNotContain("IUriContext");
        await Assert.That(emitter.Statements.ToString()).Contains("new global::Custom.MediaElement()");
    }

    /// <summary>Checks the second emitter for a classed dictionary retains the same logical media context as its resource factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClassedDictionaryRetainsLogicalMediaContext()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            var input = Path.Combine(directory, PhysicalPage);
            await File.WriteAllTextAsync(input, $"""
                <ResourceDictionary xmlns="{PresentationNamespace}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                    x:Class="MediaCompilerContract.Dictionary">
                  <DataTemplate x:Key="Media">
                    <MediaElement Source="../Assets/clip.mp4" LoadedBehavior="Manual" UnloadedBehavior="Close" />
                  </DataTemplate>
                </ResourceDictionary>
                """);
            var manifest = Path.Combine(directory, "pages.inputs");
            await File.WriteAllTextAsync(manifest, $"{input}|{LogicalPage}");
            var output = Path.Combine(directory, "generated");
            Compiler.Compile(directory, output, "MediaContract", manifest);
            var initializer = await File.ReadAllTextAsync(Path.Combine(output, "MediaCompilerContract.Dictionary.g.cs"));
            var registry = await File.ReadAllTextAsync(Path.Combine(output, "RpfResourceRegistry.g.cs"));
            const string Context = $"Path.Combine(global::System.AppContext.BaseDirectory, \"{LogicalPage}\")";
            await Assert.That(initializer).Contains(Context);
            await Assert.That(registry).Contains(Context);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Builds markup exercising ordinary initialization and a resource-capturing media template.</summary>
    /// <param name="source">The source literal, escaped as an XML attribute.</param>
    /// <returns>The source XAML.</returns>
    private static string MediaMarkup(string source) => $$"""
        <UserControl xmlns="{{PresentationNamespace}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     x:Class="MediaCompilerContract.View">
          <UserControl.Resources>
            <ControlTemplate x:Key="MediaTemplate" TargetType="Button">
              <MediaElement Source="{StaticResource ClipUri}" Volume="{StaticResource MediaVolume}"
                            Balance="{DynamicResource MediaBalance}" LoadedBehavior="Manual" UnloadedBehavior="Close"
                            SpeedRatio="1.5" Stretch="Fill" StretchDirection="DownOnly" />
            </ControlTemplate>
          </UserControl.Resources>
          <StackPanel>
            <MediaElement {{new XAttribute("Source", source)}} x:Name="Clip" Volume="0.75" Balance="-0.25"
                          IsMuted="True" ScrubbingEnabled="True" LoadedBehavior="Manual" UnloadedBehavior="Close"
                          SpeedRatio="1.25" Stretch="UniformToFill" StretchDirection="UpOnly"
                          MediaOpened="HandleRouted" MediaEnded="HandleRouted" BufferingStarted="HandleRouted"
                          BufferingEnded="HandleRouted" MediaFailed="HandleFailed" ScriptCommand="HandleScript" />
            <MediaElement Source="{Binding Source}" Volume="{Binding Volume}" LoadedBehavior="Manual" UnloadedBehavior="Close" />
          </StackPanel>
        </UserControl>
        """;

    /// <summary>Combines independently prepared partial-class sources for the compiled media contract.</summary>
    /// <returns>The complete compiled fixture source.</returns>
    private static string ContractSource() => string.Join(
        Environment.NewLine,
        ContractHandlersSource,
        ContractVerificationSource(),
        ContractTemplateSource,
        ContractRootSource);

    /// <summary>Prepares execution checks for generated scalar initialization, URI resolution and event hookups.</summary>
    /// <returns>The independently scoped verification entry point.</returns>
    private static string ContractVerificationSource() => $$"""
        namespace MediaCompilerContract
        {
            public partial class View
            {
                public static bool Verify(string source)
                {
                    var view = new View();
                    view.Resources["ClipUri"] = new global::System.Uri(source, global::System.UriKind.RelativeOrAbsolute);
                    view.Resources["MediaVolume"] = 0.65d;
                    view.Resources["MediaBalance"] = -0.2d;
                    view.InitializeComponent();
                    view.InitializeComponent();
                    var clip = view.Clip;
                    var pageUri = new global::System.Uri(global::System.IO.Path.GetFullPath(
                        global::System.IO.Path.Combine(global::System.AppContext.BaseDirectory, "{{LogicalPage}}")));
                    var original = new global::System.Uri(source, global::System.UriKind.RelativeOrAbsolute);
                    var baseUri = ((global::System.Windows.Markup.IUriContext)clip).BaseUri;
                    if (baseUri != pageUri || clip.Source != original || clip.Source.OriginalString != source ||
                        clip.Volume != 0.75d || clip.Balance != -0.25d || !clip.IsMuted || !clip.ScrubbingEnabled ||
                        clip.LoadedBehavior != global::System.Windows.Controls.MediaState.Manual ||
                        clip.UnloadedBehavior != global::System.Windows.Controls.MediaState.Close || clip.SpeedRatio != 1.25d ||
                        clip.Stretch != global::System.Windows.Media.Stretch.UniformToFill ||
                        clip.StretchDirection != global::System.Windows.Controls.StretchDirection.UpOnly) return false;
                    var resolved = clip.Source.IsAbsoluteUri ? clip.Source : new global::System.Uri(baseUri!, clip.Source);
                    var expected = original.IsAbsoluteUri ? original : new global::System.Uri(pageUri, original);
                    if (resolved != expected) return false;
                    clip.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.MediaElement.MediaOpenedEvent));
                    clip.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.MediaElement.MediaEndedEvent));
                    clip.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.MediaElement.BufferingStartedEvent));
                    clip.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.MediaElement.BufferingEndedEvent));
                    if (view._routedEvents != 4 || !view._correctSender) return false;
                    global::System.EventHandler<global::System.Windows.ExceptionRoutedEventArgs> failed = view.HandleFailed;
                    global::System.EventHandler<global::System.Windows.MediaScriptCommandRoutedEventArgs> script = view.HandleScript;
                    clip.MediaFailed += failed;
                    clip.ScriptCommand += script;
                    clip.MediaFailed -= failed;
                    clip.ScriptCommand -= script;
                    var valid = VerifyTemplate(view, pageUri, original);
                    clip.Close();
                    return valid;
                }
            }
        }
        """;

    /// <summary>Compiles emitted source directly, using the existing SDK fixture approach without rebuilding projects.</summary>
    /// <param name="directory">The temporary output directory.</param>
    /// <param name="sources">The compiler output and its code-behind.</param>
    /// <returns>The compiled fixture assembly path.</returns>
    private static async Task<string> CompileGeneratedAsync(string directory, params string[] sources)
    {
        var assembly = Path.Combine(directory, "MediaContract.dll");
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };
        process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-target:library");
        process.StartInfo.ArgumentList.Add("-nullable:enable");
        process.StartInfo.ArgumentList.Add($"-out:{assembly}");
        foreach (var reference in PortableReferences())
        {
            process.StartInfo.ArgumentList.Add($"-reference:{reference}");
        }

        foreach (var source in sources)
        {
            process.StartInfo.ArgumentList.Add(source);
        }

        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
        int exitCode;
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            if (status.Signal is not null || status.Canceled)
            {
                throw new InvalidOperationException("The media fixture compiler did not exit normally.");
            }

            exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync(timeout.Token);
            exitCode = process.ExitCode;
#endif
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var diagnostics = await output + await error;
        await Assert.That(exitCode).IsEqualTo(0).Because($"Generated media C# must compile against real portable assemblies:{Environment.NewLine}{diagnostics}");
        await Assert.That(File.Exists(assembly)).IsTrue();
        return assembly;
    }

    /// <summary>Finds an installed Roslyn command-line compiler using the SDK test suite's runtime-relative convention.</summary>
    /// <returns>The compiler's absolute path.</returns>
    private static string FindCSharpCompiler()
    {
        var runtime = new DirectoryInfo(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
        var sdk = Path.Combine(runtime.Parent?.Parent?.Parent?.FullName ?? throw new InvalidOperationException("The .NET installation root is unavailable."), "sdk");
        string? selected = null;
        var selectedVersion = new Version();
        foreach (var directory in Directory.EnumerateDirectories(sdk))
        {
            var version = Version.Parse(Path.GetFileName(directory).Split('-')[0]);
            var compiler = Path.Combine(directory, "Roslyn", "bincore", "csc.dll");
            if (version <= selectedVersion || !File.Exists(compiler))
            {
                continue;
            }

            selected = compiler;
            selectedVersion = version;
        }

        return selected ?? throw new InvalidOperationException("An installed SDK C# compiler is required.");
    }

    /// <summary>References the running framework and built portable assemblies instead of the framework's WindowsBase facade.</summary>
    /// <returns>The actual compiler metadata references.</returns>
    private static string[] PortableReferences()
    {
        var runtime = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("Runtime compiler references are unavailable.");
        var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in runtime.Split(Path.PathSeparator))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        _ = references.Remove("WindowsBase.dll");
        var presentationOutput = Path.GetDirectoryName(typeof(System.Windows.Controls.UserControl).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var assembly in Directory.EnumerateFiles(presentationOutput, "*.dll"))
        {
            references[Path.GetFileName(assembly)] = assembly;
        }

        return [.. references.Values];
    }
}
