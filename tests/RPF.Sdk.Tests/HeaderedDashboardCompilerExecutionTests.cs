// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.Sdk.Tests;

/// <summary>Compiles a real UserControl dashboard and executes its independent header, item and owner contracts.</summary>
[NotInParallel(GeneratedFixtureConcurrency.CompilerProcess)]
public sealed class HeaderedDashboardCompilerExecutionTests
{
    /// <summary>The independently bounded emitted C# compiler deadline.</summary>
    private const int CompilerTimeoutSeconds = 60;

    /// <summary>The public portable XAML namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The independently authored dashboard markup compiled and executed by the fixture.</summary>
    private const string DashboardMarkup = """
            <UserControl Width="500">
              <UserControl.Resources>
                <DataTemplate x:Key="SelectedHeader"><TextBlock Text="{Binding Name}" FontSize="22" /></DataTemplate>
                <DataTemplate x:Key="SensorRow"><TextBlock Text="{Binding Name}" FontSize="16" /></DataTemplate>
                <Style x:Key="HeaderState" TargetType="HeaderedItemsControl">
                  <Style.Triggers><Trigger Property="HasHeader" Value="True"><Setter Property="IsEnabled" Value="True" /></Trigger></Style.Triggers>
                </Style>
              </UserControl.Resources>
              <StackPanel>
                <TextBlock Text="Sensor dashboard" FontSize="24" />
                <HeaderedItemsControl x:Name="Queue" Header="{Binding Selected}" ItemsSource="{Binding Rows}"
                    HeaderTemplate="{StaticResource SelectedHeader}" ItemTemplate="{StaticResource SensorRow}" Style="{StaticResource HeaderState}" />
                <TextBlock x:Name="HeaderState" IsEnabled="{Binding HasHeader, ElementName=Queue}" Text="Header present" />
              </StackPanel>
            </UserControl>
            """;

    /// <summary>Executes selected header data, sensor collection changes, retained containers and template restoration.</summary>
    /// <returns>The genuine compiled consumer assertion task.</returns>
    [Test]
    public async Task GeneratedDashboardRetainsActualRowsAndSelectedHeaderThroughTemplateChanges()
    {
        const string verify = """
            var first = new SensorRow { Name = "Sensor A" };
            var second = new SensorRow { Name = "Sensor B" };
            var third = new SensorRow { Name = "Sensor C" };
            var rows = new global::System.Collections.ObjectModel.ObservableCollection<SensorRow> { first, second };
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new DashboardSource { Selected = first, Rows = rows };
            view.Measure(new global::System.Windows.Size(500, 500));
            var itemHost = view.Queue.VisualChildren[0];
            var headerHost = (global::System.Windows.Controls.ContentControl)view.Queue.VisualChildren[1];
            var retainedSecond = itemHost.VisualChildren[1];
            var oldHeader = headerHost.VisualChildren[0];
            if (!view.Queue.HasHeader || !view.HeaderState.IsEnabled || view.Queue.Items.Count != 2 || !ReferenceEquals(headerHost.Content, first)) return false;
            if (((global::System.Windows.Controls.TextBlock)oldHeader).Text != "Sensor A") return false;
            if (((global::System.Windows.Controls.TextBlock)((global::System.Windows.Controls.ContentControl)retainedSecond).VisualChildren[0]).Text != "Sensor B") return false;
            rows.RemoveAt(0);
            rows.Add(third);
            view.DataContext = new DashboardSource { Selected = third, Rows = rows };
            view.Measure(new global::System.Windows.Size(500, 500));
            if (view.Queue.Items.Count != 2 || !ReferenceEquals(itemHost.VisualChildren[0], retainedSecond)) return false;
            if (!ReferenceEquals(headerHost.Content, third) || oldHeader.VisualParent is not null) return false;
            if (((global::System.Windows.Controls.TextBlock)headerHost.VisualChildren[0]).Text != "Sensor C") return false;
            var explicitRoot = new global::System.Windows.Controls.Border { Width = 400, Height = 40 };
            view.Queue.Template = new global::System.Windows.Controls.ControlTemplate { Factory = _ => explicitRoot };
            if (!((global::System.Windows.FrameworkElement)view.Queue).ApplyTemplate() || view.Queue.VisualChildren.Count != 1) return false;
            if (!ReferenceEquals(view.Queue.VisualChildren[0], explicitRoot) || itemHost.VisualParent is not null) return false;
            view.Queue.Template = null;
            view.Measure(new global::System.Windows.Size(500, 500));
            if (!ReferenceEquals(view.Queue.VisualChildren[0], itemHost) || !ReferenceEquals(itemHost.VisualChildren[0], retainedSecond)) return false;
            if (explicitRoot.VisualParent is not null || explicitRoot.TemplatedParent is not null) return false;
            view.Queue.Header = null;
            if (view.Queue.HasHeader || view.HeaderState.IsEnabled) return false;
            view.Queue.Header = third;
            if (!view.Queue.HasHeader || !view.HeaderState.IsEnabled) return false;
            var rejected = false;
            var foreign = new global::System.Threading.Thread(() =>
            {
                try { view.Queue.Header = second; }
                catch (global::System.InvalidOperationException) { rejected = true; }
            }) { IsBackground = true };
            foreign.Start();
            if (!foreign.Join(global::System.TimeSpan.FromSeconds(4))) throw new global::System.TimeoutException("Dashboard owner check timed out.");
            return rejected && ReferenceEquals(view.Queue.Header, third) && !view.Queue.IsLoaded;
            """;
        var actual = await ExecuteAsync(DashboardMarkup, verify);
        await Assert.That(actual).IsTrue();
    }

