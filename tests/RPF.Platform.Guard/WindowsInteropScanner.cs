// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard;

/// <summary>
/// Finds native interop with Windows libraries whose declaration carries no Windows platform attribute. Interop is a
/// DLL import, a NativeLibrary load or lookup, or a Marshal function-pointer conversion.
/// </summary>
internal static class WindowsInteropScanner
{
    /// <summary>The members declared directly on a type, of every visibility and kind.</summary>
    private const BindingFlags DeclaredMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Lists each member that makes native interop and is neither on a Windows-only type nor marked Windows-only itself.</summary>
    /// <param name="types">The types to scan, including nested types.</param>
    /// <returns>The unguarded members as Type.Member names, in scan order.</returns>
    internal static IReadOnlyList<string> FindUnguardedWindowsImports(IEnumerable<Type> types)
    {
        var findings = new List<string>();
        foreach (var type in types)
        {
            var typeIsWindowsOnly = IsWindowsOnly(type);
            foreach (var member in ConstructorsAndMethodsOf(type))
            {
                if (!typeIsWindowsOnly && !IsWindowsOnly(member) && IsNativeInterop(member))
                {
                    findings.Add($"{type.FullName}.{member.Name}");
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

    /// <summary>Lists the constructors, including the static constructor, and the methods declared directly on a type.</summary>
    /// <param name="type">The type to list.</param>
    /// <returns>The members whose bodies can make native calls.</returns>
    private static List<MethodBase> ConstructorsAndMethodsOf(Type type) =>
        [.. type.GetConstructors(DeclaredMembers), .. type.GetMethods(DeclaredMembers)];

    /// <summary>Checks whether a member reaches native interop, through a DLL import or a call that loads or marshals.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>true when the member imports a Windows library or calls a native loader or marshaller.</returns>
    private static bool IsNativeInterop(MethodBase member) =>
        WindowsLibraryName(member) is not null || NativeInteropCallScanner.CallsNativeInterop(member);

    /// <summary>Returns the Windows DLL a member imports from, or null when it is not a DLL import of one.</summary>
    /// <param name="method">The member to inspect.</param>
    /// <returns>The DLL name, or null.</returns>
    private static string? WindowsLibraryName(MethodBase method)
    {
        var library = method.GetCustomAttribute<DllImportAttribute>()?.Value
            ?? method.GetCustomAttribute<LibraryImportAttribute>()?.LibraryName;
        return library is not null && IsWindowsLibrary(library) ? library : null;
    }

    /// <summary>Checks whether a library name can name a Windows DLL: either it ends in .dll, or it has no extension and the loader appends one.</summary>
    /// <param name="library">The library name from a DLL import.</param>
    /// <returns>true when the name can refer to a Windows DLL.</returns>
    private static bool IsWindowsLibrary(string library) =>
        library.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || !Path.HasExtension(library);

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
