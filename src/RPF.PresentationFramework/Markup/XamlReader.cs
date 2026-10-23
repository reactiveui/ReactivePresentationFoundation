// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Runtime.CompilerServices;
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Provides WPF-specific entry points for loading XAML node readers.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1432", Justification = "WPF exposes a public instantiable XamlReader class.")]
public class XamlReader
{
    /// <summary>Gets the shared schema context used to load WPF XAML.</summary>
    /// <returns>The shared WPF XAML schema context.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF exposes GetWpfSchemaContext as a public method.")]
    public static XamlSchemaContext GetWpfSchemaContext() => WpfSharedXamlSchemaContext.Instance;

    /// <summary>Loads XAML nodes from a reader and returns the created root object.</summary>
    /// <param name="reader">The XAML node reader.</param>
    /// <returns>The root object created from the reader.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reader"/> is <see langword="null"/>.</exception>
    public static object Load(System.Xaml.XamlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        object root;
        try
        {
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            root = WpfXamlLoader.Load(reader, null);
            if (root is Application application)
            {
                application.ApplicationMarkupBaseUri = Navigation.BaseUriHelper.BaseUri;
            }
        }
        catch (Exception exception)
        {
            Uri baseUri = (reader as IUriContext)?.BaseUri;
            if (PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, baseUri))
            {
                throw;
            }

            throw PresentationXamlErrors.Wrap(exception, null, baseUri);
        }

        return root;
    }
}
