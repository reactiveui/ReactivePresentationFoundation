// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes named-page cases using the existing bounded generated-consumer compiler/process harness.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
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
        await ExecuteNamedPageAsync(markup, verify, customRoot: true);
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
    /// <param name="customRoot">Whether the source class derives from the separately declared CLR framework root.</param>
    /// <returns>The asynchronous compiler and real-process assertion.</returns>
    private static async Task ExecuteNamedPageAsync(string markup, string verify, bool customRoot = false)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "GeneratedPageNameRuntime", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            var result = await BuildNamedPageAsync(directory, markup, verify, customRoot);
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
    /// <param name="customRoot">Whether to use the separately declared custom root base.</param>
    /// <returns>The actual compiler or runtime result.</returns>
    private static async Task<FixtureResult> BuildNamedPageAsync(string directory, string markup, string verify, bool customRoot)
    {
        await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), markup);
        var generated = Path.Combine(directory, "generated");
        Compiler.Compile(directory, generated);
        var sourceText = FixtureSource(verify) + """

            public class CustomRoot : global::System.Windows.FrameworkElement { }
            public sealed class TemplateProbe : global::System.Windows.Controls.Button
            {
                public global::System.Windows.DependencyObject? ReadPart(string name) => GetTemplateChild(name);
            }
            """;
        if (customRoot)
        {
            sourceText = sourceText.Replace(
                "public partial class View : global::System.Windows.Controls.UserControl",
                "public partial class View : CustomRoot",
                StringComparison.Ordinal);
        }

        var source = Path.Combine(directory, "View.cs");
        await File.WriteAllTextAsync(source, sourceText);
        var output = Path.Combine(directory, "GeneratedPageNameFixture.dll");
        using var compiler = CreateCompilerProcess(output, strict: true, Path.Combine(generated, "ContentControlMarkupFixture.View.g.cs"), source);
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
