// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies that WindowsBase and System.Xaml forward the WPF permission types to System.Security.Permissions.</summary>
public sealed class SecurityPermissionsForwardingTests
{
    /// <summary>The simple name of the assembly that defines the forwarded types.</summary>
    private const string PermissionsAssembly = "System.Security.Permissions";

    /// <summary>The namespace of the types forwarded from WindowsBase.</summary>
    private const string WindowsBaseNamespace = "System.Security.Permissions.";

    /// <summary>The full name of the type WPF's System.Xaml forwards to System.Security.Permissions.</summary>
    private const string XamlLoadPermissionName = "System.Xaml.Permissions.XamlLoadPermission";

    /// <summary>The types WPF's WindowsBase forwards to System.Security.Permissions.</summary>
    private static readonly string[] WindowsBaseTypes =
    [
        "MediaPermission",
        "MediaPermissionAttribute",
        "MediaPermissionAudio",
        "MediaPermissionImage",
        "MediaPermissionVideo",
        "WebBrowserPermission",
        "WebBrowserPermissionAttribute",
        "WebBrowserPermissionLevel",
    ];

    /// <summary>WindowsBase lists every permission type among its forwarded types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsBaseForwardsMediaAndWebBrowserPermissionTypes()
    {
        var forwarded = typeof(DependencyObject).Assembly.GetForwardedTypes();
        for (var i = 0; i < WindowsBaseTypes.Length; i++)
        {
            var fullName = WindowsBaseNamespace + WindowsBaseTypes[i];
            var type = FindByFullName(forwarded, fullName);
            await Assert.That(type).IsNotNull();
            await Assert.That(type!.Assembly.GetName().Name).IsEqualTo(PermissionsAssembly);
        }
    }

    /// <summary>System.Xaml lists the load permission among its forwarded types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemXamlForwardsXamlLoadPermission()
    {
        var forwarded = typeof(System.Xaml.XamlReader).Assembly.GetForwardedTypes();
        var type = FindByFullName(forwarded, XamlLoadPermissionName);
        await Assert.That(type).IsNotNull();
        await Assert.That(type!.Assembly.GetName().Name).IsEqualTo(PermissionsAssembly);
    }

    /// <summary>An assembly-qualified name that names WindowsBase resolves each permission type through the forwarder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsBaseQualifiedNamesResolveThroughTheForwarder()
    {
        var windowsBase = typeof(DependencyObject).Assembly.GetName().Name;
        for (var i = 0; i < WindowsBaseTypes.Length; i++)
        {
            var type = Type.GetType($"{WindowsBaseNamespace}{WindowsBaseTypes[i]}, {windowsBase}", throwOnError: false);
            await Assert.That(type).IsNotNull();
            await Assert.That(type!.Assembly.GetName().Name).IsEqualTo(PermissionsAssembly);
        }
    }

    /// <summary>An assembly-qualified name that names System.Xaml resolves the load permission through the forwarder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemXamlQualifiedNameResolvesThroughTheForwarder()
    {
        var xaml = typeof(System.Xaml.XamlReader).Assembly.GetName().Name;
        var type = Type.GetType($"{XamlLoadPermissionName}, {xaml}", throwOnError: false);
        await Assert.That(type).IsNotNull();
        await Assert.That(type!.Assembly.GetName().Name).IsEqualTo(PermissionsAssembly);
    }

    /// <summary>Finds a type by its full name in a list of forwarded types.</summary>
    /// <param name="types">The forwarded types.</param>
    /// <param name="fullName">The full type name to find.</param>
    /// <returns>The matching type, or <see langword="null"/>.</returns>
    private static Type? FindByFullName(Type[] types, string fullName)
    {
        for (var i = 0; i < types.Length; i++)
        {
            if (string.Equals(types[i].FullName, fullName, StringComparison.Ordinal))
            {
                return types[i];
            }
        }

        return null;
    }
}
