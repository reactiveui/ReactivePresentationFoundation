// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Windows;

namespace RPF.Sdk.Tests;

/// <summary>Compiles emitted progress markup and executes actual portable public property contracts.</summary>
[NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
public sealed class ProgressBarCompilerExecutionTests
{
    /// <summary>The bounded actual emitted-source compiler deadline.</summary>
    private const int CompilerTimeoutSeconds = 60;

    /// <summary>The genuine portable XAML presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Executes both literal Boolean values against actual generated public ProgressBar objects.</summary>
    /// <param name="enabled">The actual expected generated feedback mode.</param>
    /// <returns>The actual compiled consumer assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiteralModesExecuteActualGeneratedProgress(bool enabled)
    {
        var markup = $$"""
            <UserControl Width="100">
              <ProgressBar x:Name="Track" IsIndeterminate="{{enabled}}" Value="75" />
            </UserControl>
            """;
        var verify = $$"""
            var view = new View();
            view.InitializeComponent();
            if (view.Track.IsIndeterminate != {{(enabled ? "true" : "false")}}) return false;
            if (view.Track.Value != 75 || view.Track.IsLoaded) return false;
            return ReferenceEquals(view.Track.ReadLocalValue(global::System.Windows.Controls.ProgressBar.IsIndeterminateProperty),
                global::System.Windows.DependencyProperty.UnsetValue) == false;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Uses existing Binding grammar and actual inherited DataContext source replacement.</summary>
    /// <returns>The actual compiled consumer assertions.</returns>
    [Test]
    public async Task BindingModeExecutesActualBooleanSources()
    {
        const string markup = """
            <UserControl Width="100">
              <ProgressBar x:Name="Track" IsIndeterminate="{Binding Busy}" Value="75" />
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new FeedbackSource { Busy = true };
            if (!view.Track.IsIndeterminate || view.Track.Value != 75) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            return !view.Track.IsIndeterminate && view.Track.Value == 75 && !view.Track.IsLoaded;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Executes actual Style.Setter, template Boolean literal and TemplateBinding through existing compiler paths.</summary>
    /// <returns>The actual generated template instance and property assertions.</returns>
    [Test]
    public async Task SetterAndTemplateModesExecuteActualProgressInstances()
    {
        const string markup = """
            <UserControl Width="100">
              <UserControl.Resources>
                <Style x:Key="BusyStyle" TargetType="ProgressBar"><Setter Property="IsIndeterminate" Value="True" /></Style>
              </UserControl.Resources>
              <StackPanel>
                <ProgressBar x:Name="Styled" Style="{StaticResource BusyStyle}" Value="75" />
                <ProgressBar x:Name="Templated" IsIndeterminate="True" Value="75">
                  <ProgressBar.Template><ControlTemplate TargetType="ProgressBar">
                    <StackPanel>
                      <ProgressBar x:Name="Literal" IsIndeterminate="False" />
                      <ProgressBar x:Name="Bound" IsIndeterminate="{TemplateBinding IsIndeterminate}" />
                    </StackPanel>
                  </ControlTemplate></ProgressBar.Template>
                </ProgressBar>
              </StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            if (!view.Styled.IsIndeterminate || !view.Templated.IsIndeterminate) return false;
            if (!view.Templated.ApplyTemplate() || view.Templated.Template is null) return false;
            var literal = view.Templated.Template.FindName("Literal", view.Templated) as global::System.Windows.Controls.ProgressBar;
            var bound = view.Templated.Template.FindName("Bound", view.Templated) as global::System.Windows.Controls.ProgressBar;
            if (literal is null || bound is null || literal.IsIndeterminate || !bound.IsIndeterminate) return false;
            view.Templated.IsIndeterminate = false;
            return !bound.IsIndeterminate && view.Styled.IsIndeterminate && view.Styled.Value == 75 && !view.Styled.IsLoaded;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Compiles actual generated markup and executes a genuine code-behind observation.</summary>
    /// <param name="markup">The supported view body.</param>
    /// <param name="verify">The independently stated runtime checks.</param>
    /// <returns>Whether all real observations passed.</returns>
    private static async Task<bool> ExecuteAsync(string markup, string verify)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "ProgressFeedback", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declaration = $"<UserControl xmlns=\"{PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" ";
            var root = XElement.Parse(markup.Replace("<UserControl ", declaration, StringComparison.Ordinal));
            root.Add(new XAttribute(XName.Get(nameof(TypeAttributes.Class), "http://schemas.microsoft.com/winfx/2006/xaml"), "ProgressFeedbackFixture.View"));
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), root.ToString());
            var generated = Path.Combine(directory, "generated");
            RPF.Xaml.Compiler.Compiler.Compile(directory, generated);
            var codeBehind = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(codeBehind, FixtureSource(verify));
            var output = await CompileAsync(directory, Path.Combine(generated, "ProgressFeedbackFixture.View.g.cs"), codeBehind);
            var context = new AssemblyLoadContext($"ProgressFeedback-{Guid.NewGuid():N}", isCollectible: true);
            context.Resolving += static (_, name) => FindLoadedAssembly(name);
            try
            {
                var assembly = context.LoadFromAssemblyPath(output);
                var method = assembly.GetType("ProgressFeedbackFixture.View", throwOnError: true)!.GetMethod("Verify", BindingFlags.Public | BindingFlags.Static)!;
                return (bool)method.Invoke(null, null)!;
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

    /// <summary>Returns the first actual loaded matching assembly using the original name comparison and traversal order.</summary>
    /// <param name="name">The genuine resolution request.</param>
    /// <returns>The original first matching assembly or null.</returns>
    private static Assembly? FindLoadedAssembly(AssemblyName name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name == name.Name)
            {
                return assembly;
            }
        }

        return null;
    }

    /// <summary>Supplies real public-property observations and ordinary Boolean binding sources.</summary>
    /// <param name="verify">The genuine generated consumer observation body.</param>
    /// <returns>The independent code-behind compiled against actual portable assemblies.</returns>
    private static string FixtureSource(string verify) => $$"""
        #nullable enable
        using System;
        namespace ProgressFeedbackFixture;
        public partial class View : global::System.Windows.Controls.UserControl
        {
            public static bool Verify()
            {
                {{verify}}
            }
            private sealed class FeedbackSource
            {
                public bool Busy { get; set; }
            }
        }
        """;

    /// <summary>Compiles emitted C# with current genuine portable outputs without rebuilding product projects.</summary>
    /// <param name="directory">The isolated fixture directory.</param>
    /// <param name="sources">The actual emitted and code-behind source paths.</param>
    /// <returns>The compiled consumer assembly path.</returns>
    private static async Task<string> CompileAsync(string directory, params string[] sources)
    {
        var output = Path.Combine(directory, "ProgressFeedbackContract.dll");
        using var process = new Process
        {
            StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true },
        };
        process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-target:library");
        process.StartInfo.ArgumentList.Add("-nullable:enable");
        process.StartInfo.ArgumentList.Add($"-out:{output}");
        foreach (var reference in PortableReferences())
        {
            process.StartInfo.ArgumentList.Add($"-reference:{reference}");
        }

        foreach (var source in sources)
        {
            process.StartInfo.ArgumentList.Add(source);
        }

        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
        int exitCode;
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(deadline.Token);
            if (status.Signal is not null || status.Canceled)
            {
                throw new InvalidOperationException("The initialization fixture compiler did not exit normally.");
            }

            exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync(deadline.Token);
            exitCode = process.ExitCode;
#endif
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var diagnostics = await stdout + await stderr;
        await Assert.That(exitCode).IsEqualTo(0).Because($"Progress feedback C# must compile against real portable assemblies:{Environment.NewLine}{diagnostics}");
        await Assert.That(File.Exists(output)).IsTrue();
        return output;
    }

    /// <summary>Finds the installed Roslyn compiler using the existing SDK fixture convention.</summary>
    /// <returns>The absolute compiler path.</returns>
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
            if (version > selectedVersion && File.Exists(compiler))
            {
                selected = compiler;
                selectedVersion = version;
            }
        }

        return selected ?? throw new InvalidOperationException("An installed SDK C# compiler is required.");
    }

    /// <summary>Collects framework and independently authored presentation assembly references.</summary>
    /// <returns>The actual current reference paths.</returns>
    private static Dictionary<string, string>.ValueCollection PortableReferences()
    {
        var trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?.Split(Path.PathSeparator)
            ?? throw new InvalidOperationException("Trusted platform assemblies are unavailable.");
        var references = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in trusted)
        {
            references[Path.GetFileName(path)] = path;
        }

        _ = references.Remove("WindowsBase.dll");
        var output = Path.GetDirectoryName(typeof(FrameworkElement).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation output directory is unavailable.");
        foreach (var path in Directory.EnumerateFiles(output, "*.dll"))
        {
            references[Path.GetFileName(path)] = path;
        }

        return references.Values;
    }
}
