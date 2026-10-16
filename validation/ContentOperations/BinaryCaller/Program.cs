// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace RPF.Validation.ContentOperations.BinaryCaller;

/// <summary>Executes the unchanged canonical-reference caller in a selected product context.</summary>
internal static class Program
{
    /// <summary>Runs the genuine caller and records binary identities.</summary>
    /// <param name="args">The runtime directory and compiled genuine caller path.</param>
    /// <returns>Zero when the binary caller succeeds without modification.</returns>
    [SuppressMessage("StyleSharp", "SST1449", Justification = "This one-shot validation host writes its binary identity receipt to stdout.")]
    internal static int Main(string[] args)
    {
        var directory = Path.GetFullPath(args[0]);
        var caller = Path.GetFullPath(args[1]);
        var before = Hash(caller);
        var context = new ProductContext(directory);
        try
        {
            var product = context.LoadFromAssemblyPath(Path.Combine(directory, "PresentationCore.dll"));
            var assembly = context.LoadFromAssemblyPath(caller);
            var type = assembly.GetType("RPF.Validation.ContentOperations.Genuine.Calls", throwOnError: true)!;
            var result = type.GetMethod("Run")!.Invoke(null, null);
            var after = Hash(caller);
            if (result is not true || before != after)
            {
                throw new InvalidOperationException("The genuine caller failed or changed during execution.");
            }

            Console.WriteLine(JsonSerializer.Serialize(new
            {
                passed = true,
                caller,
                callerSha256Before = before,
                callerSha256After = after,
                productPath = product.Location,
                productSha256 = Hash(product.Location),
                productIdentity = product.FullName,
                nativeOfficialRuntimeEquivalenceClaimed = false,
            }));
            return 0;
        }
        finally
        {
            context.Unload();
        }
    }

    /// <summary>Hashes an immutable input.</summary>
    /// <param name="path">The input path.</param>
    /// <returns>The SHA-256 hash.</returns>
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Resolves only the selected product runtime and standard framework dependencies.</summary>
    /// <param name="directory">The runtime directory.</param>
    private sealed class ProductContext(string directory) : AssemblyLoadContext("ContentOperationsGenuine", isCollectible: true)
    {
        /// <summary>Loads a selected dependency when present.</summary>
        /// <param name="assemblyName">The requested identity.</param>
        /// <returns>The selected assembly or framework fallback.</returns>
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var path = Path.Combine(directory, $"{assemblyName.Name}.dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
}
