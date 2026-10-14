// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes generated media contracts in an isolated runtime and releases their files before cleanup.</summary>
public sealed partial class MediaElementCompilerTests
{
    /// <summary>Stages portable dependencies and runs the existing verification entry point in its own process.</summary>
    /// <param name="directory">The owned fixture directory.</param>
    /// <param name="assembly">The compiled executable contract.</param>
    /// <param name="source">The unmodified media URI.</param>
    /// <returns>The asynchronous execution assertions.</returns>
    private static async Task ExecuteContractAsync(string directory, string assembly, string source)
    {
        var presentationOutput = Path.GetDirectoryName(typeof(System.Windows.Controls.UserControl).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var dependency in Directory.EnumerateFiles(presentationOutput, "*.dll"))
        {
            File.Copy(dependency, Path.Combine(directory, Path.GetFileName(dependency)));
        }

        var runtimeConfiguration = Path.ChangeExtension(typeof(MediaElementCompilerTests).Assembly.Location, ".runtimeconfig.json");
        File.Copy(runtimeConfiguration, Path.ChangeExtension(assembly, ".runtimeconfig.json"));
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = directory,
            },
        };
        process.StartInfo.ArgumentList.Add(assembly);
        process.StartInfo.ArgumentList.Add(source);
        await RunFixtureProcessAsync(process, "The generated media contract must preserve URI, property, template and event behavior");
    }

    /// <summary>Runs a fixture child with bounded execution and observes its diagnostics before cleanup.</summary>
    /// <param name="process">The configured child process owned by this fixture.</param>
    /// <param name="expectation">The assertion context.</param>
    /// <returns>The asynchronous process assertions.</returns>
    private static async Task RunFixtureProcessAsync(Process process, string expectation)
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

            exitCode = await WaitForFixtureExitAsync(process, CancellationToken.None);
        }

        var diagnostics = await output + await error;
        await Assert.That(timedOut).IsFalse().Because($"{expectation} within {CompilerTimeoutSeconds} seconds:{Environment.NewLine}{diagnostics}");
        await Assert.That(exitCode).IsEqualTo(0).Because($"{expectation}:{Environment.NewLine}{diagnostics}");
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

    /// <summary>Deletes only a generated GUID fixture immediately below the designated temporary root.</summary>
    /// <param name="directory">The fixture directory created by this test.</param>
    private static void DeleteFixtureDirectory(string directory)
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "RPF"));
        var target = Path.GetFullPath(directory);
        if (!string.Equals(Path.GetDirectoryName(target), root, StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParseExact(Path.GetFileName(target), "N", out _))
        {
            throw new InvalidOperationException("Media fixture cleanup requires an owned temporary GUID directory.");
        }

        Directory.Delete(target, recursive: true);
    }
}