    /// <summary>Compiles actual generated markup and executes a genuine code-behind observation.</summary>
    /// <param name="markup">The supported view body.</param>
    /// <param name="verify">The independently stated runtime checks.</param>
    /// <returns>Whether all real observations passed.</returns>
    private static async Task<bool> ExecuteAsync(string markup, string verify)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "HeaderedDashboard", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            const string declaration = $"<UserControl xmlns=\"{PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" ";
            var root = XElement.Parse(markup.Replace("<UserControl ", declaration, StringComparison.Ordinal));
            root.Add(new XAttribute(XName.Get(nameof(TypeAttributes.Class), "http://schemas.microsoft.com/winfx/2006/xaml"), "HeaderedDashboardFixture.View"));
            await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), root.ToString());
            var generated = Path.Combine(directory, "generated");
            RPF.Xaml.Compiler.Compiler.Compile(directory, generated);
            var codeBehind = Path.Combine(directory, "View.cs");
            await File.WriteAllTextAsync(codeBehind, FixtureSource(verify));
            var output = await CompileAsync(directory, Path.Combine(generated, "HeaderedDashboardFixture.View.g.cs"), codeBehind);
            var runtimeConfiguration = Path.ChangeExtension(typeof(HeaderedDashboardCompilerExecutionTests).Assembly.Location, ".runtimeconfig.json");
            File.Copy(runtimeConfiguration, Path.ChangeExtension(output, ".runtimeconfig.json"));
            using var process = new Process
            {
                StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true },
            };
            process.StartInfo.ArgumentList.Add(output);
            return await RunFixtureProcessAsync(process, "The genuine headered dashboard fixture must succeed") == 0;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Supplies real public-property observations and ordinary Boolean binding sources.</summary>
    /// <param name="verify">The genuine generated consumer observation body.</param>
    /// <returns>The independent code-behind compiled against actual portable assemblies.</returns>
    private static string FixtureSource(string verify) => $$"""
        #nullable enable
        using System;
        namespace HeaderedDashboardFixture;
        internal static class Program
        {
            public static int Main()
            {
                global::System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += static (context, name) =>
                {
                    var path = global::System.IO.Path.Combine(
                        @"{{Path.GetDirectoryName(typeof(FrameworkElement).Assembly.Location)?.Replace("\"", "\"\"", StringComparison.Ordinal)}}", name.Name + ".dll");
                    return global::System.IO.File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
                };
                global::System.Runtime.Loader.AssemblyLoadContext.Default.ResolvingUnmanagedDll += static (_, name) =>
                {
                    var searchDirectories =
                        @"{{((string?)AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") ?? string.Empty).Replace("\"", "\"\"", StringComparison.Ordinal)}}";
                    foreach (var directory in searchDirectories.Split(
                        global::System.IO.Path.PathSeparator, global::System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        foreach (var file in new[] { name, name + ".dll", name + ".so", name + ".dylib", "lib" + name + ".so", "lib" + name + ".dylib" })
                        {
                            var path = global::System.IO.Path.Combine(directory, file);
                            if (global::System.Runtime.InteropServices.NativeLibrary.TryLoad(path, out var handle)) return handle;
                        }
                    }
                    return global::System.IntPtr.Zero;
                };
                return Run();
            }
            [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            private static int Run()
            {
                global::System.Windows.Media.TextServices.Measurer = new global::RPF.Wpf.Skia.SkiaTextMeasurer();
                return View.Verify() ? 0 : 1;
            }
        }
        public partial class View : global::System.Windows.Controls.UserControl
        {
            public static bool Verify()
            {
                {{verify}}
            }
            private sealed class DashboardSource
            {
                public SensorRow? Selected { get; set; }
                public global::System.Collections.ObjectModel.ObservableCollection<SensorRow> Rows { get; set; } = new();
            }
            private sealed class SensorRow
            {
                public string Name { get; set; } = string.Empty;
            }
        }
        """;

    /// <summary>Compiles emitted C# with current genuine portable outputs without rebuilding product projects.</summary>
    /// <param name="directory">The isolated fixture directory.</param>
    /// <param name="sources">The actual emitted and code-behind source paths.</param>
    /// <returns>The compiled consumer assembly path.</returns>
    private static async Task<string> CompileAsync(string directory, params string[] sources)
    {
        var output = Path.Combine(directory, "HeaderedDashboardContract.dll");
        using var process = new Process
        {
            StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true },
        };
        process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-target:exe");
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

        await Assert.That(await RunFixtureProcessAsync(process, "Headered dashboard C# must compile against real portable assemblies")).IsEqualTo(0);
        await Assert.That(File.Exists(output)).IsTrue();
        return output;
    }

    /// <summary>Runs the owned child with bounded execution and observes its output before cleanup.</summary>
    /// <param name="process">The configured child process.</param>
    /// <param name="expectation">The assertion context.</param>
    /// <returns>The actual child exit code.</returns>
    private static async Task<int> RunFixtureProcessAsync(Process process, string expectation)
    {
        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
        var timedOut = false;
        int exitCode;
        try
        {
            exitCode = await WaitForFixtureExitAsync(process, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            timedOut = true;
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            using var cleanupTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
            exitCode = await WaitForFixtureExitAsync(process, cleanupTimeout.Token);
        }

        var diagnostics = await output + await error;
        await Assert.That(timedOut).IsFalse().Because($"{expectation} within {CompilerTimeoutSeconds} seconds:{Environment.NewLine}{diagnostics}");
        await Assert.That(exitCode).IsEqualTo(0).Because($"{expectation}:{Environment.NewLine}{diagnostics}");
        return exitCode;
    }

    /// <summary>Observes normal exit using the target framework's supported process API.</summary>
    /// <param name="process">The fixture child process.</param>
    /// <param name="cancellationToken">The execution timeout.</param>
    /// <returns>The observed exit code, or a failure code for termination by signal.</returns>
    private static async Task<int> WaitForFixtureExitAsync(Process process, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        if (status.Canceled)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        return status.Signal is null ? status.ExitCode : -1;
#else
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
#endif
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
            if (version <= selectedVersion || !File.Exists(compiler))
            {
                continue;
            }

            selected = compiler;
            selectedVersion = version;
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
