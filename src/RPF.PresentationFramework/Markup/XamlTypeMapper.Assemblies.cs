// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;

namespace System.Windows.Markup;

/// <summary>Maps XML namespace and local names to CLR types.</summary>
public partial class XamlTypeMapper
{
    /// <summary>The shared legacy assembly cache, keyed by simple identity.</summary>
    private static readonly Dictionary<string, Assembly> _assemblies = [with(comparer: StringComparer.OrdinalIgnoreCase)];

    /// <summary>Loads or reuses an assembly with the legacy shared cache behavior.</summary>
    /// <param name="assemblyName">The requested assembly identity.</param>
    /// <param name="path">The optional file path.</param>
    /// <returns>The assembly, or null for an identity load miss.</returns>
    internal static Assembly LoadAssembly(string assemblyName, string path)
    {
        var requested = new AssemblyName(assemblyName);
        lock (_assemblies)
        {
            if (_assemblies.TryGetValue(requested.Name!, out Assembly cached))
            {
                if (requested.Version is not null && !AssemblyName.ReferenceMatchesDefinition(requested, cached.GetName()))
                {
                    throw new InvalidOperationException($"Assembly '{assemblyName}' does not match cached assembly '{cached.FullName}'.");
                }

                return cached;
            }

            Assembly assembly = LoadUncachedAssembly(requested, path);
            if (assembly is not null)
            {
                _assemblies[requested.Name!] = assembly;
            }

            return assembly;
        }
    }

    /// <summary>Recognizes the fatal exceptions excluded from legacy retry handling.</summary>
    /// <param name="exception">The exception to classify.</param>
    /// <returns>Whether the exception must propagate immediately.</returns>
    private static bool IsCritical(Exception exception) => exception is OutOfMemoryException or StackOverflowException
        or AccessViolationException or System.Threading.ThreadAbortException or System.Runtime.InteropServices.SEHException;

    /// <summary>Applies the WPF internal visibility walk to a reflected type.</summary>
    /// <param name="type">The candidate type.</param>
    /// <returns>Whether an internal-type override may admit it.</returns>
    private static bool IsInternalType(Type type)
    {
        Type original = type;
        while (type.IsNestedAssembly || type.IsNestedFamORAssem || (original != type && type.IsNestedPublic))
        {
            type = type.DeclaringType!;
        }

        return type.IsNotPublic || (original != type && type.IsPublic);
    }

    /// <summary>Evicts an existing legacy assembly registration.</summary>
    /// <param name="assemblyName">The registered name.</param>
    /// <returns>Whether a cached assembly was removed.</returns>
    private static bool ResetAssembly(string assemblyName)
    {
        lock (_assemblies)
        {
            return _assemblies.Remove(assemblyName);
        }
    }

    /// <summary>Loads an assembly from its registered file or identity; the file is only loaded while reflection discovery is enabled.</summary>
    /// <param name="requested">The assembly identity.</param>
    /// <param name="path">The optional registered path.</param>
    /// <returns>The assembly, or null for a missing identity.</returns>
    [SuppressMessage("Security", "SES1402", Justification = "WPF SetAssemblyPath loads the caller-registered file rather than a fixed location.")]
    [SuppressMessage("Reliability", "SST2486", Justification = "WPF SetAssemblyPath requires LoadFile's path and assembly identity behavior.")]
    private static Assembly LoadUncachedAssembly(AssemblyName requested, string path)
    {
        if (!string.IsNullOrEmpty(path) && RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return Assembly.LoadFile(path);
        }

        foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (AssemblyName.ReferenceMatchesDefinition(requested, loaded.GetName()))
            {
                return loaded;
            }
        }

        try
        {
            return Assembly.Load(requested);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
