// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Xaml;
using XamlReader = System.Xaml.XamlReader;

namespace System.Windows;

#nullable disable annotations

/// <summary>Captures deferred template XAML together with its enclosing writer context.</summary>
public class TemplateContentLoader : XamlDeferringLoader
{
    /// <summary>Initializes a new instance of the <see cref="TemplateContentLoader"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public TemplateContentLoader()
    {
    }

    /// <summary>Captures the template nodes without constructing their object graph.</summary>
    /// <param name="xamlReader">The reader supplying deferred XAML nodes.</param>
    /// <param name="serviceProvider">The enclosing object writer's services.</param>
    /// <returns>The captured template content.</returns>
    public override object Load(XamlReader xamlReader, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(xamlReader);
        var factory = serviceProvider.GetService(typeof(IXamlObjectWriterFactory)) as IXamlObjectWriterFactory
            ?? throw new InvalidOperationException(
                "Deferring loader 'TemplateContentLoader' requires that 'IXamlObjectWriterFactory' be implemented in the IServiceProvider.");
        return new TemplateContent(xamlReader, factory);
    }

    /// <summary>Reports that template content does not support deferred serialization.</summary>
    /// <param name="value">The value to serialize.</param>
    /// <param name="serviceProvider">The serialization services.</param>
    /// <returns>A reader, if serialization were supported.</returns>
    /// <exception cref="NotSupportedException">Template content does not support saving.</exception>
    public override XamlReader Save(object value, IServiceProvider serviceProvider) =>
        throw new NotSupportedException("Deferring loader 'TemplateContentLoader' does not support the Save operation.");
}
