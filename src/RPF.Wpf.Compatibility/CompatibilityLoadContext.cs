// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Wpf.Compatibility;

/// <summary>Resolves the application closure while keeping platform facades isolated.</summary>
/// <remarks>The type is marked as a whole, because it overrides <see cref="AssemblyLoadContext.Load(AssemblyName)"/>, which cannot carry the attribute itself.</remarks>
/// <param name="applicationPath">The application assembly path.</param>
[RequiresUnreferencedCode("The context loads the application and its dependencies by path, so trimming and Native AOT cannot keep what they use.")]
internal sealed class CompatibilityLoadContext(string applicationPath) : AssemblyLoadContext
{
    /// <summary>Resolves application dependencies.</summary>
    private readonly AssemblyDependencyResolver _resolver = new(applicationPath);

    /// <summary>Stores the application directory.</summary>
    private readonly string _directory = Path.GetDirectoryName(applicationPath) ?? throw new ArgumentException("Application path has no directory.", nameof(applicationPath));

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name;
        if (name is null)
        {
            return null;
        }

        if (name.StartsWith("ReactiveUI.Primitives", StringComparison.Ordinal))
        {
            return Default.LoadFromAssemblyName(assemblyName);
        }

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        if (IsPortableRuntime(name))
        {
            var candidate = Path.Combine(_directory, $"{name}.dll");
            path = (File.Exists(candidate) ? candidate : path)
                ?? throw new FileNotFoundException("The portable WPF runtime dependency is missing.", $"{name}.dll");
        }

        if (string.Equals(name, "System.Windows.Extensions", StringComparison.OrdinalIgnoreCase))
        {
            ExtensionsOwnerPolicy.Verify(applicationPath, path!, assemblyName);
        }

        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? 0 : LoadUnmanagedDllFromPath(path);
    }

    /// <summary>Identifies dependencies that must never bind to Microsoft WPF.</summary>
    /// <param name="name">The assembly name.</param>
    /// <returns>Whether this is a portable runtime dependency.</returns>
    private static bool IsPortableRuntime(string name) =>
        name is "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Xaml" or "System.Windows.Controls.Ribbon" or "System.Windows.Input.Manipulations" ||
        IsPortableContractOwner(name) ||
        name.StartsWith("RPF.", StringComparison.Ordinal);

    /// <summary>Identifies contract owners whose assembly names use case-insensitive binding.</summary>
    /// <param name="name">The requested assembly name.</param>
    /// <returns>Whether the name requires a portable contract assembly.</returns>
    private static bool IsPortableContractOwner(string name) =>
        IsPortableThemeOwner(name) ||
        string.Equals(name, "UIAutomationTypes", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "UIAutomationClient", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "UIAutomationProvider", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "ReachFramework", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "System.Printing", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "System.Windows.Extensions", StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies the exact theme owners using case-insensitive assembly binding.</summary>
    /// <param name="name">The requested assembly name.</param>
    /// <returns>Whether the name requires a portable theme assembly.</returns>
    private static bool IsPortableThemeOwner(string name) =>
        string.Equals(name, "PresentationFramework.Aero", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.Aero2", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.AeroLite", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.Classic", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.Luna", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.Royale", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PresentationFramework.Fluent", StringComparison.OrdinalIgnoreCase);
}
