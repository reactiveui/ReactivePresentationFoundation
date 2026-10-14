// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Loader;
using System.Windows;

namespace RPF.Sdk.Tests;

/// <summary>Executes compiled initialization markup against genuine portable element contracts.</summary>
[NotInParallel]
public sealed class FrameworkInitializationCompilerTests
{
    /// <summary>The bounded emitted-source compiler deadline.</summary>
    private const int CompilerTimeoutSeconds = 60;

    /// <summary>The portable presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Checks child-before-parent completion, ordinary event signatures and fresh template instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializedMarkupCompletesActualObjectsAndEachTemplateInstance()
    {
        const string markup = """
            <UserControl Initialized="OnReady">
              <UserControl.Resources>
                <DataTemplate x:Key="Row">
                  <TextBlock Name="row" Text="template-ready" Initialized="OnReady" />
                </DataTemplate>
              </UserControl.Resources>
              <StackPanel x:Name="Panel" Initialized="OnReady">
                <TextBlock x:Name="Leaf" Text="leaf-ready" Initialized="OnReady" />
              </StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.InitializeComponent();
            if (!view.IsInitialized || !view.Panel.IsInitialized || !view.Leaf.IsInitialized || !view._coherent) return false;
            if (!view._events.SequenceEqual(new[] { "Leaf", "Panel", "root" })) return false;
            if (view.Leaf.Text != "leaf-ready" || !ReferenceEquals(view.FindName("Leaf"), view.Leaf)) return false;
            if (!((global::System.Windows.Markup.IQueryAmbient)view).IsAmbientPropertyAvailable("Resources")) return false;
            var template = (global::System.Windows.DataTemplate)view.Resources["Row"];
            var first = (global::System.Windows.Controls.TextBlock)template.LoadContent();
            var second = (global::System.Windows.Controls.TextBlock)template.LoadContent();
            if (ReferenceEquals(first, second) || !first.IsInitialized || !second.IsInitialized) return false;
            if (first.Text != "template-ready" || second.Text != "template-ready" || !view._coherent) return false;
            return view._events.SequenceEqual(new[] { "Leaf", "Panel", "root", "row", "row" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Initializes actual MediaElement and Viewport3D subclasses through the same inherited contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializedMarkupUsesRealMediaAndViewportFrameworkAncestors()
    {
        const string markup = """
            <UserControl Initialized="OnReady">
              <Grid x:Name="Panel" Initialized="OnReady">
                <MediaElement x:Name="Media" Initialized="OnReady" LoadedBehavior="Manual" />
                <Viewport3D x:Name="Viewport" Initialized="OnReady" />
              </Grid>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.InitializeComponent();
            if (!view.IsInitialized || !view.Media.IsInitialized || !view.Viewport.IsInitialized || !view._coherent) return false;
            if (!view._events.SequenceEqual(new[] { "Media", "Viewport", "Panel", "root" })) return false;
            if (view.Media is not global::System.ComponentModel.ISupportInitialize ||
                view.Viewport is not global::System.Windows.IFrameworkInputElement) return false;
            global::System.Windows.IFrameworkInputElement named = view.Media;
            if (named.Name != "Media" || !ReferenceEquals(view.FindName(named.Name), view.Media)) return false;
            return view.Media.Source is null && view.Viewport.Children.Count == 0;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Preserves named fields when valid XAML names equal independently generated initialization local identifiers.</summary>
    /// <returns>The asynchronous actual generated-code assertions.</returns>
    [Test]
    public async Task InitializationLocalNamesDoNotShadowActualNamedFields()
    {
        const string markup = """
            <UserControl x:Name="rpfInitialization0" Initialized="OnReady">
              <TextBlock x:Name="rpfInitialization1" Text="named-ready" Initialized="OnReady" />
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            if (!ReferenceEquals(view.rpfInitialization0, view) || view.rpfInitialization1 is null) return false;
            if (!view.rpfInitialization1.IsInitialized || view.rpfInitialization1.Text != "named-ready") return false;
            if (!ReferenceEquals(view.FindName("rpfInitialization1"), view.rpfInitialization1) || !view._coherent) return false;
            return view._events.SequenceEqual(new[] { "rpfInitialization1", "rpfInitialization0" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Compiles actual generated markup and executes a genuine code-behind observation.</summary>
    /// <param name="markup">The supported view body.</param>
    /// <param name="verify">The independently stated runtime checks.</param>
    /// <returns>Whether all real observations passed.</returns>
    private static async Task<bool> ExecuteAsync(string markup, string verify)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "Initialization", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declaration = $"<UserControl xmlns=\"{PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" ";
            var root = XElement.Parse(markup.Replace("<UserControl ", declaration, StringComparison.Ordinal));
            root.Add(new XAttribute(XName.Get(nameof(TypeAttributes.Class), "http://schemas.microsoft.com/winfx/2006/xaml"), "InitializationFixture.View"));
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), root.ToString());
            var generated = Path.Combine(directory, "generated");
            RPF.Xaml.Compiler.Compiler.Compile(directory, generated);
            var codeBehind = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(codeBehind, FixtureSource(verify));
            var output = await CompileAsync(directory, Path.Combine(generated, "InitializationFixture.View.g.cs"), codeBehind);
            var context = new AssemblyLoadContext($"Initialization-{Guid.NewGuid():N}", isCollectible: true);
            context.Resolving += static (_, name) => FindLoadedAssembly(name);
            try
            {
                var assembly = context.LoadFromAssemblyPath(output);
                var method = assembly.GetType("InitializationFixture.View", throwOnError: true)!.GetMethod("Verify", BindingFlags.Public | BindingFlags.Static)!;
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

    /// <summary>Supplies exact CLR EventHandler code-behind with no synthetic initialization events.</summary>
    /// <param name="verify">The runtime observation body.</param>
    /// <returns>The generated consumer's independent code-behind.</returns>
    private static string FixtureSource(string verify) => $$"""
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;
        namespace InitializationFixture;
        public partial class View : global::System.Windows.Controls.UserControl
        {
            private readonly List<string> _events = new();
            private bool _coherent = true;
            private void OnReady(object sender, EventArgs e)
            {
                var element = (global::System.Windows.FrameworkElement)sender;
                _coherent &= element.IsInitialized && ReferenceEquals(e, EventArgs.Empty);
                _events.Add(element.Name.Length == 0 ? "root" : element.Name);
                InitializeComponent();
            }
            public static bool Verify()
            {
                {{verify}}
            }
        }
        """;

    /// <summary>Compiles emitted C# with current genuine portable outputs without rebuilding product projects.</summary>
    /// <param name="directory">The isolated fixture directory.</param>
    /// <param name="sources">The actual emitted and code-behind source paths.</param>
    /// <returns>The compiled consumer assembly path.</returns>
    private static async Task<string> CompileAsync(string directory, params string[] sources)
    {
        var output = Path.Combine(directory, "InitializationContract.dll");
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
        await Assert.That(exitCode).IsEqualTo(0).Because($"Initialization C# must compile against real portable assemblies:{Environment.NewLine}{diagnostics}");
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
