// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Xaml;

namespace XamlReaderWriterExceptionsParityContracts;

/// <summary>Replays the unchanged reference-compiled caller against the selected candidate DLL.</summary>
public sealed class Contracts
{
    /// <summary>Compares the complete construction, inherited state and serialization observations.</summary>
    /// <returns>A completed test.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("TUnit", "TUnit0055", Justification = "This sole test captures the unchanged executable caller and restores the writer in a finally block.")]
    public Task GenuineReferenceCallerMatchesCanonicalObservations()
    {
        // Loading the candidate here also makes its exact assembly the binding target
        // of the caller, which was compiled only against the genuine reference.
        var candidate = typeof(XamlObjectReaderException).Assembly;
        Verify(candidate == typeof(XamlXmlWriterException).Assembly, "All exceptions belong to the same candidate assembly.");
        Verify(candidate.GetName().Name == "System.Xaml", "The assembly preserves the reference identity.");
        var caller = System.Reflection.Assembly.Load("Oracle, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XAML_READER_WRITER_MANIFEST")!));
        foreach (var binding in manifest.RootElement.GetProperty("bindings").EnumerateArray())
        {
            if (binding.GetProperty("mvid").ValueKind == JsonValueKind.Null) continue;
            var runtime = binding.GetProperty("runtime").GetString()!;
            var loaded = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(runtime);
            Verify(loaded.Location == runtime, "Loaded path matches the independent manifest.");
            Verify(loaded.ManifestModule.ModuleVersionId == binding.GetProperty("mvid").GetGuid(), "Loaded MVID matches the independent manifest.");
        }
        var previous = Console.Out;
        using var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        try
        {
            Console.SetOut(output);
            _ = caller.EntryPoint!.Invoke(null, [Array.Empty<string>()]);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
        }
        finally
        {
            Console.SetOut(previous);
        }

        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle-runtime-10.0.12.json"));
        Verify(output.ToString() == expected, "Every recorded observation matches the genuine managed runtime.");
        return Task.CompletedTask;
    }

    /// <summary>Fails a test if a contract observation differs.</summary>
    /// <param name="condition">Whether the observation agrees.</param>
    /// <param name="message">The expected contract.</param>
    private static void Verify(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
