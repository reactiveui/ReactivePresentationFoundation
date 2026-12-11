// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace RPF.Sdk.Tests;

/// <summary>Checks the runtime entry point emitted for portable applications.</summary>
public sealed class CompilerApplicationEntryPointTests
{
    /// <summary>The maximum child process execution time.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The asynchronous host completion code.</summary>
    private const int ExpectedExitCode = 37;

    /// <summary>The exit code of the generated application's own entry.</summary>
    private const int DirectExitCode = 41;

    /// <summary>The runtime configuration switch behind <c>RuntimeFeature.IsDynamicCodeSupported</c>.</summary>
    private const string DynamicCodeSwitch = "System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported";

    /// <summary>A host that records the CLR entry metadata before completing asynchronously, and the application entry the launcher can call directly.</summary>
    private const string Host = """
        namespace Test
        {
            public static class App
            {
                public static System.Threading.Tasks.Task<int> RunPortable()
                {
                    System.Console.WriteLine("direct");
                    return System.Threading.Tasks.Task.FromResult(41);
                }
            }
        }
        namespace RPF.Wpf.Compatibility
        {
            internal static class WpfCompatibilityHost
            {
                internal static System.Threading.Tasks.Task<int> LaunchAsync(System.Reflection.Assembly application, string type, string method)
                {
                    var entry = application.EntryPoint!;
                    System.Console.WriteLine($"entry={entry.Name};sta={entry.IsDefined(typeof(System.STAThreadAttribute), false)}"
                        + $";apartment={System.Threading.Thread.CurrentThread.GetApartmentState()}");
                    return CompleteAsync();
                }
                private static async System.Threading.Tasks.Task<int> CompleteAsync()
                {
                    await System.Threading.Tasks.Task.Delay(1).ConfigureAwait(false);
                    return 37;
                }
            }
        }
        """;

    /// <summary>The actual process entry retains STA metadata and waits for asynchronous shutdown.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LauncherPreservesApartmentAndAwaitsCompletion(CancellationToken cancellationToken)
    {
        var result = await RunLauncherAsync(dynamicCodeSupported: true, cancellationToken);
        await Assert.That(result.ExitCode).IsEqualTo(ExpectedExitCode).Because(result.Error);
        await Assert.That(result.Output).Contains("entry=Main;sta=True");
        await Assert.That(result.Output).DoesNotContain("direct");
        if (OperatingSystem.IsWindows())
        {
            await Assert.That(result.Output).Contains("apartment=STA");
        }
    }

    /// <summary>Without dynamic code the launcher calls the application entry and never reaches the file-based host.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LauncherCallsTheEntryDirectlyWhenDynamicCodeIsNotSupported(CancellationToken cancellationToken)
    {
        var result = await RunLauncherAsync(dynamicCodeSupported: false, cancellationToken);
        await Assert.That(result.ExitCode).IsEqualTo(DirectExitCode).Because(result.Error);
        await Assert.That(result.Output).Contains("direct");
        await Assert.That(result.Output).DoesNotContain("entry=");
    }

