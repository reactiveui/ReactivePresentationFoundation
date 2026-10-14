// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using RPF.Viewport.Rust;

namespace SdkNativeDesktopFixture;

/// <summary>Records exact actual source/generated/module/native evidence outside rendering.</summary>
internal static class Evidence
{
    /// <summary>Captures actual authored/runtime/generated source inputs and requires actual compiler application emission.</summary>
    /// <param name="input">The explicit source/generated input configuration.</param>
    /// <returns>The ordered exact source fingerprints.</returns>
    internal static SortedDictionary<string, string> Sources(JsonNode input)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            metadata[item.Key] = item.Value ?? throw new InvalidOperationException("Empty compilation metadata.");
        }

        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var root in new[] { metadata["FixtureSourceRoot"], metadata["SceneSourceRoot"] })
        {
            foreach (var path in Directory.EnumerateFiles(root))
            {
                if (Path.GetExtension(path) is ".cs" or ".csproj" or ".xaml" or ".md")
                {
                    result.Add(Path.GetFullPath(path), HashFile(path));
                }
            }
        }

        foreach (var relative in new[]
        {
            "src/RPF.Sdk/Sdk/Sdk.props", "src/RPF.Sdk/Sdk/Sdk.targets", "src/RPF.Sdk/Sdk/WpfBootstrap.cs", "src/RPF.Sdk/Sdk/DesktopNativeAssets.targets",
            "src/RPF.Xaml.Compiler/Compiler.cs", "src/RPF.Xaml.Compiler/XamlEmitter.cs", "src/RPF.Xaml.Compiler/AttributeEmitter.cs",
            "src/RPF.PresentationFramework/Application.cs", "src/RPF.PresentationFramework/ApplicationConstruction.cs", "src/RPF.PresentationFramework/PresentationRuntime.cs",
            "src/RPF.PresentationFramework/Window.cs", "src/RPF.PresentationFramework/MediaElement.cs", "src/RPF.PresentationCore/MediaPlayer.cs",
            "src/RPF.Platform.Rust/RustWpfBootstrap.cs", "src/RPF.Platform.Rust/RustWpfWindow.cs", "src/RPF.Media.Rust/RustMediaProvider.cs", "src/RPF.Viewport.Rust/RustViewportProvider.cs",
        })
        {
            var path = Path.GetFullPath(Path.Combine(metadata["RuntimeSourceRoot"], relative));
            result.Add(path, HashFile(path));
        }

        var generatedRoot = Path.GetFullPath(input["generatedSourceRoot"]!.GetValue<string>());
        var appSource = Path.Combine(generatedRoot, "SdkNativeDesktopFixture.App.g.cs");
        var generated = File.ReadAllText(appSource);
        if (!generated.Contains("global::RPFBootstrap.Run(static () => new App()", StringComparison.Ordinal) ||
            !generated.Contains("internal static class RpfApplicationLauncher", StringComparison.Ordinal) ||
            !generated.Contains("WpfCompatibilityHost.Launch", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Actual compiler-generated App source/entry point is absent.");
        }

        foreach (var path in Directory.EnumerateFiles(generatedRoot))
        {
            result.Add(Path.GetFullPath(path), HashFile(path));
        }

        return result;
    }

    /// <summary>Checks exact source membership and actual bytes through genuine SDK cleanup.</summary>
    /// <param name="before">The actual pre-presentation snapshot.</param>
    /// <param name="after">The actual post-entry-point snapshot.</param>
    /// <returns>Whether every selected source input stayed identical.</returns>
    internal static bool Same(SortedDictionary<string, string> before, SortedDictionary<string, string> after)
    {
        if (before.Count != after.Count)
        {
            return false;
        }

        foreach (var item in before)
        {
            if (!after.TryGetValue(item.Key, out var hash) || hash != item.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Formats already captured exact source bytes.</summary>
    /// <param name="sources">The exact original fingerprint map.</param>
    /// <returns>The actual source identity receipt.</returns>
    internal static JsonObject SourceJson(SortedDictionary<string, string> sources)
    {
        var result = new JsonObject();
        foreach (var item in sources)
        {
            result[item.Key] = item.Value;
        }

        return result;
    }

    /// <summary>Records actual loaded first-party assembly identities, separately across compatibility contexts.</summary>
    /// <returns>The actual deployed managed identity evidence.</returns>
    internal static JsonArray Modules()
    {
        var result = new JsonArray();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;
            if (!string.IsNullOrEmpty(assembly.Location) && (name is "PresentationCore" or "PresentationFramework" or "System.Xaml" or "SdkNativeDesktopFixture" ||
                (name?.StartsWith("RPF.", StringComparison.Ordinal) ?? false)))
            {
                result.Add((JsonNode)new JsonObject { ["fullName"] = assembly.FullName, ["path"] = assembly.Location, ["moduleVersionId"] = assembly.ManifestModule.ModuleVersionId.ToString(), ["sha256"] = HashFile(assembly.Location) });
            }
        }

        return result;
    }

    /// <summary>Records the exact supplied compiler binary separately from source and loaded runtime identities.</summary>
    /// <returns>The actual build-selected compiler file identity.</returns>
    internal static JsonObject CompilerIdentity()
    {
        foreach (var item in typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (item.Key == "CompilerAssemblyPath" && !string.IsNullOrEmpty(item.Value))
            {
                var path = Path.GetFullPath(item.Value);
                return new() { ["path"] = path, ["sha256"] = HashFile(path) };
            }
        }

        throw new InvalidOperationException("Actual compiler binary identity metadata is absent.");
    }

    /// <summary>Records deployed native file bytes without claiming every asset was actually loaded.</summary>
    /// <param name="assemblyPath">The actual fixture assembly location.</param>
    /// <returns>The real deployed native-file fingerprints.</returns>
    internal static JsonArray NativeFiles(string assemblyPath)
    {
        var result = new JsonArray();
        foreach (var path in Directory.EnumerateFiles(Path.GetDirectoryName(assemblyPath)!, "*", SearchOption.AllDirectories))
        {
            if (path.EndsWith(".so", StringComparison.Ordinal) || path.EndsWith(".dylib", StringComparison.Ordinal) ||
                Path.GetFileName(path).StartsWith("rpf_", StringComparison.OrdinalIgnoreCase) && path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                result.Add((JsonNode)new JsonObject { ["path"] = path, ["sha256"] = HashFile(path) });
            }
        }

        return result;
    }

    /// <summary>Copies the genuine sampled native viewport statistics without inferring FPS or memory peaks.</summary>
    /// <param name="statistics">The actual provider statistics snapshot.</param>
    /// <returns>The raw native counter evidence.</returns>
    internal static JsonObject Statistics(RustViewportStatistics statistics) => new()
    {
        ["deviceGeneration"] = statistics.DeviceGeneration, ["backend"] = statistics.Backend, ["deviceKind"] = statistics.DeviceKind,
        ["residentBytes"] = statistics.ResidentBytes, ["liveImageTextureRetirementCount"] = statistics.SubmittedFrames,
        ["meshUploadBytes"] = statistics.MeshUploadBytes, ["nativeSubmissions"] = statistics.RenderedFrames,
    };

    /// <summary>Hashes actual input/deployed bytes.</summary>
    /// <param name="path">The actual existing file.</param>
    /// <returns>The exact lowercase SHA-256.</returns>
    internal static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    /// <summary>Writes an exclusive actual observation receipt.</summary>
    /// <param name="path">The fresh receipt path.</param>
    /// <param name="receipt">The actual independent observations.</param>
    internal static void Write(string path, JsonObject receipt)
    {
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
        receipt.WriteTo(writer);
        writer.Flush();
    }
}
