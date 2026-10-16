// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json;

namespace XmlnsAttributesValidation;

/// <summary>Validates the loaded product before all contract tests.</summary>
public static class RuntimeIdentity
{
    /// <summary>The identity evidence JSON format.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Checks independently supplied assembly expectations before any contract runs.</summary>
    [Before(HookType.Assembly)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1449", Justification = "Standalone validation emits runtime identity evidence to its test runner output.")]
    public static void VerifyRuntimeIdentity()
    {
        const string ExpectedPathVariable = "RPF_XMLNS_EXPECTED_ASSEMBLY_PATH";
        const string ExpectedMvidVariable = "RPF_XMLNS_EXPECTED_MVID";

        var expectedPath = Environment.GetEnvironmentVariable(ExpectedPathVariable)
            ?? throw new InvalidOperationException($"Set {ExpectedPathVariable} to the prelaunch runtime DLL path.");
        var expectedMvid = Guid.Parse(Environment.GetEnvironmentVariable(ExpectedMvidVariable)
            ?? throw new InvalidOperationException($"Set {ExpectedMvidVariable} to the MVID independently read from the actor before launch."));
        var assembly = typeof(System.Windows.Markup.XmlnsDefinitionAttribute).Assembly;
        var identity = assembly.GetName();
        var actualPath = Path.GetFullPath(assembly.Location);
        var actualMvid = assembly.ManifestModule.ModuleVersionId;
        if (identity.Name != "System.Xaml" || identity.Version != new Version(10, 0, 0, 0)
            || Convert.ToHexStringLower(identity.GetPublicKeyToken()!) != "b77a5c561934e089"
            || actualPath != Path.GetFullPath(expectedPath) || actualMvid != expectedMvid || expectedMvid == Guid.Empty)
        {
            throw new InvalidOperationException("Loaded System.Xaml identity, path, or MVID did not match the independent prelaunch expectations.");
        }

        var evidence = JsonSerializer.Serialize(
            new
            {
                assemblyName = assembly.FullName,
                location = actualPath,
                mvid = actualMvid,
                expectedLocation = Path.GetFullPath(expectedPath),
                expectedMvid,
                possiblyCoverageInstrumentedSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actualPath))),
                hashMeaning = "Runtime file bytes may be coverage-instrumented; this hash is not asserted equal to the original actor hash.",
                expectationsSource = "Required environment values supplied from independent prelaunch actor inspection.",
            },
            JsonOptions);
        Console.WriteLine(evidence);
        var destination = Environment.GetEnvironmentVariable("RPF_XMLNS_RUNTIME_EVIDENCE");
        if (destination is null)
        {
            return;
        }

        File.WriteAllText(destination, evidence);
    }
}
