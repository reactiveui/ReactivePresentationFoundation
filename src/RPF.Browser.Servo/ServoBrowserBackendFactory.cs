// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo;

/// <summary>Creates independent browser views using an externally supplied Servo engine.</summary>
public sealed class ServoBrowserBackendFactory : RPF.Presentation.IBrowserBackendFactory
{
    /// <summary>The absolute shared engine library path.</summary>
    private readonly string? _engineLibraryPath;

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserBackendFactory"/> class.</summary>
    public ServoBrowserBackendFactory()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserBackendFactory"/> class.</summary>
    /// <param name="engineLibraryPath">The absolute engine library path.</param>
    public ServoBrowserBackendFactory(string engineLibraryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(engineLibraryPath);
        if (!Path.IsPathFullyQualified(engineLibraryPath) || engineLibraryPath.Contains('\0'))
        {
            throw new ArgumentException("An absolute engine library path without NUL characters is required.", nameof(engineLibraryPath));
        }

        _engineLibraryPath = engineLibraryPath;
    }

    /// <inheritdoc/>
    public RPF.Presentation.IBrowserBackend CreateBackend() => new ServoBrowserBackend(new(ResolveEnginePath(), 1, 1));

    /// <summary>Resolves an explicitly configured or deployed engine without loading it.</summary>
    /// <returns>The absolute engine path.</returns>
    private string ResolveEnginePath()
    {
        var configuredPath = _engineLibraryPath ?? Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            if (!Path.IsPathFullyQualified(configuredPath) || configuredPath.Contains('\0') || !File.Exists(configuredPath))
            {
                throw new InvalidOperationException("RPF_SERVO_ENGINE_PATH must identify an existing absolute Servo engine library path.");
            }

            return configuredPath;
        }

        var libraryName = "libservo_capi.so";
        if (OperatingSystem.IsWindows())
        {
            libraryName = "servo_capi.dll";
        }
        else if (OperatingSystem.IsMacOS())
        {
            libraryName = "libservo_capi.dylib";
        }

        var runtimePath = Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native", libraryName);
        if (File.Exists(runtimePath))
        {
            return runtimePath;
        }

        var outputPath = Path.Combine(AppContext.BaseDirectory, libraryName);
        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        throw new InvalidOperationException(
            $"The external Servo engine is missing. Deploy {libraryName} for {RuntimeInformation.RuntimeIdentifier} " +
            $"beside the application or at {runtimePath}, " +
            "or set RPF_SERVO_ENGINE_PATH to its absolute path. RPF.Browser.Servo includes the first-party adapter only; " +
            "deploy the separately licensed engine and its dependencies yourself.");
    }
}
