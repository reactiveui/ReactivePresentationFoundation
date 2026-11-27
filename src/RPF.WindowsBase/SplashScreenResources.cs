// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d (WindowsBase SplashScreen.cs, MS.Internal.ReflectionUtils and MS.Internal.ResourceIDHelper).
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Resources;

namespace System.Windows;

/// <summary>Reads the image resources of a splash screen from the generated resources of an assembly.</summary>
internal static class SplashScreenResources
{
    /// <summary>The text between the assembly name and the lower-case relative path in the manifest resource name that the RPF SDK gives a splash screen image.</summary>
    internal const string SplashResourceInfix = ".splash.";

    /// <summary>The base that relative resource paths are resolved against.</summary>
    private static readonly Uri BaseUri = new("http://foo/");

    /// <summary>Supplies the resource streams of a splash screen.</summary>
    internal interface IProvider
    {
        /// <summary>Opens a resource.</summary>
        /// <param name="resourceName">The resource name.</param>
        /// <param name="culture">The UI culture that selects a localized resource.</param>
        /// <returns>The resource stream, or null when no resource with that name exists.</returns>
        Stream? GetStream(string resourceName, CultureInfo culture);

        /// <summary>Releases the resource sets that the provider has cached.</summary>
        void ReleaseAllResources();
    }

    /// <summary>Creates the provider that reads the <c>.g.resources</c> manifest of an assembly.</summary>
    /// <param name="resourceAssembly">The assembly whose generated resources hold the image.</param>
    /// <returns>The provider.</returns>
    internal static IProvider CreateForAssembly(Assembly resourceAssembly) => new ResourceManagerProvider(resourceAssembly);

    /// <summary>Converts a relative path, such as <c>images/splash.png</c>, into the identifier of a generated resource.</summary>
    /// <param name="relativePath">The relative path.</param>
    /// <returns>The lower-case resource identifier, or an empty string when the path lies outside the base.</returns>
    internal static string ResourceIdFromRelativePath(string relativePath)
    {
        // A fragment character would otherwise be treated as the start of a fragment when the path is resolved.
        var sourceUri = new Uri(BaseUri, relativePath.Replace("#", "%23", StringComparison.Ordinal));
        return ResourceIdFromUri(BaseUri, sourceUri);
    }

    /// <summary>Returns the simple name of an assembly display name, which prefixes its generated resource manifest.</summary>
    /// <param name="displayName">The assembly display name, which may be null or empty.</param>
    /// <returns>The simple name, or an empty string when the name is missing or cannot be parsed.</returns>
    internal static string GetSimpleName(string? displayName)
    {
        if (string.IsNullOrEmpty(displayName))
        {
            return string.Empty;
        }

        // An escaped character needs the full display-name parser, which unescapes the simple name.
        if (displayName.Contains('\\'))
        {
            return AssemblyNameInfo.TryParse(displayName, out var info) ? info.Name : string.Empty;
        }

        var separator = displayName.IndexOf(',');
        return separator < 0 ? displayName : displayName[..separator];
    }

    /// <summary>Extracts the resource identifier of a URI that lies under the base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    /// <param name="sourceUri">The URI to convert.</param>
    /// <returns>The lower-case path below the base, or an empty string when the URI is not under the base.</returns>
    private static string ResourceIdFromUri(Uri baseUri, Uri sourceUri)
    {
        if (!baseUri.IsAbsoluteUri || !sourceUri.IsAbsoluteUri)
        {
            return string.Empty;
        }

        if (baseUri.Scheme != sourceUri.Scheme || baseUri.Host != sourceUri.Host)
        {
            return string.Empty;
        }

        var basePath = baseUri.GetComponents(UriComponents.Path, UriFormat.UriEscaped).ToLowerInvariant();
        var sourcePath = sourceUri.GetComponents(UriComponents.Path, UriFormat.UriEscaped).ToLowerInvariant();
        return sourcePath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase)
            ? sourcePath[basePath.Length..]
            : string.Empty;
    }

    /// <summary>Reads resources through the <see cref="ResourceManager"/> of an assembly.</summary>
    private sealed class ResourceManagerProvider : IProvider
    {
        /// <summary>The assembly that holds the resources.</summary>
        private readonly Assembly _assembly;

        /// <summary>The prefix of the manifest resource names that the RPF SDK gives the images of <c>SplashScreen</c> build items.</summary>
        private readonly string _splashPrefix;

        /// <summary>The resource manager for the assembly's generated resources.</summary>
        private readonly ResourceManager _resourceManager;

        /// <summary>Initializes a new instance of the <see cref="ResourceManagerProvider"/> class.</summary>
        /// <param name="resourceAssembly">The assembly whose generated resources hold the image.</param>
        public ResourceManagerProvider(Assembly resourceAssembly)
        {
            var simpleName = GetSimpleName(resourceAssembly.FullName);
            _assembly = resourceAssembly;
            _splashPrefix = $"{simpleName}{SplashResourceInfix}";
            _resourceManager = new($"{simpleName}.g", resourceAssembly);
        }

        /// <inheritdoc/>
        public Stream? GetStream(string resourceName, CultureInfo culture) =>
            _assembly.GetManifestResourceStream(_splashPrefix + resourceName) ?? _resourceManager.GetStream(resourceName, culture);

        /// <inheritdoc/>
        public void ReleaseAllResources() => _resourceManager.ReleaseAllResources();
    }
}
