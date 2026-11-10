// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property TargetFramework=net10.0
#:property AllowUnsafeBlocks=true

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RPF.Tools;

/// <summary>Runs validation cases in separate processes with their required fixtures.</summary>
internal static partial class RunIsolatedValidation
{
    /// <summary>Validation directory name.</summary>
    private const string Validation = "validation";

    /// <summary>Package fixture name.</summary>
    private const string Package = "package";

    /// <summary>Dispose scenario name.</summary>
    private const string Dispose = "dispose";

    /// <summary>Minimum expected test count argument.</summary>
    private const string MinimumTests = "--minimum-expected-tests";

    /// <summary>Portable implementation name.</summary>
    private const string Portable = "Portable";

    /// <summary>Option to skip the build.</summary>
    private const string NoBuild = "--no-build";

    /// <summary>Repository root relative to this source file.</summary>
    private static readonly string Root = Path.GetFullPath(Path.Combine(SourceDirectory(), ".."));

    /// <summary>Runs the selected validation fixture.</summary>
    /// <param name="args">Fixture name followed by its options.</param>
    /// <returns>The process exit code.</returns>
    internal static async Task<int> Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["cold", .. var options] => await RunCold(options),
                ["alias", .. var options] => RunAlias(options),
                ["boundary", .. var options] => RunBoundary(options),
                _ => throw new ArgumentException("Usage: cold [configuration] | alias [Rpf|Oracle] | boundary [Portable|Genuine] [--no-build]"),
            };
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException or Win32Exception)
        {
            await Console.Error.WriteLineAsync(error.Message);
            return 1;
        }
    }

    /// <summary>Runs each converter case in its own process.</summary>
    /// <param name="args">Optional build configuration.</param>
    /// <returns>The process exit code.</returns>
    private static async Task<int> RunCold(string[] args)
    {
        if (args.Length > 1)
        {
            throw new ArgumentException("Usage: cold [configuration]");
        }

        var configuration = args.Length == 0 ? "Debug" : args[0];
        var assembly = Path.Combine(Root, Validation, "ColdDictionaryConverterRpf", "bin", configuration, "net10.0", "ColdDictionaryConverterRpf.dll");
        if (!File.Exists(assembly))
        {
            throw new IOException($"Build the test project first: {assembly} was not found.");
        }

        (string Location, string Format, string Initialized, string Missing)[] cases =
        [
            ("file", "xaml", "0", "0"), ("file", "xaml", "1", "0"), ("file", "baml", "0", "0"), ("file", "baml", "1", "0"),
            ("file", "xaml", "0", "1"), ("file", "baml", "1", "1"), (Package, "xaml", "0", "0"), (Package, "xaml", "1", "0"),
            (Package, "baml", "0", "0"), (Package, "baml", "1", "0"), (Package, "stream", "0", "0"), (Package, "stream", "1", "0"),
            (Package, Dispose, "0", "0"), (Package, Dispose, "1", "0"), (Package, "dispose-baml", "1", "0"),
            (Package, "dispose-xaml", "1", "0"), (Package, "dispose-valid", "1", "0"),
        ];
        var failures = new List<string>();
        foreach (var item in cases)
        {
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-converter-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            try
            {
                await Console.Out.WriteLineAsync($"Scenario: {item.Location} {item.Format}, initialized={item.Initialized}, missing={item.Missing}");
                var environment = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["RPF_PROBE_LOCATION"] = item.Location,
                    ["RPF_PROBE_FORMAT"] = item.Format,
                    ["RPF_PROBE_INITIALIZED"] = item.Initialized,
                    ["RPF_PROBE_MISSING"] = item.Missing,
                    ["RPF_PROBE_DIRECTORY"] = directory,
                };
                if (Run([assembly, MinimumTests, "1"], environment) != 0)
                {
                    failures.Add($"{item.Location}/{item.Format}/{item.Initialized}/{item.Missing}");
                }
            }
            finally
            {
                File.Delete(Path.Combine(directory, $"source.{item.Format}"));
                Directory.Delete(directory);
            }
        }

        if (failures.Count == 0)
        {
            return 0;
        }

        await Console.Error.WriteLineAsync($"Failed scenarios: {string.Join(", ", failures)}");
        return 1;
    }

    /// <summary>Creates the hard-link fixture and runs the selected implementation.</summary>
    /// <param name="args">Implementation selection.</param>
    /// <returns>The process exit code.</returns>
    private static int RunAlias(string[] args)
    {
        if (args.Length != 1 || (args[0] != "Rpf" && args[0] != "Oracle"))
        {
            throw new ArgumentException("Usage: alias [Rpf|Oracle]");
        }

        if (!OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException("This runner requires Windows.");
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-finite-alias-{Guid.NewGuid():N}");
        var subdirectory = Path.Combine(directory, "sub");
        _ = Directory.CreateDirectory(Path.Combine(subdirectory, "sub"));
        var first = Path.Combine(directory, "dict.xaml");
        File.WriteAllBytes(first, []);
        if (!CreateHardLink(Path.Combine(subdirectory, "dict.xaml"), first, IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        var environment = new Dictionary<string, string>(StringComparer.Ordinal) { ["RPF_ALIAS_DIRECTORY"] = directory };
        var projectDirectory = Path.Combine(Root, Validation, args[0] == "Rpf" ? "FiniteAliasRpf" : "FiniteAliasOracle");
        if (args[0] == "Rpf")
        {
            return Run(
                ["run", "--project", Path.Combine(projectDirectory, "FiniteAliasRpf.csproj"), "--configuration", "Release",
                "-p:UseArtifactsOutput=true", $"-p:ArtifactsPath={Path.Combine(projectDirectory, "artifacts-windows")}", "--", MinimumTests, "1"],
                environment);
        }

        var result = Run(["build", Path.Combine(projectDirectory, "Oracle.csproj")], environment);
        return result != 0 ? result : Run([Path.Combine(projectDirectory, "bin", "Debug", "net10.0-windows", "Oracle.dll"), MinimumTests, "1"], environment);
    }

    /// <summary>Builds and runs all package boundary scenarios.</summary>
    /// <param name="args">Implementation and build options.</param>
    /// <returns>The process exit code.</returns>
    private static int RunBoundary(string[] args)
    {
        var (implementation, noBuild) = ParseBoundaryOptions(args);
        var directory = Path.Combine(Root, Validation, "PageContentPackageBoundary");
        var artifacts = Path.Combine(directory, implementation == Portable ? "artifacts-rpf" : "artifacts-genuine");
        if (!noBuild)
        {
            var result = Run(["build", Path.Combine(directory, implementation, $"{implementation}.csproj"), "--artifacts-path", artifacts,
                $"-p:RPFWpfGeneratorRoot={Path.Combine(directory, "generators")}", "-v:q"]);
            if (result != 0)
            {
                throw new InvalidOperationException($"Build failed: {implementation}");
            }
        }

        var assembly = Path.Combine(artifacts, "bin", implementation, "debug", $"{implementation}.dll");
        string[] scenarios = ["relationship", "required-resource", "getstream", Dispose, "document-relationship", "document-getstream", "document-dispose"];
        RunBoundaryCases(implementation, assembly, scenarios, "0");
        RunBoundaryCases(implementation, assembly, [scenarios[0], scenarios[1]], "1");
        return 0;
    }

    /// <summary>Validates command line options for the boundary fixture.</summary>
    /// <param name="args">Implementation and build options.</param>
    /// <returns>The selected implementation and build option.</returns>
    private static (string Implementation, bool NoBuild) ParseBoundaryOptions(string[] args)
    {
        var implementation = Portable;
        var selected = false;
        var noBuild = false;
        foreach (var arg in args)
        {
            if (arg == NoBuild && !noBuild)
            {
                noBuild = true;
            }
            else if ((arg == Portable || arg == "Genuine") && !selected)
            {
                implementation = arg;
                selected = true;
            }
            else
            {
                throw new ArgumentException("Usage: boundary [Portable|Genuine] [--no-build]");
            }
        }

        return (implementation, noBuild);
    }

    /// <summary>Runs boundary cases with an isolated switch setting.</summary>
    /// <param name="implementation">Implementation name.</param>
    /// <param name="assembly">Path to the test assembly.</param>
    /// <param name="scenarios">Scenarios to run.</param>
    /// <param name="flip">Whether to flip the cached switch.</param>
    private static void RunBoundaryCases(string implementation, string assembly, string[] scenarios, string flip)
    {
        foreach (var scenario in scenarios)
        {
            foreach (var optOut in new[] { "0", "1" })
            {
                var environment = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["RPF_PACKAGE_BOUNDARY_SCENARIO"] = scenario,
                    ["RPF_PACKAGE_BOUNDARY_OPTOUT"] = optOut,
                    ["RPF_PACKAGE_BOUNDARY_FLIP_SWITCH"] = flip,
                };
                if (Run([assembly, MinimumTests, "1", "--output", "Detailed"], environment) != 0)
                {
                    throw new InvalidOperationException($"Failed {(flip == "1" ? "cached setting: " : ": ")}{implementation} {scenario} optOut={optOut}");
                }
            }
        }
    }

    /// <summary>Runs dotnet with arguments and process-local environment variables.</summary>
    /// <param name="args">Arguments passed to dotnet.</param>
    /// <param name="environment">Optional process-local environment variables.</param>
    /// <returns>The process exit code.</returns>
    private static int Run(string[] args, Dictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        if (environment is not null)
        {
            foreach (var item in environment)
            {
                start.Environment[item.Key] = item.Value;
            }
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>Finds this source file independently of the working directory.</summary>
    /// <param name="path">The compiler-supplied source file path.</param>
    /// <returns>The source directory.</returns>
    private static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path) ?? throw new InvalidOperationException("Cannot locate source directory.");

    [LibraryImport("kernel32.dll", EntryPoint = "CreateHardLinkW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLink(string newFileName, string existingFileName, IntPtr securityAttributes);
}
