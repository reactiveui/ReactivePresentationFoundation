// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation;

/// <summary>
/// The registry of compiled XAML roots. The RPF XAML compiler registers a factory
/// and an initializer for every compiled root (<c>Page</c>, <c>PageFunction</c>, <c>UserControl</c>, <c>FlowDocument</c>, <c>Window</c> and any
/// other root with an <c>x:Class</c>) under the component URI of its XAML file, in the generated initialization of the application, where it also registers its windows.
/// A referenced library registers its own roots by calling <see cref="Register"/>. Navigation, <c>Application.StartupUri</c> and
/// <c>Application.LoadComponent</c> use the registry in place of reflection, so it works in a Native AOT application.
/// </summary>
/// <remarks>
/// This is an RPF extension. A root is registered under the resource path of its XAML file, for example <c>Pages/Start.xaml</c>, in
/// the assembly that holds it; the URIs <c>Pages/Start.xaml</c>, <c>/Pages/Start.xaml</c>, <c>pack://application:,,,/Pages/Start.xaml</c> and
/// <c>/Assembly;component/Pages/Start.xaml</c> all find it. Names compare without regard to case and a <c>.baml</c> extension counts as <c>.xaml</c>.
/// </remarks>
public static class CompiledRoots
{
    /// <summary>The separator between an assembly name and its resource path in a registry key.</summary>
    private const char KeySeparator = '|';

    /// <summary>The marker that separates the assembly from the resource path in a component URI.</summary>
    private const string ComponentMarker = ";component/";

    /// <summary>The extension of compiled XAML.</summary>
    private const string BamlExtension = ".baml";

    /// <summary>The extension of XAML.</summary>
    private const string XamlExtension = ".xaml";

    /// <summary>Guards the registrations.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The registrations by assembly and resource path.</summary>
    private static readonly Dictionary<string, Registration> ByKey = [with(comparer: StringComparer.OrdinalIgnoreCase)];

    /// <summary>The registrations by resource path alone, the first registration of a path wins.</summary>
    private static readonly Dictionary<string, Registration> ByPath = [with(comparer: StringComparer.OrdinalIgnoreCase)];

    /// <summary>Registers the factory and the initializer of a compiled root.</summary>
    /// <param name="assemblyName">The simple name of the assembly that holds the root.</param>
    /// <param name="resourcePath">The resource path of the XAML file inside the assembly, for example <c>Pages/Start.xaml</c>.</param>
    /// <param name="factory">Creates the root, filled from its compiled markup.</param>
    /// <param name="initializer">Fills an existing instance of the root from its compiled markup.</param>
    public static void Register(string assemblyName, string resourcePath, Func<object> factory, Action<object> initializer)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);
        ArgumentException.ThrowIfNullOrEmpty(resourcePath);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(initializer);
        var path = NormalizePath(resourcePath);
        Registration registration = new(factory, initializer);
        lock (Gate)
        {
            ByKey[assemblyName + KeySeparator + path] = registration;
            _ = ByPath.TryAdd(path, registration);
        }
    }

    /// <summary>Splits a component or application resource locator into its assembly name and resource path.</summary>
    /// <param name="locator">The path of the locator, with or without a leading slash.</param>
    /// <param name="assemblyName">The assembly name, or null for the resource assembly of the application.</param>
    /// <returns>The resource path.</returns>
    internal static string SplitLocator(string locator, out string? assemblyName)
    {
        var path = Uri.UnescapeDataString(locator).Replace('\\', '/').TrimStart('/');
        assemblyName = null;
        var marker = path.IndexOf(ComponentMarker, StringComparison.OrdinalIgnoreCase);
        if (marker < 0)
        {
            return path;
        }

        var assembly = path[..marker];
        var versionStart = assembly.IndexOf(';', StringComparison.Ordinal);
        assemblyName = versionStart < 0 ? assembly : assembly[..versionStart];
        return path[(marker + ComponentMarker.Length)..];
    }

    /// <summary>Creates a compiled root.</summary>
    /// <param name="assemblyName">The assembly name, or null for the resource assembly of the application.</param>
    /// <param name="path">The resource path.</param>
    /// <param name="root">The new root.</param>
    /// <returns><see langword="true"/> when a root is registered under the path.</returns>
    internal static bool TryCreate(string? assemblyName, string path, out object? root)
    {
        if (TryFind(assemblyName, path, out var registration))
        {
            root = registration!.Factory();
            return true;
        }

        root = null;
        return false;
    }

    /// <summary>Fills an existing component from its registered compiled markup.</summary>
    /// <param name="component">The component.</param>
    /// <param name="assemblyName">The assembly name, or null for the resource assembly of the application.</param>
    /// <param name="path">The resource path.</param>
    /// <returns><see langword="true"/> when the path is registered.</returns>
    internal static bool TryInitialize(object component, string? assemblyName, string path)
    {
        if (!TryFind(assemblyName, path, out var registration))
        {
            return false;
        }

        registration!.Initializer(component);
        return true;
    }

    /// <summary>Gets whether a compiled root is registered under a path.</summary>
    /// <param name="assemblyName">The assembly name, or null for the resource assembly of the application.</param>
    /// <param name="path">The resource path.</param>
    /// <returns><see langword="true"/> when a root is registered.</returns>
    internal static bool Contains(string? assemblyName, string path) => TryFind(assemblyName, path, out _);

    /// <summary>Normalizes a resource path for the registry.</summary>
    /// <param name="path">The resource path.</param>
    /// <returns>The path with forward slashes, without a leading slash and with a XAML extension.</returns>
    private static string NormalizePath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimStart('/');
        return normalized.EndsWith(BamlExtension, StringComparison.OrdinalIgnoreCase)
            ? string.Concat(normalized.AsSpan(0, normalized.Length - BamlExtension.Length), XamlExtension)
            : normalized;
    }

    /// <summary>Finds a registration.</summary>
    /// <param name="assemblyName">The assembly name, or null for the resource assembly of the application.</param>
    /// <param name="path">The resource path.</param>
    /// <param name="registration">The registration.</param>
    /// <returns><see langword="true"/> when found.</returns>
    private static bool TryFind(string? assemblyName, string path, out Registration? registration)
    {
        var normalized = NormalizePath(path);
        return TryLookup(assemblyName, normalized, out registration);
    }

    /// <summary>Looks a path up without loading assemblies.</summary>
    /// <param name="assemblyName">The assembly name, or null for any assembly.</param>
    /// <param name="normalized">The normalized resource path.</param>
    /// <param name="registration">The registration.</param>
    /// <returns><see langword="true"/> when found.</returns>
    private static bool TryLookup(string? assemblyName, string normalized, out Registration? registration)
    {
        lock (Gate)
        {
            if (assemblyName is not null)
            {
                return ByKey.TryGetValue(assemblyName + KeySeparator + normalized, out registration);
            }

            var resourceAssembly = System.Windows.Navigation.BaseUriHelper.ResourceAssembly?.GetName().Name;
            if (resourceAssembly is not null && ByKey.TryGetValue(resourceAssembly + KeySeparator + normalized, out registration))
            {
                return true;
            }

            return ByPath.TryGetValue(normalized, out registration);
        }
    }

    /// <summary>The factory and initializer of a compiled root.</summary>
    /// <param name="Factory">Creates the root.</param>
    /// <param name="Initializer">Fills an existing instance.</param>
    private sealed record Registration(Func<object> Factory, Action<object> Initializer);
}
