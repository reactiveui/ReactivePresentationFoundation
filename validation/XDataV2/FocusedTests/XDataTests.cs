// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;
using System.Xml;

namespace RPF.System.Xaml.FocusedTests;

/// <summary>Exercises the complete observed XData text and reader contract.</summary>
public sealed class XDataTests
{
    /// <summary>Preserves canonical ownership, content metadata and oblivious public properties.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicContract()
    {
        var type = typeof(XData);
        Require(type.Assembly.GetName().Name == "System.Xaml" && type.IsSealed, "Canonical sealed type and assembly.");
        Require(type.BaseType == typeof(object) && type.GetInterfaces().Length == 0, "Canonical base and interfaces.");
        Require(type.GetCustomAttribute<ContentPropertyAttribute>()?.Name == "Text", "Text is the content property.");
        Require(type.GetConstructors().Length == 1 && type.GetConstructor(Type.EmptyTypes) is not null, "Only a public default constructor.");
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 2, "Only the canonical properties are declared.");
        Require(type.GetProperty(nameof(XData.Text))?.PropertyType == typeof(string), "Canonical text property type.");
        Require(type.GetProperty(nameof(XData.XmlReader))?.PropertyType == typeof(object), "Canonical reader property type.");
        return Task.CompletedTask;
    }

    /// <summary>Preserves the public accessor and nullability metadata.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicPropertyMetadata()
    {
        var nullable = new NullabilityInfoContext();
        foreach (var property in typeof(XData).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            Require(property.CanRead && property.CanWrite, "Both accessors are public.");
            Require(property.GetCustomAttributesData().Count == 0, "No extra property metadata.");
            Require(nullable.Create(property).ReadState == NullabilityState.Unknown && nullable.Create(property).WriteState == NullabilityState.Unknown, "Oblivious public contract.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Stores supplied text exactly and delays XML errors until the generated reader advances.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task TextStorageAndDeferredParsing()
    {
        var data = new XData();
        Require(data.Text is null, "Default text is absent.");
        Require(Capture(() => _ = data.XmlReader) is ArgumentNullException { ParamName: "s" }, "A missing text fails when constructing StringReader.");
        foreach (var text in new string?[] { null, string.Empty, "plain", "<a>", "<a/><b/>", " \t" })
        {
            data.Text = text;
            Require(ReferenceEquals(data.Text, text), "Assignment does not parse or normalize.");
            if (text is null)
            {
                Require(Capture(() => _ = data.XmlReader) is ArgumentNullException { ParamName: "s" }, "Null text remains invalid on repeated reader access.");
                continue;
            }

            using var reader = (XmlReader)data.XmlReader;
            Require(reader.ReadState == ReadState.Initial, "Reader creation does not parse text.");
            Require(ReferenceEquals(reader, data.XmlReader), "Reader is cached before parsing.");
            Require(Capture(() => ReadToEnd(reader)) is XmlException, "Malformed document errors belong to the reader.");
            Require(ReferenceEquals(reader, data.XmlReader) && ReferenceEquals(text, data.Text), "Failure preserves the cached reader and exact text.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Uses the ordinary document reader settings and retains its position, EOF and closed state.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task GeneratedReaderSettingsAndLifetime()
    {
        const string Text = "<?xml version='1.0'?><!--c--><root> \n<item/></root>";
        var data = new XData { Text = Text };
        using var reader = (XmlReader)data.XmlReader;
        CheckSettings(reader.Settings!);
        var nodes = new List<XmlNodeType>();
        while (reader.Read())
        {
            nodes.Add(reader.NodeType);
            Require(ReferenceEquals(reader, data.XmlReader) && data.Text == Text, "Accessors preserve active reader position and source text.");
        }

        Require(nodes.Contains(XmlNodeType.Comment) && nodes.Contains(XmlNodeType.Whitespace), "Comments and whitespace are readable.");
        Require(reader.EOF && ReferenceEquals(reader, data.XmlReader), "EOF reader stays cached.");
        reader.Close();
        Require(ReferenceEquals(reader, data.XmlReader) && reader.ReadState == ReadState.Closed && data.Text == Text, "Closed reader stays cached.");
        data.Text = "<!DOCTYPE a [<!ELEMENT a EMPTY>]><a/>";
        using var dtdReader = (XmlReader)data.XmlReader;
        Require(Capture(() => dtdReader.Read()) is XmlException, "Generated readers prohibit document types.");
        return Task.CompletedTask;
    }

    /// <summary>Supplied readers retain identity, position and ownership without producing text.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task SuppliedReaderPositionAndLifetime()
    {
        using var reader = XmlReader.Create(new StringReader("<root><a>value</a><b/></root>"));
        var data = new XData { Text = "<old/>" };
        do
        {
            var position = (reader.ReadState, reader.NodeType, reader.Name, reader.Value, reader.Depth);
            data.XmlReader = reader;
            Require(data.Text is null && data.Text is null, "Reader assignment clears text without serializing.");
            Require(ReferenceEquals(reader, data.XmlReader), "Supplied reader retains identity.");
            Require(position == (reader.ReadState, reader.NodeType, reader.Name, reader.Value, reader.Depth), "Assignment and getters never advance the reader.");
        }
        while (reader.Read());

        data.XmlReader = reader;
        Require(reader.EOF && ReferenceEquals(reader, data.XmlReader), "EOF supplied reader is accepted.");
        reader.Close();
        data.XmlReader = reader;
        Require(data.Text is null && ReferenceEquals(reader, data.XmlReader) && reader.ReadState == ReadState.Closed, "Closed supplied reader is accepted.");
        return Task.CompletedTask;
    }

    /// <summary>Reassignment invalidates the alternate representation without disposing the replaced reader.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task AssignmentInvalidationAndOwnership()
    {
        var data = new XData { Text = "<a/>" };
        using var first = (XmlReader)data.XmlReader;
        data.Text = "<a/>";
        using var replacement = (XmlReader)data.XmlReader;
        Require(!ReferenceEquals(first, replacement) && first.ReadState == ReadState.Initial, "Same text assignment invalidates cache without closing it.");
        data.XmlReader = replacement;
        Require(data.Text is null && ReferenceEquals(replacement, data.XmlReader), "Assigning the same reader clears the text.");
        using var supplied = XmlReader.Create(new StringReader("<supplied/>"));
        data.XmlReader = supplied;
        Require(replacement.ReadState == ReadState.Initial && ReferenceEquals(supplied, data.XmlReader), "Reader replacement does not close the previous reader.");
        data.Text = "<new/>";
        Require(supplied.ReadState == ReadState.Initial, "Text assignment does not close a supplied reader.");
        using var generated = (XmlReader)data.XmlReader;
        Require(!ReferenceEquals(supplied, generated) && generated.Read() && generated.Name == "new", "New text creates a new reader.");
        data.Text = null;
        Require(data.Text is null && generated.ReadState == ReadState.Interactive, "Null text also invalidates cache without disposal.");
        Require(Capture(() => _ = data.XmlReader) is ArgumentNullException { ParamName: "s" }, "Null text does not reuse a previous reader.");
        return Task.CompletedTask;
    }

    /// <summary>Null and arbitrary objects clear the previous content without eager validation.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task NullAndInvalidReaderValues()
    {
        foreach (var value in new object?[] { null, new object(), "<notAReader/>" })
        {
            var data = new XData { Text = "<old/>" };
            using var reader = (XmlReader)data.XmlReader;
            data.XmlReader = value;
            Require(data.Text is null && reader.ReadState == ReadState.Initial, "Invalid reader assignment clears text and leaves previous reader open.");
            Require(Capture(() => _ = data.XmlReader) is ArgumentNullException { ParamName: "s" }, "Invalid reader values behave as a missing reader.");
            data.Text = "<recovered/>";
            using var recovered = (XmlReader)data.XmlReader!;
            Require(recovered.Read() && recovered.Name == "recovered", "A failed getter does not poison future assignments.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks the default XML reader settings observed in the managed oracle.</summary>
    /// <param name="settings">The generated reader settings.</param>
    private static void CheckSettings(XmlReaderSettings settings)
    {
        Require(settings.ConformanceLevel == ConformanceLevel.Document && settings.DtdProcessing == DtdProcessing.Prohibit, "Document conformance and prohibited DTDs.");
        Require(settings.CheckCharacters && !settings.CloseInput && !settings.Async, "Canonical input and validation settings.");
        Require(!settings.IgnoreComments && !settings.IgnoreProcessingInstructions && !settings.IgnoreWhitespace, "Preserves XML content.");
    }

    /// <summary>Advances a reader until the document ends or parsing fails.</summary>
    /// <param name="reader">The reader to advance.</param>
    private static void ReadToEnd(XmlReader reader)
    {
        while (reader.Read())
        {
            Require(reader.ReadState == ReadState.Interactive, "A successful read enters an interactive state.");
        }
    }

    /// <summary>Captures an exception for its observed contract.</summary>
    /// <param name="action">The public API action.</param>
    /// <returns>The thrown exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Requires a contract observation to hold.</summary>
    /// <param name="condition">The observed result.</param>
    /// <param name="message">The contract description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
