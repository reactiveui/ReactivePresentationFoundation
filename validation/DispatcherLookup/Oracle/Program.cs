// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Loader;

namespace RPF.Validation.DispatcherLookup.Oracle;

/// <summary>Observes one public official lookup in a fresh process before any CurrentDispatcher call.</summary>
[SuppressMessage("StyleSharp", "SST1449", Justification = "This black-box console probe records its public observations to stdout.")]
internal static class Program
{
    /// <summary>Loads the official implementation and invokes only its public FromThread method.</summary>
    /// <param name="args">The official assembly path and null/current/unstarted case.</param>
    /// <returns>Zero when the observation was recorded.</returns>
    internal static int Main(string[] args)
    {
        using var context = new OfficialContext();
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
        var dispatcher = assembly.GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
        var method = dispatcher.GetMethod("FromThread", BindingFlags.Public | BindingFlags.Static, [typeof(Thread)])!;
        Thread? thread = args[1] switch
        {
            "null" => null,
            "current" => Thread.CurrentThread,
            "unstarted" => new Thread(static () => { }),
            _ => throw new ArgumentException("Unknown observation.", nameof(args)),
        };
        Console.WriteLine($"Assembly: {assembly.FullName}; path: {assembly.Location}");
        Console.WriteLine($"Case: {args[1]}; no CurrentDispatcher call, private injection or implementation inspection.");
        try
        {
            var result = method.Invoke(null, [thread]);
            Console.WriteLine($"Result: {(result is null ? "null" : result.GetType().FullName)}");
        }
        catch (Exception error)
        {
            while (error is TargetInvocationException && error.InnerException is not null)
            {
                error = error.InnerException;
            }

            Console.WriteLine($"Error: {error.GetType().FullName}; {error.Message}; inner: {error.InnerException}");
        }

        return 0;
    }

    /// <summary>Provides an isolated context with the normal platform dependency fallback.</summary>
    private sealed class OfficialContext() : AssemblyLoadContext("OfficialLookup", isCollectible: true), IDisposable
    {
        /// <summary>Unloads the isolated official context.</summary>
        public void Dispose() => Unload();
    }
}
