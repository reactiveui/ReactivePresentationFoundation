// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Compatibility;

/// <summary>Runs an application from a macOS application bundle in the default load context.</summary>
/// <remarks>
/// A bundle starts without the .NET host, which <see cref="AssemblyDependencyResolver"/> needs. It holds the portable assemblies only, so the
/// default context already binds the WPF names to them. A second context would also load a second copy of the Objective-C types.
/// </remarks>
internal static class MacBundleContext
{
    /// <summary>The bundle directory with the managed assemblies.</summary>
    private const string AssemblyDirectory = "/Contents/MonoBundle/";

    /// <summary>Whether the fallback for newer references is installed.</summary>
    private static int _installed;

    /// <summary>Checks whether an assembly lies in a macOS application bundle.</summary>
    /// <param name="applicationPath">The full path of the application assembly. A bundle for two architectures keeps it in a directory for each of them.</param>
    /// <returns>Whether the application runs from a bundle.</returns>
    internal static bool Contains(string applicationPath) =>
        OperatingSystem.IsMacOS() && applicationPath.Contains(AssemblyDirectory, StringComparison.Ordinal);

    /// <summary>Gets the default context, which also accepts references to another version of a bundled assembly.</summary>
    /// <returns>The default context.</returns>
    internal static AssemblyLoadContext Get()
    {
        if (Interlocked.Exchange(ref _installed, 1) == 0)
        {
            AssemblyLoadContext.Default.Resolving += Resolve;
        }

        return AssemblyLoadContext.Default;
    }

    /// <summary>Finds an assembly of the bundle by its name alone, as the compatibility context does.</summary>
    /// <param name="context">The context that did not find the assembly.</param>
    /// <param name="name">The requested assembly.</param>
    /// <returns>The bundled assembly, or null.</returns>
    private static Assembly? Resolve(AssemblyLoadContext context, AssemblyName name)
    {
        // The second request has no version, so a missing assembly ends here.
        if (name.Name is null || name.Version is null || !string.IsNullOrEmpty(name.CultureName))
        {
            return null;
        }

        try
        {
            return context.LoadFromAssemblyName(new(name.Name));
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
