// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes named-page cases using the existing bounded generated-consumer compiler/process harness.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>Application-defined scalar properties receive their actual CLR types through the generated literal converter.</summary>
    /// <returns>The real generated compiler and process observations.</returns>
    [Test]
    public async Task GeneratedCustomControlLiteralsCompileAndExecute()
    {
        var markup = NamedPage("""
            <local:LiteralProbe x:Name="Probe" Accent="#336699" Caption="Ready" Retries="3"/>
            """);
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.Probe.Caption == "Ready" && view.Probe.Retries == 3
                && view.Probe.Accent is global::System.Windows.Media.SolidColorBrush brush
                && brush.Color.A == 255 && brush.Color.R == 51 && brush.Color.G == 102 && brush.Color.B == 153;
            """;
        await ExecuteNamedPageAsync(markup, verify);
    }

    /// <summary>A framework-content page root owns and uses the same explicit generated name scope as a visual root.</summary>
    /// <returns>The real generated compiler and process observations.</returns>
    [Test]
    public async Task GeneratedFrameworkContentElementRootRegistersNames()
    {
        const string markup = """
            <FlowDocument xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                          xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                          x:Class="ContentControlMarkupFixture.View" x:Name="Root">
              <Paragraph x:Name="NamedParagraph"><Run Text="Scoped"/></Paragraph>
            </FlowDocument>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return ReferenceEquals(view.Root, view)
                && ReferenceEquals(view.FindName("Root"), view)
                && ReferenceEquals(view.FindName("NamedParagraph"), view.NamedParagraph);
            """;
        await ExecuteNamedPageAsync(markup, verify, rootBase: "global::System.Windows.Documents.FlowDocument");
    }

    /// <summary>Page registration finds unmaterialized logical content and preserves the root's original alias after renaming.</summary>
    /// <returns>The actual generated-consumer assertions.</returns>
    [Test]
    public async Task GeneratedPageFindsItsLogicalContentBeforeLayoutAndKeepsRootAlias()
    {
        var markup = NamedPage("""
            <ContentControl x:Name="Host">
              <ContentControl.ContentTemplate><DataTemplate><Border/></DataTemplate></ContentControl.ContentTemplate>
              <TextBlock x:Name="Hidden" Text="unmaterialized"/>
            </ContentControl>
            """);
        const string verify = """
            var first = new View(); first.InitializeComponent(); first.InitializeComponent();
            var second = new View(); second.InitializeComponent();
            if (!ReferenceEquals(first.FindName("Hidden"), first.Hidden) || !ReferenceEquals(second.FindName("Hidden"), second.Hidden)) return false;
            if (ReferenceEquals(first.Hidden, second.Hidden) || !ReferenceEquals(first.Host.Content, first.Hidden)) return false;
            if (global::System.Windows.Media.VisualTreeHelper.GetParent(first.Hidden) is not null) return false;
            if (!ReferenceEquals(first.Hidden.Parent, first.Host) || first.Host.ContentTemplate is null) return false;
            first.Name = "RenamedPage";
            return ReferenceEquals(first.FindName("Root"), first) && ReferenceEquals(first.Root, first)
                && ReferenceEquals(second.FindName("Root"), second) && ReferenceEquals(second.Root, second);
            """;
        await ExecuteNamedPageAsync(markup, verify);
    }

    /// <summary>Literal Name fields and the root alias remain scoped after an unmaterialized object's runtime Name changes.</summary>
    /// <returns>The actual generated literal-name consumer.</returns>
    [Test]
    public async Task GeneratedLiteralNamesAreFieldsAndStablePageAliases()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         x:Class="ContentControlMarkupFixture.View" Name="Root">
              <ContentControl x:Name="Host">
                <ContentControl.ContentTemplate><DataTemplate><Border/></DataTemplate></ContentControl.ContentTemplate>
                <TextBlock Name="PlainName" Text="literal"/>
              </ContentControl>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (!ReferenceEquals(view.PlainName, view.FindName("PlainName")) || !ReferenceEquals(view.Root, view)) return false;
            if (global::System.Windows.Media.VisualTreeHelper.GetParent(view.PlainName) is not null) return false;
            view.PlainName.Name = "RenamedObject"; view.Name = "RenamedRoot";
            return ReferenceEquals(view.FindName("PlainName"), view.PlainName) && ReferenceEquals(view.FindName("Root"), view);
            """;
        await ExecuteNamedPageAsync(markup, verify);
    }

    /// <summary>An attached target resolves a later-declared unmaterialized source through the page registry before layout.</summary>
    /// <returns>The actual generated binding observation.</returns>
    [Test]
    public async Task GeneratedForwardElementNameBindingUsesLogicalSourceBeforeLayout()
    {
        var markup = NamedPage("""
            <StackPanel>
              <TextBlock x:Name="Target" Text="{Binding Text, ElementName=Source}"/>
              <ContentControl x:Name="Host">
                <ContentControl.ContentTemplate><DataTemplate><Border/></DataTemplate></ContentControl.ContentTemplate>
                <TextBlock x:Name="Source" Text="before"/>
              </ContentControl>
            </StackPanel>
            """);
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (global::System.Windows.Media.VisualTreeHelper.GetParent(view.Target) is null) return false;
            if (global::System.Windows.Media.VisualTreeHelper.GetParent(view.Source) is not null) return false;
            if (!ReferenceEquals(view.FindName("Source"), view.Source) || view.Target.Text != "before") return false;
            view.Source.Text = "after";
            return view.Target.Text == "after";
            """;
        await ExecuteNamedPageAsync(markup, verify);
    }

    /// <summary>Names in separate template instances remain distinct and never receive generated page fields.</summary>
    /// <returns>The real template-child observations, without a post-template page FindName assertion.</returns>
    [Test]
    public async Task GeneratedTemplateNamesRemainOwnedByTheirActualInstances()
    {
        var markup = NamedPage("""
            <UserControl.Resources>
              <ControlTemplate x:Key="Card" TargetType="Button"><Border x:Name="TemplatePart"/></ControlTemplate>
            </UserControl.Resources>
            <StackPanel>
              <local:TemplateProbe x:Name="First" Template="{StaticResource Card}"/>
              <local:TemplateProbe x:Name="Second" Template="{StaticResource Card}"/>
            </StackPanel>
            """);
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (view.FindName("TemplatePart") is not null) return false;
            view.First.ApplyTemplate(); view.Second.ApplyTemplate();
            var first = view.First.ReadPart("TemplatePart");
            var second = view.Second.ReadPart("TemplatePart");
            return first is not null && second is not null && !ReferenceEquals(first, second)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(first), view.First)
                && ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetParent(second), view.Second);
            """;
        await ExecuteNamedPageAsync(markup, verify);
    }

    /// <summary>A custom CLR framework root compiles and registers a root alias without a static namespace whitelist.</summary>
    /// <returns>The real generated custom-root observation.</returns>
    [Test]
    public async Task GeneratedCustomFrameworkRootRegistersItsActualRootAlias()
    {
        const string markup = """
            <local:CustomRoot xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                              xmlns:local="clr-namespace:ContentControlMarkupFixture"
                              x:Class="ContentControlMarkupFixture.View" x:Name="rpfPageNameScope"/>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            view.Name = "changed";
            return ReferenceEquals(view.rpfPageNameScope, view) && ReferenceEquals(view.FindName("rpfPageNameScope"), view);
            """;
        await ExecuteNamedPageAsync(markup, verify, rootBase: "CustomRoot");
    }

    /// <summary>Creates a complete ordinary page rather than changing the compiler's input root.</summary>
    /// <param name="content">The real resource/content declarations.</param>
    /// <returns>The complete independent page.</returns>
    private static string NamedPage(string content) =>
        "<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:local=\"clr-namespace:ContentControlMarkupFixture\" " +
        $"x:Class=\"ContentControlMarkupFixture.View\" x:Name=\"Root\">{content}</UserControl>";

    /// <summary>Owns a complete named-root source fixture while reusing the existing finite compiler/process helpers.</summary>
    /// <param name="markup">The complete ordinary source page.</param>
    /// <param name="verify">The actual consumer observation body.</param>
    /// <param name="rootBase">An optional replacement for the fixture's ordinary UserControl base.</param>
    /// <returns>The asynchronous compiler and real-process assertion.</returns>
    private static async Task ExecuteNamedPageAsync(string markup, string verify, string? rootBase = null)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "GeneratedPageNameRuntime", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            var result = await BuildNamedPageAsync(directory, markup, verify, rootBase);
            await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.Diagnostics);
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception cleanup) when (failure is not null)
        {
            throw new AggregateException("The original namescope fixture and directory cleanup both failed.", failure.SourceException, cleanup);
        }

        failure?.Throw();
    }

    /// <summary>Compiles a complete root with actual product references, then executes its independently stated checks.</summary>
    /// <param name="directory">The owned external directory.</param>
    /// <param name="markup">The complete original page.</param>
    /// <param name="verify">The independent consumer checks.</param>
    /// <param name="rootBase">An optional replacement for the fixture's ordinary UserControl base.</param>
    /// <returns>The actual compiler or runtime result.</returns>
    private static async Task<FixtureResult> BuildNamedPageAsync(string directory, string markup, string verify, string? rootBase)
    {
        await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), markup);
        var generated = Path.Combine(directory, "generated");
        Compiler.Compile(directory, generated);
        var sourceText = FixtureSource(verify) + """

            public class CustomRoot : global::System.Windows.FrameworkElement { }
            public sealed class PageResult { }
            public sealed class TemplateProbe : global::System.Windows.Controls.Button
            {
                public global::System.Windows.DependencyObject? ReadPart(string name) => GetTemplateChild(name);
            }
            public sealed class LiteralProbe : global::System.Windows.Controls.UserControl
            {
                public global::System.Windows.Media.Brush Accent { get; set; } = global::System.Windows.Media.Brushes.Transparent;
                public string Caption { get; set; } = string.Empty;
                public int Retries { get; set; }
            }
            """;
        if (rootBase is not null)
        {
            sourceText = sourceText.Replace(
                "public partial class View : global::System.Windows.Controls.UserControl",
                $"public partial class View : {rootBase}",
                StringComparison.Ordinal);
        }

        var source = Path.Combine(directory, "View.cs");
        await File.WriteAllTextAsync(source, sourceText);
        var output = Path.Combine(directory, "GeneratedPageNameFixture.dll");
        string[] sources = [.. Directory.EnumerateFiles(generated, "*.g.cs"), source];
        using var compiler = CreateCompilerProcess(output, strict: true, sources);
        var compiled = await RunFixtureProcessAsync(compiler);
        if (compiled.ExitCode != 0)
        {
            return compiled;
        }

        var tests = typeof(ContentControlMarkupExecutionTests).Assembly.Location;
        File.Copy(Path.ChangeExtension(tests, ".runtimeconfig.json"), Path.ChangeExtension(output, ".runtimeconfig.json"));
        File.Copy(Path.ChangeExtension(tests, ".deps.json"), Path.ChangeExtension(output, ".deps.json"));
        CopyNativeRuntimeAssets(directory);
        using var process = new Process { StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true } };
        process.StartInfo.ArgumentList.Add(output);
        return await RunFixtureProcessAsync(process);
    }
}
