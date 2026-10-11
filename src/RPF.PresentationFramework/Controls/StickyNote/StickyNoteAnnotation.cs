// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteAnnotations.cs.
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

/// <summary>
/// The cargo of a sticky note annotation: the resources "Meta Data" with the position, the size, the state and the order of the note,
/// "Text Data" with the text and "Ink Data" with the ink. It copies what the note shows to the cargo and back.
/// </summary>
internal sealed partial class StickyNoteAnnotation
{
    /// <summary>The largest size of a buffer that is converted to base64 text.</summary>
    internal const long MaxBufferSize = (int.MaxValue / 4) * 3;

    /// <summary>All the data that is copied between a note and its annotation.</summary>
    internal const XmlToken AllValues = XmlToken.Left | XmlToken.Top | XmlToken.XOffset | XmlToken.YOffset | XmlToken.Width | XmlToken.Height | XmlToken.IsExpanded
        | XmlToken.Author | XmlToken.Text | XmlToken.Ink | XmlToken.ZOrder;

    /// <summary>The data that places a note.</summary>
    internal const XmlToken PositionValues = XmlToken.Left | XmlToken.Top | XmlToken.XOffset | XmlToken.YOffset;

    /// <summary>The data that places a note and gives its size, which is what a note needs to be drawn for the first time.</summary>
    internal const XmlToken Sizes = PositionValues | XmlToken.Width | XmlToken.Height;

    /// <summary>The data that is not the text or the ink.</summary>
    internal const XmlToken NegativeAllContents = AllValues ^ XmlToken.Text ^ XmlToken.Ink;

    /// <summary>The name of the cargo resource of the position, the size and the state of the note.</summary>
    internal const string MetaResourceName = "Meta Data";

    /// <summary>The name of the cargo resource of the text of the note.</summary>
    private const string TextResourceName = "Text Data";

    /// <summary>The name of the cargo resource of the ink of the note.</summary>
    private const string InkResourceName = "Ink Data";

    /// <summary>The prefix of the elements of the cargo.</summary>
    private const string Prefix = "anb";

    /// <summary>The annotation of the note.</summary>
    private readonly Annotation _annotation;

    /// <summary>The nodes of the cargo that were found.</summary>
    private readonly Dictionary<XmlToken, XmlNode> _cachedNodes = [];

    /// <summary>Initializes a new instance of the <see cref="StickyNoteAnnotation"/> class.</summary>
    /// <param name="annotation">The annotation.</param>
    internal StickyNoteAnnotation(Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        _annotation = annotation;
        IsNewAnnotation = annotation.Cargos.Count == 0;
    }

    /// <summary>Gets a value indicating whether the annotation has no cargo yet, which makes it a note that was just created.</summary>
    internal bool IsNewAnnotation { get; }

    /// <summary>Gets a value indicating whether the cargo has ink.</summary>
    internal bool HasInkData => FindData(XmlToken.Ink) is not null;

    /// <summary>Gets a value indicating whether the cargo has text.</summary>
    internal bool HasTextData => FindData(XmlToken.Text) is not null;

    /// <summary>Gets the annotation.</summary>
    internal Annotation Annotation => _annotation;

    /// <summary>Gets the name of the node of a token: elements are qualified, attributes are not.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The name.</returns>
    private static string GetXmlName(XmlToken token) => token is XmlToken.MetaData or XmlToken.Text or XmlToken.Ink ? $"{Prefix}:{token}" : token.ToString();

    /// <summary>Gets the name of the cargo resource that holds a token.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The name.</returns>
    private static string GetCargoName(XmlToken token) => token switch
    {
        XmlToken.Text => TextResourceName,
        XmlToken.Ink => InkResourceName,
        _ => MetaResourceName,
    };

    /// <summary>Finds the root element of the data of a token in a cargo resource.</summary>
    /// <param name="token">The token.</param>
    /// <param name="cargo">The cargo resource.</param>
    /// <returns>The element, or null.</returns>
    private static XmlElement? FindRootXmlElement(XmlToken token, AnnotationResource cargo)
    {
        var name = GetXmlName(token is XmlToken.Text or XmlToken.Ink ? token : XmlToken.MetaData);
        foreach (var node in cargo.Contents)
        {
            if (node.Name.Equals(name, StringComparison.Ordinal))
            {
                return node;
            }
        }

        return null;
    }

    /// <summary>Finds the node of a token in a cargo resource.</summary>
    /// <param name="token">The token.</param>
    /// <param name="cargo">The cargo resource.</param>
    /// <returns>The element of text and ink, the attribute of the others, or null.</returns>
    private static XmlNode? FindContent(XmlToken token, AnnotationResource cargo)
    {
        var root = FindRootXmlElement(token, cargo);
        if (root is null)
        {
            return null;
        }

        return token is XmlToken.Text or XmlToken.Ink ? root : root.GetAttributeNode(GetXmlName(token), AnnotationXml.BaseNamespace);
    }

    /// <summary>Finds a cargo resource by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The resource, or null.</returns>
    private AnnotationResource? FindCargo(string name)
    {
        foreach (var cargo in _annotation.Cargos)
        {
            if (name.Equals(cargo.Name, StringComparison.Ordinal))
            {
                return cargo;
            }
        }

        return null;
    }

    /// <summary>Finds the node of a token in the cargo, and remembers it.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The node, or null.</returns>
    private XmlNode? FindData(XmlToken token)
    {
        if (_cachedNodes.TryGetValue(token, out var cached))
        {
            return cached;
        }

        if (FindCargo(GetCargoName(token)) is not { } cargo || FindContent(token, cargo) is not { } node)
        {
            return null;
        }

        _cachedNodes[token] = node;
        return node;
    }

    /// <summary>Gets the value of an attribute of the meta data.</summary>
    /// <param name="token">The token of the attribute.</param>
    /// <returns>The value, or null when the cargo has none.</returns>
    private string? FindValue(XmlToken token) => (FindData(token) as XmlAttribute)?.Value;
}
