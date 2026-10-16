// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace RPF.Validation.DispatcherLookup.BinaryCaller;

/// <summary>Executes an unchanged genuine WPF reference-compiled caller through the RPF facade.</summary>
[SuppressMessage("StyleSharp", "SST1449", Justification = "This focused console host emits its binary identity and public observations as a receipt.")]
[SuppressMessage("StyleSharp", "SST1523", Justification = "Keeping this one-shot integration observation together makes its load and owner-thread boundaries reviewable.")]
[SuppressMessage("Performance", "PSH1100", Justification = "The one-shot evidence receipt favors readable formatting of referenced assembly names.")]
internal static class Program
{
    /// <summary>Bounds owner-thread synchronization.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>Formats the one-shot machine-readable receipt.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Checks public caller compatibility and writes a machine-readable receipt.</summary>
    /// <param name="args">The runtime directory and existing genuine caller DLL path.</param>
    /// <returns>Zero after all observations pass.</returns>
    internal static int Main(string[] args)
    {
        var runtime = Path.GetFullPath(args[0]);
        var fixture = Path.GetFullPath(args[1]);
        var fixtureBefore = Hash(fixture);
        var context = new RuntimeContext(runtime);
        try
        {
            // Load the RPF facade explicitly so the platform's empty WindowsBase facade cannot win resolution.
            var facade = context.LoadFromAssemblyPath(Path.Combine(runtime, "WindowsBase.dll"));
            var genuine = context.LoadFromAssemblyPath(fixture);
            var caller = genuine.GetType("RPF.Validation.DispatcherLookup.LookupCaller", throwOnError: true)!;
            var lookup = caller.GetMethod("Lookup", BindingFlags.Public | BindingFlags.Static)!;
            var assignment = caller.GetMethod("ObliviousAssignment", BindingFlags.Public | BindingFlags.Static)!;
            var dispatcher = facade.GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
            Check(ReferenceEquals(lookup.ReturnType, dispatcher), "Genuine WindowsBase Dispatcher reference forwards to the product type.");
            Check(dispatcher.Assembly.GetName().Name == "RPF.WindowsBase", "The resolved Dispatcher is the RPF implementation.");
            var current = dispatcher.GetProperty("CurrentDispatcher", BindingFlags.Public | BindingFlags.Static)!;
            var checkAccess = dispatcher.GetMethod("CheckAccess", BindingFlags.Public | BindingFlags.Instance)!;
            var ownerProperty = dispatcher.GetProperty(nameof(Thread), BindingFlags.Public | BindingFlags.Instance)!;
            var unstarted = new Thread(static () => { });
            Check(lookup.Invoke(null, [unstarted]) is null, "Genuine binary lookup of an unstarted thread returns null.");

            using var published = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            Exception? failure = null;
            object? canonical = null;
            var owner = new Thread(() =>
            {
                try
                {
                    var thread = Thread.CurrentThread;
                    Check(lookup.Invoke(null, [thread]) is null, "First genuine binary lookup does not create a dispatcher.");
                    Check(lookup.Invoke(null, [thread]) is null, "Repeated genuine binary lookup remains non-creating.");
                    canonical = current.GetValue(null)!;
                    Check(ReferenceEquals(lookup.Invoke(null, [thread]), canonical), "Genuine binary lookup returns the current owner's dispatcher.");
                    Check(ReferenceEquals(assignment.Invoke(null, [thread]), canonical), "The second unchanged genuine binary method returns the same object.");
                    Check(ReferenceEquals(current.GetValue(null), canonical), "CurrentDispatcher retains its cached identity.");
                    Check((bool)checkAccess.Invoke(canonical, null)!, "The dispatcher grants owner access.");
                    Check(ReferenceEquals(ownerProperty.GetValue(canonical), thread), "The dispatcher retains the exact owner Thread object.");
                    published.Set();
                    Check(release.Wait(Bound), "The observing thread releases the owner.");
                }
                catch (Exception error)
                {
                    failure = error;
                    published.Set();
                }
            });
            owner.Start();
            try
            {
                Check(published.Wait(Bound), "The owner publishes its observations.");
                Rethrow(failure);
                Check(ReferenceEquals(lookup.Invoke(null, [owner]), canonical), "The unchanged genuine binary also resolves a foreign owner's dispatcher.");
                Check(!(bool)checkAccess.Invoke(canonical, null)!, "Foreign lookup preserves owner access.");
            }
            finally
            {
                release.Set();
                Check(owner.Join(Bound), "The owner terminates.");
            }

            Rethrow(failure);
            var fixtureAfter = Hash(fixture);
            Check(fixtureBefore == fixtureAfter, "The genuine reference-compiled DLL is unchanged.");
            Console.WriteLine(JsonSerializer.Serialize(
                new
                {
                    fixture,
                    fixtureSha256Before = fixtureBefore,
                    fixtureSha256After = fixtureAfter,
                    fixtureUnchanged = true,
                    facadePath = facade.Location,
                    facadeSha256 = Hash(facade.Location),
                    facadeIdentity = facade.FullName,
                    productPath = dispatcher.Assembly.Location,
                    productSha256 = Hash(dispatcher.Assembly.Location),
                    productIdentity = dispatcher.Assembly.FullName,
                    callerReferencedAssemblies = genuine.GetReferencedAssemblies().Select(static name => name.FullName),
                    resolvedReturnType = lookup.ReturnType.AssemblyQualifiedName,
                    repeatedNonCreatingLookup = true,
                    unstartedThreadLookup = true,
                    currentOwnerIdentity = true,
                    foreignOwnerIdentity = true,
                    ownerAccessPreserved = true,
                    passed = true,
                },
                JsonOptions));
        }
        finally
        {
            context.Unload();
        }

        return 0;
    }

    /// <summary>Hashes a complete input file without modifying it.</summary>
    /// <param name="path">The input path.</param>
    /// <returns>The lowercase SHA-256 hash.</returns>
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Propagates an owner failure after synchronization.</summary>
    /// <param name="error">The worker error, if any.</param>
    private static void Rethrow(Exception? error)
    {
        if (error is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(error).Throw();
    }

    /// <summary>Requires one public binary-caller observation.</summary>
    /// <param name="condition">The observed result.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Resolves runtime product assemblies from the explicitly selected directory.</summary>
    /// <param name="directory">The selected facade and implementation directory.</param>
    private sealed class RuntimeContext(string directory) : AssemblyLoadContext("GenuineLookupOnRpf", isCollectible: true)
    {
        /// <summary>Loads a selected product dependency or delegates framework resolution.</summary>
        /// <param name="assemblyName">The requested assembly identity.</param>
        /// <returns>The product dependency when present.</returns>
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var path = Path.Combine(directory, $"{assemblyName.Name}.dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
}
