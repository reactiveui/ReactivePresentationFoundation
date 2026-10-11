// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf DeferrableContent.cs at main.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows;

/// <summary>Stores binary XAML content for deferred loading in a resource dictionary.</summary>
[TypeConverter(typeof(DeferrableContentConverter))]
public class DeferrableContent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContent"/> class.</summary>
    /// <param name="stream">The stream containing the deferred content.</param>
    /// <param name="schemaContext">The schema context used to load the content.</param>
    /// <param name="objectWriterFactory">The object writer factory for the load operation.</param>
    /// <param name="serviceProvider">The service provider for the load operation.</param>
    /// <param name="rootObject">The root object associated with the content.</param>
    internal DeferrableContent(
        Stream stream,
        Baml2006SchemaContext schemaContext,
        IXamlObjectWriterFactory objectWriterFactory,
        IServiceProvider serviceProvider,
        object rootObject)
    {
        ObjectWriterParentSettings = objectWriterFactory.GetParentSettings();

        bool assemblyTargetsFramework2 = false;

        // LocalAssembly can be null when it was not specified in XamlReaderSettings.
        if (schemaContext.LocalAssembly is { } localAssembly)
        {
            assemblyTargetsFramework2 = localAssembly.ImageRuntimeVersion.StartsWith("v2", StringComparison.Ordinal);
        }

        // Preserve the older MarkupExtension resource behavior for v2-targeted assemblies.
        if (assemblyTargetsFramework2)
        {
            ObjectWriterParentSettings.SkipProvideValueOnRoot = true;
        }

        Stream = stream;
        SchemaContext = schemaContext;
        ObjectWriterFactory = objectWriterFactory;
        ServiceProvider = serviceProvider;
        RootObject = rootObject;
    }

    /// <summary>Gets the stream containing the deferred content.</summary>
    internal Stream Stream { get; }

    /// <summary>Gets the schema context used to load the deferred content.</summary>
    internal Baml2006SchemaContext SchemaContext { get; }

    /// <summary>Gets the object writer factory used to load the deferred content.</summary>
    internal IXamlObjectWriterFactory ObjectWriterFactory { get; }

    /// <summary>Gets the parent settings captured from the object writer factory.</summary>
    internal XamlObjectWriterSettings ObjectWriterParentSettings { get; }

    /// <summary>Gets the root object associated with the deferred content.</summary>
    internal object RootObject { get; }

    /// <summary>Gets the service provider captured for the current deferred load operation.</summary>
    /// <remarks>The provider is not guaranteed to remain valid outside DeferringContentLoader.Load.</remarks>
    internal IServiceProvider ServiceProvider { get; }
}
