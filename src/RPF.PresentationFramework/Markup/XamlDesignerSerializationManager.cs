// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlDesignerSerializationManager.cs.
using System.ComponentModel;
using System.Xml;

#nullable disable
namespace System.Windows.Markup;

/// <summary>Provides services and writing options for designer XAML serialization.</summary>
public class XamlDesignerSerializationManager : ServiceProviders
{
    /// <summary>Initializes a new instance of the <see cref="XamlDesignerSerializationManager"/> class.</summary>
    /// <param name="xmlWriter">The XML writer used by the serializer.</param>
    public XamlDesignerSerializationManager(XmlWriter xmlWriter) => XmlWriter = xmlWriter;

    /// <summary>Gets or sets whether serialization writes expressions or their values.</summary>
    /// <exception cref="InvalidEnumArgumentException">The value is not a defined writing mode.</exception>
    public XamlWriterMode XamlWriterMode
    {
        get => field;
        set
        {
            if (value is not (XamlWriterMode.Expression or XamlWriterMode.Value))
            {
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(XamlWriterMode));
            }

            field = value;
        }
    } = XamlWriterMode.Value;

    /// <summary>Gets the writer supplied by the caller, which may be null.</summary>
    internal XmlWriter XmlWriter { get; private set; }

    /// <summary>Forgets the writer after it has been handed to the markup writer.</summary>
    internal void ClearXmlWriter() => XmlWriter = null;
}
