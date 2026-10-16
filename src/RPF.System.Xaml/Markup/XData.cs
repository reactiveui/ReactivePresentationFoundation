// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Holds XML content as text or an application-supplied reader.</summary>
[ContentProperty("Text")]
public sealed class XData
{
    /// <summary>The text supplied by the application, without parsing or normalization.</summary>
    private string? _text;

    /// <summary>The supplied reader or the reader lazily created for the current text.</summary>
    private XmlReader? _reader;

    /// <summary>Gets or sets the XML text, discarding the cached reader on assignment.</summary>
#nullable disable annotations
    public string Text
#nullable restore annotations
    {
        get => _text;
        set
        {
            _text = value;
            _reader = null;
        }
    }

    /// <summary>Gets or sets the XML reader, lazily creating a cached reader for the text when necessary.</summary>
#nullable disable annotations
    public object XmlReader
#nullable restore annotations
    {
        get => _reader ??= System.Xml.XmlReader.Create(new StringReader(_text!));
        set
        {
            _reader = value as XmlReader;
            _text = null;
        }
    }
}
