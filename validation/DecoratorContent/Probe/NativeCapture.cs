// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace RPF.Validation.DecoratorContent;

/// <summary>Installs validation only in the actual generated application's isolated context.</summary>
internal static class NativeCapture
{
    /// <summary>Leaves the normal consumer and default load context untouched.</summary>
    [ModuleInitializer]
    internal static void Initialize()
    {
        var directory = Environment.GetEnvironmentVariable("RPF_DECORATOR_CAPTURE");
        var context = AssemblyLoadContext.GetLoadContext(typeof(NativeCapture).Assembly);
        if (directory is null || context is null || ReferenceEquals(context, AssemblyLoadContext.Default))
        {
            return;
        }

        StartTypedObserver(directory);
    }

    /// <summary>Crosses into typed UI code only after the BCL-only load-context guard.</summary>
    /// <param name="directory">The fresh observation directory.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StartTypedObserver(string directory) => NativeObservation.Start(directory);
}
