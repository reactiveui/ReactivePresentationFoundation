// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard;

/// <summary>Finds native imports of Windows libraries whose declaration carries no Windows platform attribute.</summary>
internal static class WindowsInteropScanner
{
    /// <summary>The members declared directly on a type, of every visibility and kind.</summary>
    private const BindingFlags DeclaredMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Lists each native import of a Windows DLL that is neither on a Windows-only type nor marked Windows-only itself.</summary>
    /// <param name="types">The types to scan, including nested types.</param>
    /// <returns>The unguarded imports as Type.Method names, in scan order.</returns>
    internal static IReadOnlyList<string> FindUnguardedWindowsImports(IEnumerable<Type> types)
    {
        var findings = new List<string>();
        foreach (var type in types)
        {
            var typeIsWindowsOnly = IsWindowsOnly(type);
            foreach (var method in type.GetMethods(DeclaredMembers))
            {
                if (WindowsLibraryName(method) is not null && !typeIsWindowsOnly && !IsWindowsOnly(method))
                {
                    findings.Add($"{type.FullName}.{method.Name}");
                }
            }
        }

        return findings;
    }

    /// <summary>Returns the types of an assembly, keeping those that load when others fail to.</summary>
    /// <param name="assembly">The assembly to read.</param>
    /// <returns>The loadable types of the assembly.</returns>
    internal static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            var loaded = new List<Type>(exception.Types.Length);
            foreach (var type in exception.Types)
            {
                if (type is not null)
                {
                    loaded.Add(type);
                }
            }

            return loaded;
        }
    }

    /// <summary>Returns the Windows DLL a method imports from, or null when it is not a native import of a DLL.</summary>
    /// <param name="method">The method to inspect.</param>
    /// <returns>The DLL name, or null.</returns>
    private static string? WindowsLibraryName(MethodInfo method)
    {
        var library = method.GetCustomAttribute<DllImportAttribute>()?.Value
            ?? method.GetCustomAttribute<LibraryImportAttribute>()?.LibraryName;
        return library?.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) == true ? library : null;
    }

    /// <summary>Checks whether a member is declared Windows-only by a SupportedOSPlatform attribute.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>true when the member is supported on Windows only.</returns>
    private static bool IsWindowsOnly(MemberInfo member)
    {
        foreach (var attribute in member.GetCustomAttributes<SupportedOSPlatformAttribute>())
        {
            if (attribute.PlatformName.StartsWith("windows", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
