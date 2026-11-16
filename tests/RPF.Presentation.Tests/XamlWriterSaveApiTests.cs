// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Tests the XamlWriter.Save overloads, the serialization manager and the markup object model.</summary>
[NotInParallel]
public sealed class XamlWriterSaveApiTests
{
    /// <summary>The text of the button.</summary>
    private const string ButtonText = "Hello";

    /// <summary>The number that is written as text.</summary>
    private const double Number = 1.5;

    /// <summary>The value that is not a writing mode.</summary>
    private const int InvalidMode = 7;

    /// <summary>Verifies all text overloads write the same document.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task OverloadsWriteTheSameDocument()
    {
        var button = new Button { Content = ButtonText };
        var expected = XamlWriter.Save(button);

        await using var text = new StringWriter();
        XamlWriter.Save(button, text);
        await using var stream = new MemoryStream();
        XamlWriter.Save(button, stream);
        await using var xmlText = new StringWriter();
        await using (var xml = XmlWriter.Create(xmlText, new XmlWriterSettings { OmitXmlDeclaration = true, Async = true }))
        {
            XamlWriter.Save(button, xml);
        }

        await Assert.That(text.ToString()).IsEqualTo(expected);
        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo(expected);
        await Assert.That(xmlText.ToString()).IsEqualTo(expected);
    }

    /// <summary>Verifies the overloads reject null arguments.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task OverloadsRejectNullArguments()
    {
        await Assert.That(static () => XamlWriter.Save(new Button(), (TextWriter)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlWriter.Save(new Button(), (Stream)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlWriter.Save(new Button(), (XmlWriter)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlWriter.Save(new Button(), (XamlDesignerSerializationManager)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlWriter.Save(null!, new StringWriter())).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the manager keeps its writing mode and rejects values that are not a mode.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ManagerValidatesTheWritingMode()
    {
        var manager = new XamlDesignerSerializationManager(null!);

        await Assert.That(manager.XamlWriterMode).IsEqualTo(XamlWriterMode.Value);
        manager.XamlWriterMode = XamlWriterMode.Expression;
        await Assert.That(manager.XamlWriterMode).IsEqualTo(XamlWriterMode.Expression);
        await Assert.That(() => manager.XamlWriterMode = (XamlWriterMode)InvalidMode).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Verifies the markup object of a button describes its type, instance and properties.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MarkupObjectDescribesTheProperties()
    {
        var button = new Button { Content = ButtonText, Name = "b" };
        var markup = MarkupWriter.GetMarkupObjectFor(button);
        var names = new List<string>();
        MarkupProperty? content = null;
        foreach (var property in markup.Properties)
        {
            names.Add(property.Name);
            if (property.Name == nameof(Button.Content))
            {
                content = property;
            }
        }

        await Assert.That(markup.ObjectType).IsEqualTo(typeof(Button));
        await Assert.That(markup.Instance).IsSameReferenceAs(button);
        await Assert.That(names).Contains(nameof(Button.Name));
        await Assert.That(content).IsNotNull();
        await Assert.That(content!.IsComposite).IsFalse();
        await Assert.That(content.StringValue).IsEqualTo(ButtonText);
    }

    /// <summary>Verifies the markup object of a number is written as text and has no other properties.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MarkupObjectOfANumberIsAStringValue()
    {
        var markup = MarkupWriter.GetMarkupObjectFor(Number);
        var properties = new List<MarkupProperty>(markup.Properties);

        await Assert.That(properties.Count).IsEqualTo(1);
        await Assert.That(properties[0].IsValueAsString).IsTrue();
        await Assert.That(properties[0].StringValue).IsEqualTo("1.5");
    }

    /// <summary>Verifies GetMarkupObjectFor rejects null arguments.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task GetMarkupObjectForRejectsNull()
    {
        await Assert.That(static () => MarkupWriter.GetMarkupObjectFor(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => MarkupWriter.GetMarkupObjectFor(new Button(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => MarkupWriter.GetMarkupObjectFor(null!, new(null!))).Throws<ArgumentNullException>();
    }
}
