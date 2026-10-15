// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Compiles complete non-framework roots without assigning them a page namescope contract.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>Actual generated dictionary source remains compilable with named detached resource objects.</summary>
    /// <param name="root">The real root declaration.</param>
    /// <param name="withClass">Whether the source declares an instance partial class.</param>
    /// <returns>The real strict compiler outcome.</returns>
    [Test]
    [Arguments("ResourceDictionary", true)]
    [Arguments("ResourceDictionary", false)]
    public async Task GeneratedNonFrameworkNamedResourcesCompileWithoutPageRegistration(string root, bool withClass)
    {
        var classAttribute = withClass ? " x:Class=\"ContentControlMarkupFixture.View\"" : string.Empty;
        const string declaration = "<Border x:Key=\"Detached\" x:Name=\"ResourceLeaf\"/>";
        var markup = $"<{root} xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
            $"xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"{classAttribute}>{declaration}</{root}>";
        var codeBehind = withClass ? $"namespace ContentControlMarkupFixture; public partial class View : global::System.Windows.{root} {{ }}" : string.Empty;
        await CompileNamescopeLibraryAsync(markup, codeBehind);
    }

    /// <summary>A CLR root with its own real Name property remains compile-safe when it supplies no framework namescope API.</summary>
    /// <returns>The actual strict compile result.</returns>
    [Test]
    public async Task GeneratedNonFrameworkClrRootNeedsNoRegisterNameMember()
    {
        const string markup = """
            <local:PlainRoot xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:local="clr-namespace:ContentControlMarkupFixture"
                             x:Class="ContentControlMarkupFixture.View" x:Name="Root"/>
            """;
        const string source = """
            #nullable enable
            namespace ContentControlMarkupFixture;
            public class PlainRoot { public string Name { get; set; } = string.Empty; }
            public partial class View : PlainRoot { }
            """;
        await CompileNamescopeLibraryAsync(markup, source);
    }

    /// <summary>Compiles every actual generated registry and class source against current product references.</summary>
    /// <param name="markup">The unchanged complete input.</param>
    /// <param name="codeBehind">The actual ordinary application class, if any.</param>
    /// <returns>The bounded strict compiler assertion without target execution.</returns>
    private static async Task CompileNamescopeLibraryAsync(string markup, string codeBehind)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "PageNameCompile", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), markup);
            var generated = Path.Combine(directory, "generated");
            Compiler.Compile(directory, generated);
            var source = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(source, codeBehind);
            var sources = new List<string>(Directory.GetFiles(generated, "*.g.cs")) { source };
            var output = Path.Combine(directory, "NamedRootFixture.dll");
            using var process = CreateCompilerProcess(output, strict: true, [.. sources]);
            var targetIndex = process.StartInfo.ArgumentList.IndexOf("-target:exe");
            process.StartInfo.ArgumentList[targetIndex] = "-target:library";
            var result = await RunFixtureProcessAsync(process);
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
            throw new AggregateException("The original non-framework compile and directory cleanup both failed.", failure.SourceException, cleanup);
        }

        failure?.Throw();
    }
}
