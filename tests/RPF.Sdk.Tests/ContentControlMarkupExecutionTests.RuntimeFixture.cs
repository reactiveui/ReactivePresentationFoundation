// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Builds generated C# consumers without rebuilding their product references.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>The finite compiler and executable deadline.</summary>
    private const int CompilerTimeoutSeconds = 60;

    /// <summary>The finite owned-child cleanup deadline.</summary>
    private const int CompilerCleanupTimeoutSeconds = 10;

    /// <summary>Compiles an unchanged ordinary nonnullable read of the canonical oblivious Content property.</summary>
    private const string OrdinaryContentReadSource = """
        #nullable enable
        namespace ContentControlMarkupFixture;
        public static class StrictContentRead
        {
            public static object Read(global::System.Windows.Controls.ContentControl value) => value.Content;
        }
        """;

    /// <summary>Owns source, compiler and execution until cleanup completes, retaining the original failure.</summary>
    /// <param name="markup">The actual generated content.</param>
    /// <param name="verify">The independently stated consumer observations.</param>
    /// <param name="execute">Whether a successfully compiled fixture should execute.</param>
    /// <param name="strict">Whether C# warnings are errors for the ordinary nonnullable Content read.</param>
    /// <returns>The actual final child outcome.</returns>
    private static async Task<FixtureResult> BuildAndRunAsync(string markup, string verify, bool execute, bool strict)
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", "ContentControlMarkup", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        FixtureResult? result = null;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            result = await BuildInDirectoryAsync(directory, markup, verify, execute, strict);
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
            throw new AggregateException("The original content fixture and directory cleanup both failed.", failure.SourceException, cleanup);
        }

        failure?.Throw();
        return result ?? throw new InvalidOperationException("The content fixture produced no outcome.");
    }

    /// <summary>Emits one ordinary view, then compiles and optionally executes its actual source.</summary>
    /// <param name="directory">The owned external fixture directory.</param>
    /// <param name="markup">The source content.</param>
    /// <param name="verify">The actual consumer checks.</param>
    /// <param name="execute">Whether execution is requested.</param>
    /// <param name="strict">Whether compiler warnings are errors.</param>
    /// <returns>The actual compiler or runtime result.</returns>
    private static async Task<FixtureResult> BuildInDirectoryAsync(string directory, string markup, string verify, bool execute, bool strict)
    {
        var view = $"<UserControl xmlns=\"{XamlTypes.PresentationNamespace}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" " +
            $"xmlns:local=\"clr-namespace:ContentControlMarkupFixture\" x:Class=\"ContentControlMarkupFixture.View\">{markup}</UserControl>";
        await File.WriteAllTextAsync(Path.Combine(directory, "View.xaml"), view);
        var generated = Path.Combine(directory, "generated");
        Compiler.Compile(directory, generated);
        var source = Path.Combine(directory, "View.cs");
        var ordinaryOverride = Path.Combine(directory, "StrictContentRead.cs");
        await File.WriteAllTextAsync(source, FixtureSource(verify));
        await File.WriteAllTextAsync(ordinaryOverride, OrdinaryContentReadSource);
        var output = Path.Combine(directory, "ContentControlMarkupFixture.dll");
        using var compiler = CreateCompilerProcess(output, strict, Path.Combine(generated, "ContentControlMarkupFixture.View.g.cs"), source, ordinaryOverride);
        var compiled = await RunFixtureProcessAsync(compiler);
        if (compiled.ExitCode != 0 || !execute)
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

    /// <summary>Retains real current-platform native text assets for the generated process's copied dependency graph.</summary>
    /// <param name="directory">The owned generated process directory.</param>
    private static void CopyNativeRuntimeAssets(string directory)
    {
        var output = Path.GetDirectoryName(typeof(ContentControlMarkupExecutionTests).Assembly.Location)
            ?? throw new InvalidOperationException("The SDK test runtime directory is unavailable.");
        var identifier = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier;
        CopyNativeRuntimeAssets(output, directory, identifier);

        // Universal macOS libraries ship under the identifier without an architecture, which osx-arm64 and osx-x64 fall back to.
        if (OperatingSystem.IsMacOS())
        {
            CopyNativeRuntimeAssets(output, directory, "osx");
        }
    }

    /// <summary>Copies the native assets of one runtime identifier, if the tests have any.</summary>
    /// <param name="source">The test output directory.</param>
    /// <param name="destination">The owned generated process directory.</param>
    /// <param name="identifier">The runtime identifier.</param>
    private static void CopyNativeRuntimeAssets(string source, string destination, string identifier)
    {
        var relative = Path.Combine("runtimes", identifier, "native");
        var native = Path.Combine(source, relative);
        if (!Directory.Exists(native))
        {
            return;
        }

        var target = Path.Combine(destination, relative);
        _ = Directory.CreateDirectory(target);
        foreach (var path in Directory.EnumerateFiles(native))
        {
            File.Copy(path, Path.Combine(target, Path.GetFileName(path)));
        }
    }

    /// <summary>Creates a direct ordinary Roslyn invocation over the actual current runtime references.</summary>
    /// <param name="output">The fixture assembly destination.</param>
    /// <param name="strict">Whether warnings must fail compilation.</param>
    /// <param name="sources">The real generated and ordinary source files.</param>
    /// <returns>The owned, not-yet-started compiler process.</returns>
    private static Process CreateCompilerProcess(string output, bool strict, params string[] sources)
    {
        var process = new Process { StartInfo = new("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true } };
        process.StartInfo.ArgumentList.Add(FindCSharpCompiler());
        process.StartInfo.ArgumentList.Add("-nologo");
        process.StartInfo.ArgumentList.Add("-target:exe");
        process.StartInfo.ArgumentList.Add("-nullable:enable");
        if (strict)
        {
            process.StartInfo.ArgumentList.Add("-warnaserror+");
        }

        process.StartInfo.ArgumentList.Add($"-out:{output}");
        foreach (var reference in PortableReferences())
        {
            process.StartInfo.ArgumentList.Add($"-reference:{reference}");
        }

        foreach (var source in sources)
        {
            process.StartInfo.ArgumentList.Add(source);
        }

        return process;
    }

    /// <summary>Selects an installed compiler without starting a restore or product build.</summary>
    /// <returns>The actual installed C# compiler path.</returns>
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

    /// <summary>Combines BCL references with actual portable products, replacing the framework WindowsBase alias.</summary>
    /// <returns>The actual compile reference paths.</returns>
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
        var output = Path.GetDirectoryName(typeof(System.Windows.FrameworkElement).Assembly.Location)
            ?? throw new InvalidOperationException("The portable assembly directory is unavailable.");
        foreach (var path in Directory.EnumerateFiles(output, "*.dll"))
        {
            references[Path.GetFileName(path)] = path;
        }

        return references.Values;
    }

    /// <summary>Retains a real child-process exit and its redirected diagnostics.</summary>
    /// <param name="ExitCode">The observed compiler or executable exit code.</param>
    /// <param name="Diagnostics">The observed standard output and standard error.</param>
    private sealed record FixtureResult(int ExitCode, string Diagnostics);
}
