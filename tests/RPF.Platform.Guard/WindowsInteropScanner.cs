// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Frozen;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RPF.Platform.Guard;

/// <summary>
/// Finds native interop with Windows libraries whose declaration carries no Windows platform attribute. Interop is a
/// DLL import, a NativeLibrary load or lookup, or a Marshal function-pointer conversion. Interop declared for other platforms
/// only is accepted, unless it names a Windows module outright.
/// </summary>
internal static class WindowsInteropScanner
{
    /// <summary>The members declared directly on a type, of every visibility and kind.</summary>
    private const BindingFlags DeclaredMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>The directory suffix of a macOS framework, whose library is named without an extension.</summary>
    private const string FrameworkDirectory = ".framework/";

    /// <summary>The characters that separate directories in a library path.</summary>
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <summary>The extensions of Windows portable executables, which the loader names as modules.</summary>
    private static readonly FrozenSet<string> WindowsImageExtensions =
        new[] { ".dll", ".drv", ".exe", ".ocx", ".cpl", ".sys", ".ax", ".acm", ".scr", ".tsp" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The base names of libraries that are known to be non-Windows when they carry no extension. Windows resolves an extensionless
    /// name by adding .dll, so every other extensionless name is treated as a Windows module.
    /// </summary>
    private static readonly FrozenSet<string> NonWindowsModules = new[]
    {
        "__Internal", "libc", "libc++", "libdl", "libgcc_s", "libm", "libobjc", "libpthread", "librt", "libstdc++", "libSystem",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Lists each member that makes native interop and is neither Windows-only, nor unsupported on Windows, nor generated from a Windows-only member. A containing type counts too.</summary>
    /// <param name="types">The types to scan, including nested types.</param>
    /// <returns>The unguarded members as Type.Member names, in scan order.</returns>
    internal static IReadOnlyList<string> FindUnguardedWindowsImports(IEnumerable<Type> types)
    {
        var findings = new List<string>();
        foreach (var type in types)
        {
            foreach (var member in ConstructorsAndMethodsOf(type))
            {
                if (!IsWindowsScoped(member) && IsNativeInterop(member) && !IsOtherPlatformInterop(member))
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

    /// <summary>
    /// Checks whether a library name can name a Windows module. A Windows image extension or an API-set name does. A name
    /// without an extension does too, unless it is a known non-Windows library such as libc. An empty or white-space base
    /// name, such as an empty name or one that ends in a separator, names no module, so it is not Windows. A library inside a
    /// macOS framework is not Windows either.
    /// </summary>
    /// <param name="library">The library name from a DLL import.</param>
    /// <returns>true when the name can refer to a Windows module.</returns>
    internal static bool IsWindowsLibrary(string library)
    {
        var name = library[(library.LastIndexOfAny(PathSeparators) + 1)..];
        if (string.IsNullOrWhiteSpace(name) || library.Contains(FrameworkDirectory, StringComparison.Ordinal))
        {
            return false;
        }

        return NamesWindowsModule(name) || (Path.GetExtension(name).Length == 0 && !NonWindowsModules.Contains(name));
    }

    /// <summary>Checks whether a base name carries a Windows image extension or an API-set prefix, so it can name nothing but a Windows module.</summary>
    /// <param name="name">The library name without its directories.</param>
    /// <returns>true when the name is a Windows module name.</returns>
    private static bool NamesWindowsModule(string name) =>
        name.StartsWith("api-ms-win-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("ext-ms-win-", StringComparison.OrdinalIgnoreCase)
        || WindowsImageExtensions.Contains(Path.GetExtension(name));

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

    /// <summary>Checks whether interop belongs to other platforms: a declaration rules Windows out, and the library is not named as a Windows module.</summary>
    /// <param name="member">The member that makes native interop.</param>
    /// <returns>true when the interop is never Windows interop.</returns>
    private static bool IsOtherPlatformInterop(MethodBase member)
    {
        if (WindowsLibraryName(member) is { } library && NamesWindowsModule(library[(library.LastIndexOfAny(PathSeparators) + 1)..]))
        {
            return false;
        }

        for (MemberInfo? scope = member; scope is not null; scope = scope.DeclaringType)
        {
            if (ExcludesWindows(scope))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a declaration names Windows as unsupported, or names supported platforms without Windows.</summary>
    /// <param name="member">The member or type to inspect.</param>
    /// <returns>true when the declaration rules Windows out.</returns>
    private static bool ExcludesWindows(MemberInfo member)
    {
        foreach (var attribute in member.GetCustomAttributes<UnsupportedOSPlatformAttribute>())
        {
            if (attribute.PlatformName.Equals("windows", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return member.IsDefined(typeof(SupportedOSPlatformAttribute)) && !IsWindowsOnly(member);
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

    /// <summary>Checks whether a member is Windows-only through its own declaration, a containing type, or the source member a compiler-generated member was made from.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>true when the member is only reachable on Windows.</returns>
    private static bool IsWindowsScoped(MethodBase member)
    {
        if (IsWindowsOnlyScope(member))
        {
            return true;
        }

        var declaringType = member.DeclaringType;
        var owner = CompilerOwnerName(member.Name) ?? (declaringType is null ? null : CompilerOwnerName(declaringType.Name));
        return owner is not null && declaringType is not null && IsWindowsOnlySource(SourceTypeOf(declaringType), owner);
    }

    /// <summary>Checks whether a member is Windows-only through its own declaration or any type that contains it.</summary>
    /// <param name="member">The member to inspect.</param>
    /// <returns>true when the member or a containing type is supported on Windows only.</returns>
    private static bool IsWindowsOnlyScope(MemberInfo member) => IsWindowsOnlyType(member.DeclaringType) || IsWindowsOnly(member);

    /// <summary>Checks whether a type, or any type that contains it, is supported on Windows only.</summary>
    /// <param name="type">The type to inspect, which may be null for a member without a declaring type.</param>
    /// <returns>true when the type or a containing type is supported on Windows only.</returns>
    private static bool IsWindowsOnlyType(Type? type)
    {
        for (var current = type; current is not null; current = current.DeclaringType)
        {
            if (IsWindowsOnly(current))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether every declared member of a source type with a name is Windows-only, so a compiler-generated member made from it is too.</summary>
    /// <param name="source">The source type that declares the members.</param>
    /// <param name="name">The source member name.</param>
    /// <returns>true when at least one member has the name and each member with the name is Windows-only.</returns>
    private static bool IsWindowsOnlySource(Type source, string name)
    {
        // A compiler name does not say which overload produced the member, so every overload must be Windows-only.
        var found = false;
        foreach (var candidate in ConstructorsAndMethodsOf(source))
        {
            if (candidate.Name != name)
            {
                continue;
            }

            if (!IsWindowsOnlyScope(candidate))
            {
                return false;
            }

            found = true;
        }

        return found;
    }

    /// <summary>Returns the source type that a compiler-generated type was made inside, which is its nearest enclosing type that is not compiler-generated.</summary>
    /// <param name="type">The type to resolve.</param>
    /// <returns>The source type.</returns>
    private static Type SourceTypeOf(Type type)
    {
        var source = type;
        while (source.Name.StartsWith('<') && source.DeclaringType is { } outer)
        {
            source = outer;
        }

        return source;
    }

    /// <summary>Returns the source member that a compiler-generated name was made from, such as F for a lambda named &lt;F&gt;b__0_0.</summary>
    /// <param name="name">The member or type name.</param>
    /// <returns>The source member name, or null when the name is not compiler-generated.</returns>
    private static string? CompilerOwnerName(string name)
    {
        if (name.Length == 0 || name[0] != '<')
        {
            return null;
        }

        var depth = 0;
        for (var index = 0; index < name.Length; index++)
        {
            if (name[index] == '<')
            {
                depth++;
            }
            else if (name[index] == '>')
            {
                depth--;
                if (depth == 0)
                {
                    var inner = name[1..index];
                    return inner.Length == 0 ? null : CompilerOwnerName(inner) ?? inner;
                }
            }
        }

        return null;
    }
}
