// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Collections;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Loads XAML nodes into WPF objects while maintaining WPF-specific node state.</summary>
internal static class WpfXamlLoader
{
    /// <summary>Loads all nodes from a reader and returns the created root object.</summary>
    /// <param name="reader">The XAML node reader.</param>
    /// <param name="baseUri">The URI used to resolve relative references.</param>
    /// <param name="isUnsafe">Whether the trusted caller supplied restrictive nodes.</param>
    /// <returns>The root object created by the object writer.</returns>
    internal static object Load(System.Xaml.XamlReader reader, Uri baseUri, bool isUnsafe = false) => Load(reader, false, baseUri, isUnsafe);

    /// <summary>Loads all nodes from a reader and returns the created root object.</summary>
    /// <param name="reader">The XAML node reader.</param>
    /// <param name="skipJournaledProperties">Whether to skip journaled dependency properties.</param>
    /// <param name="baseUri">The URI used to resolve relative references.</param>
    /// <param name="isUnsafe">Whether dictionaries must retain restrictive source provenance.</param>
    /// <returns>The root object created by the object writer.</returns>
    internal static object Load(System.Xaml.XamlReader reader, bool skipJournaledProperties, Uri baseUri, bool isUnsafe = false)
    {
        WpfXamlLoaderState state = new(reader, null, skipJournaledProperties, isUnsafe);
        object result;
        try
        {
            state.TransformAllNodes();

            state.Writer.Close();
            result = state.Writer.Result;
        }
        catch (Exception exception) when (PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, baseUri))
        {
            throw;
        }
        catch (Exception exception)
        {
            throw PresentationXamlErrors.Wrap(exception, state.LineInfo, baseUri);
        }

        EnsureXmlNamespaceMaps(result, reader.SchemaContext);
        return result;
    }

    /// <summary>Creates the final XML namespace map property on a dependency object root.</summary>
    /// <param name="rootObject">The loaded root object.</param>
    /// <param name="schemaContext">The schema context used to resolve the XAML types.</param>
    internal static void EnsureXmlNamespaceMaps(object rootObject, XamlSchemaContext schemaContext)
    {
        if (rootObject is not DependencyObject dependencyObject)
        {
            return;
        }

        Hashtable maps = XamlTypeMapper.GetNamespaceMapHashList(schemaContext);
        dependencyObject.SetValue(XmlAttributeProperties.XmlNamespaceMapsProperty, maps);
    }
}
