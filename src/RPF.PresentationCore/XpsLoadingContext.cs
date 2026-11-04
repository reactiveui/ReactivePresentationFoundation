// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.IO;
using System.IO.Packaging;

namespace MS.Internal;

/// <summary>Enforces resource containment within the originating XPS package.</summary>
internal static class XpsLoadingContext
{
    /// <summary>The origin associated with the current asynchronous execution context.</summary>
    private static readonly AsyncLocal<Uri?> ActiveOrigin = new();

    /// <summary>Gets or sets the package origin of the current asynchronous XPS load.</summary>
    internal static Uri? ActivePackageUri
    {
        get => ActiveOrigin.Value;
        set => ActiveOrigin.Value = value;
    }

    /// <summary>Gets a value indicating whether an XPS load is active on this asynchronous flow.</summary>
    internal static bool IsActive => ActiveOrigin.Value is not null;

    /// <summary>Gets a value indicating whether package boundary restrictions are disabled.</summary>
    private static bool BoundaryRestrictionDisabled => BoundarySwitch.Read();

    /// <summary>Checks a resource against the current asynchronous XPS origin.</summary>
    /// <param name="uri">The resource location.</param>
    /// <returns>Whether the location is permitted.</returns>
    internal static bool IsUriAllowedInCurrentContext(Uri? uri) => IsUriAllowedAgainstPackage(ActiveOrigin.Value, uri);

    /// <summary>Checks a deferred resource against its captured XPS origin.</summary>
    /// <param name="xpsPackageOrigin">The captured package origin, or null outside XPS loading.</param>
    /// <param name="uri">The resource location.</param>
    /// <returns>Whether the location is permitted.</returns>
    internal static bool IsUriAllowedAgainstPackage(Uri? xpsPackageOrigin, Uri? uri) =>
        BoundaryRestrictionDisabled || xpsPackageOrigin is null || IsSamePackageUri(xpsPackageOrigin, uri);

    /// <summary>Checks a resource against its parent's package, falling back to the ambient origin for a missing parent.</summary>
    /// <param name="parentUri">The parent's base URI.</param>
    /// <param name="resolvedUri">The resource location.</param>
    /// <returns>Whether the location is permitted.</returns>
    internal static bool IsAllowedPackageRelativeUri(Uri? parentUri, Uri? resolvedUri)
    {
        if (BoundaryRestrictionDisabled)
        {
            return true;
        }

        if (resolvedUri is null)
        {
            return false;
        }

        if (IsXpsPackageContext(parentUri))
        {
            return parentUri is not null && IsSamePackageUri(parentUri, resolvedUri);
        }

        if (parentUri is not null || !IsActive)
        {
            return true;
        }

        var origin = ActiveOrigin.Value;
        return origin is null || IsSamePackageUri(origin, resolvedUri);
    }

    /// <summary>Throws when a resource violates the current XPS package boundary.</summary>
    /// <param name="parentUri">The parent's base URI.</param>
    /// <param name="resolvedUri">The resource location.</param>
    /// <exception cref="FileFormatException">The location is outside the allowed package.</exception>
    internal static void EnforcePackageRelativeUri(Uri? parentUri, Uri? resolvedUri)
    {
        if (IsAllowedPackageRelativeUri(parentUri, resolvedUri))
        {
            return;
        }

        throw new FileFormatException(
            "The URI references a resource outside the current XPS package. " +
            "External URIs (http, https, file, UNC, cross-package) are not permitted when loading XPS content.");
    }

    /// <summary>Identifies absolute pack URIs other than the application and site-of-origin authorities.</summary>
    /// <param name="uri">The location to examine.</param>
    /// <returns>Whether the location identifies an XPS package context.</returns>
    internal static bool IsXpsPackageContext(Uri? uri) =>
        uri?.IsAbsoluteUri == true && IsPackUri(uri) && !IsInternalAuthority(uri);

    /// <summary>Compares decoded package identities while allowing resources awaiting URI resolution.</summary>
    /// <param name="packageOrigin">The package origin.</param>
    /// <param name="uri">The resource location.</param>
    /// <returns>Whether the resource belongs to the origin package or remains unresolved.</returns>
    private static bool IsSamePackageUri(Uri packageOrigin, Uri? uri)
    {
        if (uri?.IsAbsoluteUri != true)
        {
            return true;
        }

        if (!IsPackUri(uri) || IsInternalAuthority(uri))
        {
            return false;
        }

        try
        {
            var resolvedPackage = PackUriHelper.GetPackageUri(uri);
            return resolvedPackage is not null && GetOriginPackage(packageOrigin)?.Equals(resolvedPackage) == true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (UriFormatException)
        {
            return false;
        }
    }

    /// <summary>Decodes a pack origin or retains a plain package URI.</summary>
    /// <param name="packageOrigin">The origin to decode.</param>
    /// <returns>The decoded package location.</returns>
    private static Uri GetOriginPackage(Uri packageOrigin)
    {
        try
        {
            return PackUriHelper.GetPackageUri(packageOrigin);
        }
        catch (ArgumentException)
        {
            return packageOrigin;
        }
    }

    /// <summary>Checks for the pack scheme without assuming its casing.</summary>
    /// <param name="uri">The absolute location.</param>
    /// <returns>Whether the location uses the pack scheme.</returns>
    private static bool IsPackUri(Uri uri) => string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies WPF authorities that do not refer to the current XPS package.</summary>
    /// <param name="uri">The absolute location.</param>
    /// <returns>Whether the authority is application or site-of-origin.</returns>
    private static bool IsInternalAuthority(Uri uri) =>
        uri.Authority.StartsWith("application:", StringComparison.OrdinalIgnoreCase) || uri.Authority.StartsWith("siteoforigin:", StringComparison.OrdinalIgnoreCase);

    /// <summary>Defers compatibility switch initialization until the first boundary check.</summary>
    private static class BoundarySwitch
    {
        /// <summary>Whether compatibility switch caching is disabled for testing.</summary>
        private static readonly bool DisableSwitchCaching;

        /// <summary>The cached switch: zero is unread, positive is enabled, negative is disabled.</summary>
        private static int _disableBoundaryRestriction;

        /// <summary>Initializes static members of the <see cref="BoundarySwitch"/> class.</summary>
        static BoundarySwitch() => DisableSwitchCaching = AppContext.TryGetSwitch("TestSwitch.LocalAppContext.DisableCaching", out var enabled) && enabled;

        /// <summary>Reads and caches the opt-out switch unless the test switch disabled caching.</summary>
        /// <returns>Whether package boundary restrictions are disabled.</returns>
        internal static bool Read()
        {
            if (DisableSwitchCaching)
            {
                return AppContext.TryGetSwitch("Switch.System.Windows.DisableXpsPackageBoundaryRestriction", out var enabled) && enabled;
            }

            var cached = Volatile.Read(ref _disableBoundaryRestriction);
            if (cached != 0)
            {
                return cached > 0;
            }

            var configured = AppContext.TryGetSwitch("Switch.System.Windows.DisableXpsPackageBoundaryRestriction", out var value) && value;
            var configuredValue = configured ? 1 : -1;
            var previous = Interlocked.CompareExchange(ref _disableBoundaryRestriction, configuredValue, 0);
            return (previous == 0 ? configuredValue : previous) > 0;
        }
    }
}
