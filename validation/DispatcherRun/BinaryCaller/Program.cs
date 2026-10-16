// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace RPF.Validation.DispatcherRun.BinaryCaller;

/// <summary>Executes the unchanged official-reference caller through the actual product facade.</summary>
[SuppressMessage("StyleSharp", "SST1449", Justification = "This one-shot host emits its binary identity receipt.")]
[SuppressMessage("Performance", "PSH1100", Justification = "Readable assembly identity receipt for a one-shot validation host.")]
[SuppressMessage("StyleSharp", "SST1523", Justification = "The one-shot load and receipt retain the binary identity observations together.")]
internal static class Program
{
    /// <summary>The number of separate main-frame calls.</summary>
    private const int ExpectedCallbacks = 2;

    /// <summary>Bounds owner-thread execution.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>Runs the immutable genuine caller on a fresh owner.</summary>
    /// <param name="args">The runtime directory and genuine caller path.</param>
    /// <returns>Zero after the binary call succeeds.</returns>
    internal static int Main(string[] args)
    {
        var runtime = Path.GetFullPath(args[0]);
        var fixture = Path.GetFullPath(args[1]);
        var before = Hash(fixture);
        var context = new ProductContext(runtime);
        try
        {
            var facade = context.LoadFromAssemblyPath(Path.Combine(runtime, "WindowsBase.dll"));
            var genuine = context.LoadFromAssemblyPath(fixture);
            var dispatcher = facade.GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
            if (dispatcher.Assembly.GetName().Name != "RPF.WindowsBase")
            {
                throw new InvalidOperationException("The facade did not resolve the actual RPF implementation.");
            }

            var execute = genuine.GetType("RPF.Validation.DispatcherRun.RunCaller", throwOnError: true)!.GetMethod("Execute")!;
            var count = 0;
            Exception? failure = null;
            var owner = new Thread(() =>
            {
                try
                {
                    Action callback = () => ++count;
                    _ = execute.Invoke(null, [callback]);
                    _ = execute.Invoke(null, [callback]);
                }
                catch (Exception error)
                {
                    failure = error;
                }
            }) { IsBackground = true };
            owner.Start();
            if (!owner.Join(Bound))
            {
                throw new InvalidOperationException("The genuine Run caller did not return.");
            }

            if (failure is not null)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }

            var after = Hash(fixture);
            if (count != ExpectedCallbacks || before != after)
            {
                throw new InvalidOperationException("Queued execution, reentry or caller immutability failed.");
            }

            Console.WriteLine(JsonSerializer.Serialize(new
            {
                fixture,
                fixtureSha256Before = before,
                fixtureSha256After = after,
                fixtureUnchanged = true,
                facadePath = facade.Location,
                facadeSha256 = Hash(facade.Location),
                facadeIdentity = facade.FullName,
                productPath = dispatcher.Assembly.Location,
                productSha256 = Hash(dispatcher.Assembly.Location),
                productIdentity = dispatcher.Assembly.FullName,
                callerReferencedAssemblies = genuine.GetReferencedAssemblies().Select(static name => name.FullName).ToArray(),
                queuedCallbackCount = count,
                exitAndReentry = true,
                nativeOfficialRuntimeEquivalenceClaimed = false,
                passed = true,
            }));
        }
        finally
        {
            context.Unload();
        }

        return 0;
    }

    /// <summary>Hashes an immutable input.</summary>
    /// <param name="path">The input path.</param>
    /// <returns>The lowercase SHA-256 hash.</returns>
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Resolves actual product dependencies in an isolated assembly context.</summary>
    /// <param name="directory">The selected product directory.</param>
    private sealed class ProductContext(string directory) : AssemblyLoadContext("GenuineRunOnRpf", isCollectible: true)
    {
        /// <summary>Loads a product dependency when present.</summary>
        /// <param name="assemblyName">The requested identity.</param>
        /// <returns>The selected assembly or framework fallback.</returns>
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var path = Path.Combine(directory, $"{assemblyName.Name}.dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
}
