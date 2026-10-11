// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks actual generated registration boundaries without depending on runtime visual fallback.</summary>
public sealed class GeneratedPageNameScopeTests
{
    /// <summary>The canonical namespace used by the independent source fixtures.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Ordinary page names become registered immediately after assignment, before their initialization completes.</summary>
    /// <returns>The captured generated-code assertions.</returns>
    [Test]
    public async Task OrdinaryPageRegistersActualNamedObjectBeforeEndInit()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View">
              <ContentControl x:Name="Host">
                <ContentControl.ContentTemplate><DataTemplate><Border/></DataTemplate></ContentControl.ContentTemplate>
                <TextBlock x:Name="Hidden" Text="ready"/>
              </ContentControl>
            </UserControl>
            """;
        var sources = await GenerateAsync(markup);
        var source = OnlySource(sources);
        var assignment = source.IndexOf("this.Hidden =", StringComparison.Ordinal);
        var registration = source.IndexOf("RegisterName(\"Hidden\",", StringComparison.Ordinal);
        var completion = source.IndexOf("?.EndInit();", Math.Max(assignment, 0), StringComparison.Ordinal);
        await Assert.That(assignment >= 0 && registration > assignment && completion > registration).IsTrue();
    }

    /// <summary>A generated page owns an explicit scope so parent pages do not enter a nested UserControl's names.</summary>
    /// <returns>The captured generated-code assertions.</returns>
    [Test]
    public async Task OrdinaryPageCreatesAnExplicitScopeBeforeRegisteringNames()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View">
              <Border x:Name="PrivatePart"/>
            </UserControl>
            """;
        var source = OnlySource(await GenerateAsync(markup));
        var ownership = source.IndexOf("var rpfPageNameScopeOwner = (object)this as global::System.Windows.DependencyObject", StringComparison.Ordinal);
        var scope = source.IndexOf("NameScope.SetNameScope(rpfPageNameScopeOwner, rpfPageNameScope)", StringComparison.Ordinal);
        var registration = source.IndexOf("RegisterName(\"PrivatePart\",", StringComparison.Ordinal);
        await Assert.That(ownership >= 0 && scope > ownership && registration > scope).IsTrue();
    }

    /// <summary>A literal Name declaration emits the same ordinary field and page registration as a markup-language name.</summary>
    /// <returns>The actual generated-source assertions.</returns>
    [Test]
    public async Task LiteralNameEmitsItsActualFieldAndImmediateRegistration()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View" Name="Root">
              <Border Name="PlainName"/>
            </UserControl>
            """;
        var source = OnlySource(await GenerateAsync(markup));
        await Assert.That(source).Contains(" PlainName = null!;");
        await Assert.That(source).Contains("this.PlainName =");
        await Assert.That(source).Contains("RegisterName(\"PlainName\",");
        await Assert.That(source).Contains("RegisterName(\"Root\",");
    }

    /// <summary>The markup compiler rejects the three naming forms independently confirmed by a genuine page build.</summary>
    /// <param name="attributes">The exact source attributes.</param>
    /// <returns>The source-located own-compiler diagnostics.</returns>
    [Test]
    [Arguments(" Name=\"\"")]
    [Arguments(" Name=\"{Binding Label}\"")]
    [Arguments(" x:Name=\"First\" Name=\"Second\"")]
    public async Task InvalidMarkupNamesProduceSourceLocatedErrors(string attributes)
    {
        var markup = $"<UserControl xmlns=\"{Presentation}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Names.View\">\n" +
            $"  <Border{attributes}/>\n</UserControl>";
        InvalidDataException? failure = null;
        try
        {
            _ = await GenerateAsync(markup);
        }
        catch (InvalidDataException exception)
        {
            failure = exception;
        }

        var message = failure?.Message ?? string.Empty;
        await Assert.That(failure).IsNotNull();
        await Assert.That(message).Contains("View.xaml(2,");
        await Assert.That(message).Contains("error RPF1001:");
    }

    /// <summary>Template locals retain their Name assignment without becoming page fields or page registrations.</summary>
    /// <returns>The generated-source assertions.</returns>
    [Test]
    public async Task TemplateNamesDoNotBecomePageFieldsOrRegistrations()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View">
              <UserControl.Resources>
                <ControlTemplate x:Key="Card" TargetType="Button"><Border x:Name="TemplatePart"/></ControlTemplate>
              </UserControl.Resources>
              <Button x:Name="Target" Template="{StaticResource Card}"/>
            </UserControl>
            """;
        var source = OnlySource(await GenerateAsync(markup));
        await Assert.That(source).Contains(".Name = \"TemplatePart\";");
        await Assert.That(source).DoesNotContain(" TemplatePart = null!;");
        await Assert.That(source).DoesNotContain("this.TemplatePart =");
        await Assert.That(source).DoesNotContain("RegisterName(\"TemplatePart\",");
        await Assert.That(source).Contains("RegisterName(\"Target\",");
    }

    /// <summary>Ordinary detached resource objects do not enter the page registry.</summary>
    /// <returns>The generated-source assertions.</returns>
    [Test]
    public async Task OrdinaryResourceNamesDoNotReceivePageRegistration()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View">
              <UserControl.Resources><Border x:Key="Detached" x:Name="ResourceLeaf"/></UserControl.Resources>
              <Border x:Name="VisualLeaf"/>
            </UserControl>
            """;
        var source = OnlySource(await GenerateAsync(markup));
        await Assert.That(source).DoesNotContain("RegisterName(\"ResourceLeaf\",");
        await Assert.That(source).Contains("RegisterName(\"VisualLeaf\",");
        await Assert.That(source).Contains("[\"Detached\"]");
    }

    /// <summary>Application and dictionary roots do not receive FrameworkElement page registration calls.</summary>
    /// <param name="root">The actual non-framework root kind.</param>
    /// <param name="classAttribute">The optional real generated class declaration.</param>
    /// <returns>The actual generated-source assertions.</returns>
    [Test]
    [Arguments("Application", " x:Class=\"Names.App\"")]
    [Arguments("ResourceDictionary", " x:Class=\"Names.Dictionary\"")]
    [Arguments("ResourceDictionary", "")]
    public async Task NonFrameworkRootsDoNotEmitPageRegistryCalls(string root, string classAttribute)
    {
        var content = root == "Application"
            ? "<Application.Resources><Border x:Key=\"Detached\" x:Name=\"ResourceLeaf\"/></Application.Resources>"
            : "<Border x:Key=\"Detached\" x:Name=\"ResourceLeaf\"/>";
        var markup = $"<{root} xmlns=\"{Presentation}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"{classAttribute}>{content}</{root}>";
        var sources = await GenerateAsync(markup);
        var combined = string.Join(Environment.NewLine, sources);
        await Assert.That(combined).DoesNotContain("RegisterName(");
        if (root != "ResourceDictionary")
        {
            return;
        }

        var registry = OnlyRegistrySource(sources);
        await Assert.That(registry).DoesNotContain("this.ResourceLeaf");
    }

    /// <summary>Mixed ordinary and scene names are each registered once through their actual object routes.</summary>
    /// <returns>The actual generated registration counts.</returns>
    [Test]
    public async Task MixedOrdinaryAndSceneNamesAreRegisteredExactlyOnce()
    {
        const string markup = """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="Names.View">
              <StackPanel>
                <Border x:Name="Ordinary"/>
                <Viewport3D><Viewport3D.Camera><PerspectiveCamera x:Name="Camera"/></Viewport3D.Camera></Viewport3D>
              </StackPanel>
            </UserControl>
            """;
        var source = OnlySource(await GenerateAsync(markup));
        var ordinary = source.Split("RegisterName(\"Ordinary\",").Length - 1;
        var camera = source.Split("RegisterName(\"Camera\",").Length - 1;
        await Assert.That(ordinary).IsEqualTo(1);
        await Assert.That(camera).IsEqualTo(1);
        await Assert.That(source).DoesNotContain(".Name = \"Camera\";");
    }

    /// <summary>Retains the exact single-generated-file precondition without a LINQ enumerator.</summary>
    /// <param name="sources">All actual generated files.</param>
    /// <returns>The only file, rejecting both absent and additional outputs.</returns>
    private static string OnlySource(string[] sources) => sources.Length == 1
        ? sources[0]
        : throw new InvalidOperationException("The page fixture must generate exactly one source file.");

    /// <summary>Selects exactly one actual static registry without ignoring missing or duplicate matches.</summary>
    /// <param name="sources">The actual sources in their original order.</param>
    /// <returns>The sole static resource factory source.</returns>
    private static string OnlyRegistrySource(string[] sources)
    {
        string? selected = null;
        foreach (var source in sources)
        {
            if (!source.Contains("private static global::System.Windows.ResourceDictionary Create", StringComparison.Ordinal))
            {
                continue;
            }

            if (selected is not null)
            {
                throw new InvalidOperationException("The fixture generated multiple static registries.");
            }

            selected = source;
        }

        return selected ?? throw new InvalidOperationException("The fixture generated no static registry.");
    }

    /// <summary>Generates real source with the actual compiler, keeping each input directory independent.</summary>
    /// <param name="markup">The complete independent page declaration.</param>
    /// <returns>Every generated C# file, including static resource factories.</returns>
    private static async Task<string[]> GenerateAsync(string markup)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "GeneratedPageNames", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), markup);
            var output = Path.Combine(directory, "generated");
            Compiler.Compile(directory, output);
            var paths = Directory.GetFiles(output, "*.g.cs");
            Array.Sort(paths, StringComparer.Ordinal);
            var sources = new string[paths.Length];
            for (var index = 0; index < paths.Length; index++)
            {
                sources[index] = await File.ReadAllTextAsync(paths[index]);
            }

            return sources;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
