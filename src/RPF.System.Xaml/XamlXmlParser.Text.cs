// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Text trimming and discard rules adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

using System.Xml;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Applies WPF-compatible text handling to parsed XML content.</summary>
internal sealed partial class XamlXmlParser
{
    /// <summary>Text read ahead while deciding whether leading whitespace starts content.</summary>
    private XamlText _pendingText;

    /// <summary>The source location for text read ahead during whitespace classification.</summary>
    private XmlLocation _pendingTextLocation;

    /// <summary>Gets the source location of pending text or the current XML token.</summary>
    private XmlLocation CurrentContentLocation => _pendingText is null ? _token.Location : _pendingTextLocation;

    /// <summary>Creates an accumulator for one source text run.</summary>
    /// <param name="preserveSpace">Whether XML whitespace is preserved.</param>
    /// <returns>The new text accumulator.</returns>
    private static XamlText CreateContentText(bool preserveSpace) => new(preserveSpace);

    /// <summary>Consumes XML whitespace outside the document element.</summary>
    /// <param name="preserveSpace">Whether XML whitespace preservation is active.</param>
    private void SkipWhitespace(bool preserveSpace)
    {
        while (!preserveSpace && IsWhitespace(_token))
        {
            Advance();
        }
    }

    /// <summary>Tests whether text can be discarded without changing the XAML content.</summary>
    /// <param name="isWhitespaceOnly">Whether the accumulated text contains only whitespace.</param>
    /// <param name="context">The visible parent's current content context.</param>
    /// <param name="preserveSpace">Whether XML whitespace preservation is active.</param>
    /// <returns>True when the whitespace is formatting only.</returns>
    private bool IsDiscardableWhitespace(bool isWhitespaceOnly, TextContext context, bool preserveSpace)
    {
        if (!isWhitespaceOnly)
        {
            return false;
        }

        if (context.Member?.IsUnknown == true)
        {
            return false;
        }

        if (context.InContainer)
        {
            var collectionType = context.Member == XamlLanguage.Items ? context.OwnerType : context.Member?.Type;
            return collectionType?.IsWhitespaceSignificantCollection != true;
        }

        if (IsWhitespaceBeforeSignificantContent(context))
        {
            return false;
        }

        return !preserveSpace || !IsPreservedWhitespaceAtEnd(context);
    }

    /// <summary>Tests whether whitespace before a nonempty element belongs to a significant collection.</summary>
    /// <param name="context">The visible parent's current content context.</param>
    /// <returns>True when the next object makes whitespace significant.</returns>
    private bool IsWhitespaceBeforeSignificantContent(TextContext context)
    {
        if (_token.Kind != XmlNodeType.Element || _token.IsEmpty)
        {
            return false;
        }

        var member = context.Member ?? context.OwnerType.ContentProperty;
        return member?.Type?.IsWhitespaceSignificantCollection == true ||
            (member is null && context.OwnerType.IsWhitespaceSignificantCollection);
    }

    /// <summary>Tests the compatibility exceptions for preserved whitespace at a member's end.</summary>
    /// <param name="context">The visible parent's current content context.</param>
    /// <returns>True when whitespace must be kept for the current content value.</returns>
    private bool IsPreservedWhitespaceAtEnd(TextContext context)
    {
        if (_token.Kind != XmlNodeType.EndElement)
        {
            return false;
        }

        if (context.Member is not null)
        {
            return context.PreviousChildType is null;
        }

        var contentProperty = context.OwnerType.ContentProperty;
        return (contentProperty is not null &&
                (contentProperty.Type == XamlLanguage.String || contentProperty.Type?.IsWhitespaceSignificantCollection == true)) ||
            (contentProperty is null && context.OwnerType.TypeConverter is not null && !context.ForcedToUseConstructor);
    }

    /// <summary>Reads a leading whitespace run far enough to classify its following node.</summary>
    /// <param name="context">The visible parent's current content context.</param>
    /// <param name="preserveSpace">Whether XML whitespace preservation is active.</param>
    /// <returns>True when the whitespace run was discarded.</returns>
    private bool PrepareWhitespace(TextContext context, bool preserveSpace)
    {
        if (!IsWhitespace(_token))
        {
            return false;
        }

        _pendingTextLocation = _token.Location;
        _pendingText = CreateContentText(preserveSpace);
        do
        {
            _pendingText.Paste(_token.Value, !context.CurrentlyInContent);
            if (_token.Kind is XmlNodeType.Text or XmlNodeType.CDATA)
            {
                context.CurrentlyInContent = true;
            }

            Advance();
        }
        while (IsText(_token));

        if (!IsDiscardableWhitespace(_pendingText.IsWhiteSpaceOnly, context, preserveSpace))
        {
            return false;
        }

        _pendingText = null;
        _pendingTextLocation = default;
        return true;
    }

    /// <summary>Trims text boundaries according to neighboring visible nodes.</summary>
    /// <param name="text">The normalized text value.</param>
    /// <param name="context">The visible parent's current content context.</param>
    /// <param name="preserveSpace">Whether XML whitespace preservation is active.</param>
    /// <returns>The text value after context-sensitive trimming.</returns>
    private string TrimSurroundingText(string text, TextContext context, bool preserveSpace)
    {
        if (preserveSpace)
        {
            return text;
        }

        if (_token.Kind is XmlNodeType.EndElement || IsPropertyElement(_token))
        {
            text = XamlText.TrimTrailingWhitespace(text);
        }

        if (context.PreviousChildType?.TrimSurroundingWhitespace != false)
        {
            text = XamlText.TrimLeadingWhitespace(text);
        }

        if (_token.Kind == XmlNodeType.Element && !IsPropertyElement(_token) && (_token.ResolvedType ??= ResolveObjectType(_token)).TrimSurroundingWhitespace)
        {
            text = XamlText.TrimTrailingWhitespace(text);
        }

        return text;
    }

    /// <summary>Tracks prior children while one visible parent content member is read.</summary>
    private sealed class TextContext
    {
        /// <summary>Initializes a new instance of the <see cref="TextContext"/> class.</summary>
        /// <param name="ownerType">The visible parent type.</param>
        /// <param name="member">The active content member, when known.</param>
        /// <param name="inContainer">Whether content is inside a collection container.</param>
        internal TextContext(XamlType ownerType, XamlMember member, bool inContainer)
        {
            OwnerType = ownerType;
            Member = member;
            InContainer = inContainer;
        }

        /// <summary>Gets the visible parent type.</summary>
        internal XamlType OwnerType { get; }

        /// <summary>Gets or sets the active content member.</summary>
        internal XamlMember Member { get; set; }

        /// <summary>Gets or sets whether content is inside a collection container.</summary>
        internal bool InContainer { get; set; }

        /// <summary>Gets or sets the preceding visible object child type.</summary>
        internal XamlType PreviousChildType { get; set; }

        /// <summary>Gets or sets whether non-whitespace content has started in this member.</summary>
        internal bool CurrentlyInContent { get; set; }

        /// <summary>Gets or sets whether source members force constructor-based initialization.</summary>
        internal bool ForcedToUseConstructor { get; set; }
    }
}
