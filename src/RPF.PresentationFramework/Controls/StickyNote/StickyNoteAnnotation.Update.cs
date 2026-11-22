// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteAnnotations.cs.
using System.Globalization;
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

/// <content>Copies what a note shows to the cargo of its annotation, and back.</content>
internal sealed partial class StickyNoteAnnotation
{
    /// <summary>Copies data of a note to its annotation.</summary>
    /// <param name="token">The data to copy, which can be combined.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation of the note.</param>
    internal static void UpdateAnnotation(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        var store = note.AnnotatedElement is { } element ? AnnotationService.GetServiceCore(element)?.Store : null;
        var autoFlush = store?.AutoFlush ?? false;
        try
        {
            // Writes are collected and flushed when all the values are updated.
            store?.AutoFlush = false;
            CopyToAnnotation(token, note, annotation);
        }
        finally
        {
            store?.AutoFlush = autoFlush;
        }
    }

    /// <summary>Copies data of an annotation to a note.</summary>
    /// <param name="token">The data to copy, which can be combined.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation of the note.</param>
    internal static void UpdateStickyNoteControl(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        UpdateContents(token, note, annotation);
        UpdateSize(token, note, annotation);
        UpdateState(token, note, annotation);
        UpdatePosition(token, note, annotation);
    }

    /// <summary>Copies the text or the ink that a note holds, and the other data, to its annotation.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation of the note.</param>
    private static void CopyToAnnotation(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        var contentType = note.Content?.Type;
        if ((token & XmlToken.Ink) != 0 && contentType == StickyNoteType.Ink)
        {
            annotation.UpdateContent(note, true, XmlToken.Ink);
        }

        if ((token & XmlToken.Text) != 0 && contentType == StickyNoteType.Text)
        {
            annotation.UpdateContent(note, true, XmlToken.Text);
        }

        if ((token & NegativeAllContents) == 0)
        {
            return;
        }

        UpdateMetaData(token, note, annotation);
    }

    /// <summary>Shows the text, the ink and the author of an annotation in a note.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    private static void UpdateContents(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        if ((token & XmlToken.Ink) != 0 && annotation.HasInkData)
        {
            annotation.UpdateContent(note, false, XmlToken.Ink);
        }

        if ((token & XmlToken.Text) != 0 && annotation.HasTextData)
        {
            annotation.UpdateContent(note, false, XmlToken.Text);
        }

        if ((token & XmlToken.Author) == 0)
        {
            return;
        }