    /// <summary>The emitted launcher names the host only on the dynamic-code path and the generated entry on the other.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LauncherSourceBranchesOnDynamicCodeSupport(CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-application-entry-");
        try
        {
            var generated = await CompileApplicationAsync(directory, cancellationToken);
            await Assert.That(generated).Contains("RuntimeFeature.IsDynamicCodeSupported ? Launch() : global::Test.App.RunPortable().GetAwaiter().GetResult();");
            await Assert.That(generated).Contains("private static int Launch() => global::RPF.Wpf.Compatibility.WpfCompatibilityHost.LaunchAsync(");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Compiles an application root and returns the generated source.</summary>
    /// <param name="directory">The project directory.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The application's generated source.</returns>
    private static async Task<string> CompileApplicationAsync(DirectoryInfo directory, CancellationToken cancellationToken)
    {
        await File.WriteAllTextAsync(
            Path.Combine(directory.FullName, "App.xaml"),
            "<Application xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Test.App\" />",
            cancellationToken);
        var output = Path.Combine(directory.FullName, "obj");
        Compiler.Compile(directory.FullName, output);
        return await File.ReadAllTextAsync(Path.Combine(output, "Test.App.g.cs"), cancellationToken);
    }

    /// <summary>Builds the emitted launcher against the diagnostic host and runs it as a process.</summary>
    /// <param name="dynamicCodeSupported">The value of the dynamic-code runtime switch.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The exit code and the captured output.</returns>
    private static async Task<LauncherResult> RunLauncherAsync(bool dynamicCodeSupported, CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("rpf-application-entry-");
        try
        {
            var generated = await CompileApplicationAsync(directory, cancellationToken);
            var compilation = await CreateCompilationAsync(generated, cancellationToken);
            var assembly = Path.Combine(directory.FullName, "ApplicationEntry.dll");
            await using (var stream = File.Create(assembly))
            {
                var result = compilation.Emit(stream, cancellationToken: cancellationToken);
                await Assert.That(result.Success).IsTrue().Because(string.Join(Environment.NewLine, result.Diagnostics));
            }

            var template = Path.ChangeExtension(typeof(CompilerApplicationEntryPointTests).Assembly.Location, ".runtimeconfig.json");
            var configuration = JsonNode.Parse(await File.ReadAllTextAsync(template, cancellationToken))!;
            var properties = configuration["runtimeOptions"]!["configProperties"] as JsonObject ?? new JsonObject();
            configuration["runtimeOptions"]!["configProperties"] = properties;
            properties[DynamicCodeSwitch] = dynamicCodeSupported;
            await File.WriteAllTextAsync(Path.ChangeExtension(assembly, ".runtimeconfig.json"), configuration.ToJsonString(), cancellationToken);
            using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            process.StartInfo.ArgumentList.Add(assembly);
            _ = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
#if NET11_0_OR_GREATER
            ProcessExitStatus status;
#endif
            try
            {
#if NET11_0_OR_GREATER
                status = await process.WaitForExitStatusAsync(deadline.Token);
#else
                await process.WaitForExitAsync(deadline.Token);
#endif
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(CancellationToken.None);
                }
            }

            var text = await stdout;
            var error = await stderr;
#if NET11_0_OR_GREATER
            await Assert.That(status.Canceled).IsFalse().Because(error);
            await Assert.That(status.Signal).IsNull().Because(error);
            return new(status.ExitCode, text, error);
#else
            return new(process.ExitCode, text, error);
#endif
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Compiles the actual emitted launcher with an asynchronous diagnostic host.</summary>
    /// <param name="generated">The compiler's application source.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The child application compilation.</returns>
    private static async Task<CSharpCompilation> CreateCompilationAsync(string generated, CancellationToken cancellationToken)
    {
        var root = await CSharpSyntaxTree.ParseText(generated, cancellationToken: cancellationToken).GetRootAsync(cancellationToken);
        ClassDeclarationSyntax? launcher = null;
        foreach (var node in root.DescendantNodes())
        {
            if (node is ClassDeclarationSyntax type && type.Identifier.ValueText == "RpfApplicationLauncher")
            {
                launcher = type;
                break;
            }
        }

        ArgumentNullException.ThrowIfNull(launcher);
        var references = new List<MetadataReference>();
        foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        return CSharpCompilation.Create(
            "ApplicationEntry",
            [CSharpSyntaxTree.ParseText(launcher.ToFullString(), cancellationToken: cancellationToken), CSharpSyntaxTree.ParseText(Host, cancellationToken: cancellationToken)],
            references,
            new(OutputKind.ConsoleApplication));
    }

    /// <summary>The outcome of one launcher process.</summary>
    /// <param name="ExitCode">The process exit code.</param>
    /// <param name="Output">The standard output.</param>
    /// <param name="Error">The standard error.</param>
    private readonly record struct LauncherResult(int ExitCode, string Output, string Error);
}
