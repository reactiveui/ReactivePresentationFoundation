// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Platform.Linux.Tests;

/// <summary>Marshals test operations to the worker that owns the GTK widgets.</summary>
internal static class GtkTestDispatcher
{
    /// <summary>Calls the internal shared worker without changing its public API.</summary>
    /// <typeparam name="T">The operation result.</typeparam>
    /// <param name="callback">The native operation.</param>
    /// <returns>The worker result.</returns>
    internal static T Invoke<T>(Func<T> callback)
    {
        var type = typeof(MessageBox).Assembly.GetType("Microsoft.Win32.GtkSharedDispatcher", throwOnError: true)!;
        MethodInfo? method = null;
        foreach (var candidate in type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (candidate.Name != "Invoke" || candidate.GetParameters() is not [{ ParameterType: var parameter }] || parameter.GetGenericTypeDefinition() != typeof(Func<>))
            {
                continue;
            }

            if (method is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one matching element");
            }

            method = candidate;
        }

        var selected = method ?? throw new InvalidOperationException("Sequence contains no matching element");
        return (T)selected.MakeGenericMethod(typeof(T)).Invoke(null, [callback])!;
    }
}