        note.UpdateAuthor();
    }

    /// <summary>Gives a note the expanded state and the stacking order of its annotation.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    private static void UpdateState(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        if ((token & XmlToken.IsExpanded) != 0)
        {
            ApplyExpanded(note, annotation.FindValue(XmlToken.IsExpanded));
        }

        if ((token & XmlToken.ZOrder) == 0 || ReadInt(annotation.FindValue(XmlToken.ZOrder)) is not { } order)
        {
            return;
        }

        note.StackOrder = order;
    }

    /// <summary>Sets or clears the width and the height of a note after the annotation.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    private static void UpdateSize(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        if ((token & XmlToken.Height) != 0)
        {
            ApplyDouble(note, FrameworkElement.HeightProperty, annotation.FindValue(XmlToken.Height));
        }

        if ((token & XmlToken.Width) == 0)
        {
            return;
        }

        ApplyDouble(note, FrameworkElement.WidthProperty, annotation.FindValue(XmlToken.Width));
    }

    /// <summary>Places a note after the annotation: the offset from its anchor and the part of the note that is off the page.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    private static void UpdatePosition(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        if ((token & PositionValues) == 0)
        {
            return;
        }

        TranslateTransform transform = new();
        if ((token & XmlToken.Left) != 0 && ReadDouble(annotation.FindValue(XmlToken.Left)) is { } left)
        {
            transform.X = left;
        }

        if ((token & XmlToken.Top) != 0 && ReadDouble(annotation.FindValue(XmlToken.Top)) is { } top)
        {
            transform.Y = top;
        }

        if ((token & XmlToken.XOffset) != 0 && ReadDouble(annotation.FindValue(XmlToken.XOffset)) is { } xOffset)
        {
            note.XOffset = xOffset;
        }

        if ((token & XmlToken.YOffset) != 0 && ReadDouble(annotation.FindValue(XmlToken.YOffset)) is { } yOffset)
        {
            note.YOffset = yOffset;
        }

        note.PositionTransform = transform;
    }

    /// <summary>Applies the expanded state of the annotation to a note, or the default state when the annotation has none.</summary>
    /// <param name="note">The note.</param>
    /// <param name="value">The text of the attribute.</param>
    private static void ApplyExpanded(StickyNoteControl note, string? value)
    {
        if (value is null)
        {
            note.ClearValue(StickyNoteControl.IsExpandedProperty);
            return;
        }

        note.IsExpanded = Convert.ToBoolean(value, CultureInfo.InvariantCulture);
    }

    /// <summary>Applies a number of the annotation to a property of a note, or clears the property when the annotation has none.</summary>
    /// <param name="note">The note.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The text of the attribute.</param>
    private static void ApplyDouble(StickyNoteControl note, DependencyProperty property, string? value)
    {
        if (ReadDouble(value) is { } number)
        {
            note.SetValue(property, number);
            return;
        }

        note.ClearValue(property);
    }

    /// <summary>Reads a number of an attribute.</summary>
    /// <param name="value">The text of the attribute, or null.</param>
    /// <returns>The number, or null when there is no text.</returns>
    private static double? ReadDouble(string? value) => value is null ? null : Convert.ToDouble(value, CultureInfo.InvariantCulture);

    /// <summary>Reads an integer of an attribute.</summary>
    /// <param name="value">The text of the attribute, or null.</param>
    /// <returns>The number, or null when there is no text.</returns>
    private static int? ReadInt(string? value) => value is null ? null : Convert.ToInt32(value, CultureInfo.InvariantCulture);

    /// <summary>Finds or creates the cargo resource and the root element of a token, without adding what it creates to the annotation.</summary>
    /// <param name="annotation">The annotation of the note.</param>
    /// <param name="token">The token.</param>
    /// <param name="cargo">The cargo resource.</param>
    /// <param name="root">The root element.</param>
    /// <param name="newCargo">Whether the resource was created: it holds the root, but is not in the annotation.</param>
    /// <param name="newRoot">Whether the root was created: it is not in the resource.</param>
    private static void GetCargoAndRoot(
        StickyNoteAnnotation annotation,
        XmlToken token,
        out AnnotationResource cargo,
        out XmlElement root,
        out bool newCargo,
        out bool newRoot)
    {
        var cargoName = GetCargoName(token);
        newRoot = false;
        newCargo = false;
        var found = annotation.FindCargo(cargoName);
        if (found is not null)
        {
            cargo = found;
            var existing = FindRootXmlElement(token, cargo);
            newRoot = existing is null;
            root = existing ?? new XmlDocument().CreateElement(GetXmlName(token), AnnotationXml.BaseNamespace);
            return;
        }

        newCargo = true;
        cargo = new(cargoName);
        root = new XmlDocument().CreateElement(GetXmlName(token), AnnotationXml.BaseNamespace);
        cargo.Contents.Add(root);
    }

    /// <summary>Sets an attribute of an element in the base namespace, and leaves it when it has the value.</summary>
    /// <param name="root">The element.</param>
    /// <param name="token">The token of the attribute.</param>
    /// <param name="value">The new value.</param>
    private static void UpdateAttribute(XmlElement root, XmlToken token, string value)
    {
        var name = GetXmlName(token);
        if (root.GetAttributeNode(name, AnnotationXml.BaseNamespace)?.Value == value)
        {
            return;
        }

        _ = root.SetAttribute(name, AnnotationXml.BaseNamespace, value);
    }

    /// <summary>Copies the meta data of a note to its annotation.</summary>
    /// <param name="token">The data to copy.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    private static void UpdateMetaData(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation)
    {
        GetCargoAndRoot(annotation, XmlToken.MetaData, out var cargo, out var root, out var newCargo, out var newRoot);
        SetAttributes(token, note, annotation, root);
        if (newRoot)
        {
            cargo.Contents.Add(root);
        }

        annotation.AddCargo(cargo, newCargo);
    }

    /// <summary>Writes the attributes of the meta data of a note.</summary>
    /// <param name="token">The data to write.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="root">The meta data element.</param>
    private static void SetAttributes(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation, XmlElement root)
    {
        if ((token & XmlToken.IsExpanded) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.IsExpanded, note.IsExpanded.ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.Height) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.Height, ((double)note.GetValue(FrameworkElement.HeightProperty)!).ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.Width) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.Width, ((double)note.GetValue(FrameworkElement.WidthProperty)!).ToString(CultureInfo.InvariantCulture));
        }

        SetPositionAttributes(token, note, annotation, root);
    }

    /// <summary>Writes the attributes of the meta data that place a note.</summary>
    /// <param name="token">The data to write.</param>
    /// <param name="note">The note.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="root">The meta data element.</param>
    private static void SetPositionAttributes(XmlToken token, StickyNoteControl note, StickyNoteAnnotation annotation, XmlElement root)
    {
        if ((token & XmlToken.Left) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.Left, note.PositionTransform.X.ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.Top) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.Top, note.PositionTransform.Y.ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.XOffset) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.XOffset, note.XOffset.ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.YOffset) != 0)
        {
            annotation.WriteAttribute(root, XmlToken.YOffset, note.YOffset.ToString(CultureInfo.InvariantCulture));
        }

        if ((token & XmlToken.ZOrder) == 0)
        {
            return;
        }

        annotation.WriteAttribute(root, XmlToken.ZOrder, note.StackOrder.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes an attribute and forgets the node that was cached for it.</summary>
    /// <param name="root">The element.</param>
    /// <param name="token">The token of the attribute.</param>
    /// <param name="value">The value.</param>
    private void WriteAttribute(XmlElement root, XmlToken token, string value)
    {
        UpdateAttribute(root, token, value);
        _ = _cachedNodes.Remove(token);
    }

    /// <summary>Adds a cargo resource that was created to the annotation.</summary>
    /// <param name="cargo">The resource.</param>
    /// <param name="isNew">Whether the resource was created and is not in the annotation yet.</param>
    private void AddCargo(AnnotationResource cargo, bool isNew)
    {
        if (!isNew)
        {
            return;
        }

        _annotation.Cargos.Add(cargo);
    }

    /// <summary>Copies the text or the ink between a note and its annotation.</summary>
    /// <param name="note">The note.</param>
    /// <param name="updateAnnotation">True to copy from the note to the annotation, false to copy the other way.</param>
    /// <param name="token">The data, text or ink.</param>
    private void UpdateContent(StickyNoteControl note, bool updateAnnotation, XmlToken token)
    {
        // Until the template is applied the note has no content; the content is loaded then.
        if (note.Content is not { } content || content.Type != (token == XmlToken.Ink ? StickyNoteType.Ink : StickyNoteType.Text))
        {
            return;
        }

        if (updateAnnotation)
        {
            SaveContent(content, token);
            return;
        }

        if (FindData(token) is XmlElement node)
        {
            content.Load(node);
            return;
        }

        if (content.IsEmpty)
        {
            return;
        }

        content.Clear();
    }

    /// <summary>Saves the content of a note to its annotation, or removes the cargo of the content when it is empty.</summary>
    /// <param name="content">The content.</param>
    /// <param name="token">The data, text or ink.</param>
    private void SaveContent(IStickyNoteContent content, XmlToken token)
    {
        if (content.IsEmpty)
        {
            RemoveCargo(token);
            return;
        }

        GetCargoAndRoot(this, token, out var cargo, out var root, out var newCargo, out var newRoot);
        content.Save(root);
        if (newRoot)
        {
            cargo.Contents.Add(root);
        }

        AddCargo(cargo, newCargo);
    }

    /// <summary>Removes the cargo resource of the text or of the ink.</summary>
    /// <param name="token">The data, text or ink.</param>
    private void RemoveCargo(XmlToken token)
    {
        if (FindCargo(GetCargoName(token)) is not { } cargo)
        {
            return;
        }

        _ = _annotation.Cargos.Remove(cargo);
        _ = _cachedNodes.Remove(token);
    }
}
