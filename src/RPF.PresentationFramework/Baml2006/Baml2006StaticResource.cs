// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006KeyRecord. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Holds the nodes of a static resource reference recorded inside deferred content.</summary>
internal sealed class Baml2006StaticResource
{
    /// <summary>Initializes a new instance of the <see cref="Baml2006StaticResource"/> class.</summary>
    /// <param name="type">The type of the reference object.</param>
    /// <param name="schemaContext">The schema context of the node list.</param>
    internal Baml2006StaticResource(XamlType type, XamlSchemaContext schemaContext)
    {
        ResourceNodeList = new(schemaContext);
        ResourceNodeList.Writer.WriteStartObject(type);
    }

    /// <summary>Gets the nodes of the reference.</summary>
    internal XamlNodeList ResourceNodeList { get; }
}
