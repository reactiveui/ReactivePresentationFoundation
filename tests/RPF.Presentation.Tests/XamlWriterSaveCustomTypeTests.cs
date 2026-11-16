// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Tests how XamlWriter.Save applies the serialization rules of a type: content, defaults, ShouldSerialize, hidden members and prefixes.</summary>
[NotInParallel]
public sealed class XamlWriterSaveCustomTypeTests
{
    /// <summary>The namespace declaration of the test assembly as the default namespace.</summary>
    private const string TestDeclaration = "xmlns=\"clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests\"";

    /// <summary>The count that differs from the default.</summary>
    private const int OtherCount = 6;

    /// <summary>The size set on the dependency object.</summary>
    private const double ElementSize = 3;

    /// <summary>The number of items.</summary>
    private const int ItemCount = 2;

    /// <summary>The attached rank.</summary>
    private const int Rank = 4;

    /// <summary>Verifies the exact output of a custom type with a content collection (ElementMarkupObject.GetProperties and WriteItem).</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ContentCollectionIsWrittenAsChildElements()
    {
        var container = new SaveContainer { Title = "T" };
        container.Items.Add(new SaveItem { Name = "a" });
        container.Items.Add(new SaveItem { Name = "b", Note = "x" });

        var xaml = XamlWriter.Save(container);
        var loaded = (SaveContainer)XamlReader.Parse(xaml);

        await Assert.That(xaml).IsEqualTo($"<SaveContainer Title=\"T\" {TestDeclaration}><SaveItem Name=\"a\" /><SaveItem Name=\"b\" Note=\"x\" /></SaveContainer>");
        await Assert.That(loaded.Title).IsEqualTo("T");
        await Assert.That(loaded.Items.Count).IsEqualTo(ItemCount);
        await Assert.That(loaded.Items[1].Note).IsEqualTo("x");
    }

    /// <summary>Verifies a property with its default value is not written and one with another value is.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DefaultValueIsNotWritten()
    {
        var withDefault = XamlWriter.Save(new SaveContainer());
        var other = XamlWriter.Save(new SaveContainer { Count = OtherCount });

        await Assert.That(withDefault).IsEqualTo($"<SaveContainer {TestDeclaration} />");
        await Assert.That(other).Contains("Count=\"6\"");
    }

    /// <summary>Verifies a null value of a property without a default is written as an x:Null extension.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NullIsWrittenAsNullExtension()
    {
        var xaml = XamlWriter.Save(new SaveNullable());
        var loaded = (SaveNullable)XamlReader.Parse(xaml);

        await Assert.That(xaml).IsEqualTo($"<SaveNullable Value=\"{{x:Null}}\" {TestDeclaration} xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" />");
        await Assert.That(loaded.Value).IsNull();
    }

    /// <summary>Verifies the ShouldSerialize method of a property decides whether it is written.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ShouldSerializeMethodDecidesWhetherAPropertyIsWritten()
    {
        var hidden = XamlWriter.Save(new SaveContainer { Extra = "e" });
        var written = XamlWriter.Save(new SaveContainer { Extra = "e", WriteExtra = true });

        await Assert.That(hidden).DoesNotContain("Extra=");
        await Assert.That(written).Contains("Extra=\"e\"");
    }

    /// <summary>Verifies a member with a hidden serialization visibility is never written.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task HiddenMemberIsNotWritten()
    {
        var xaml = XamlWriter.Save(new SaveContainer { Secret = "s", WriteExtra = true });

        await Assert.That(xaml).DoesNotContain("Secret");
        await Assert.That(xaml).DoesNotContain("WriteExtra");
    }

    /// <summary>Verifies a string that starts with a brace is escaped and loads back unchanged.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task LeadingBraceIsEscaped()
    {
        var xaml = XamlWriter.Save(new SaveContainer { Title = "{not an extension}" });
        var loaded = (SaveContainer)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("Title=\"{}{not an extension}\"");
        await Assert.That(loaded.Title).IsEqualTo("{not an extension}");
    }

    /// <summary>Verifies an enumeration value of an object property is written as an x:Static extension.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task EnumerationOfAnObjectPropertyIsWrittenAsStaticExtension()
    {
        var xaml = XamlWriter.Save(new SaveContainer { Payload = HorizontalAlignment.Left });
        var loaded = (SaveContainer)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("Payload=\"{x:Static av:HorizontalAlignment.Left}\"");
        await Assert.That(xaml).Contains("xmlns:av=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"");
        await Assert.That(loaded.Payload).IsEqualTo(HorizontalAlignment.Left);
    }

    /// <summary>Verifies a type value of an object property is written as an x:Type extension.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TypeOfAnObjectPropertyIsWrittenAsTypeExtension()
    {
        var xaml = XamlWriter.Save(new SaveContainer { Payload = typeof(Button) });
        var loaded = (SaveContainer)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("Payload=\"{x:Type av:Button}\"");
        await Assert.That(loaded.Payload).IsEqualTo(typeof(Button));
    }

    /// <summary>Verifies a number in an object property is written as a typed element of the System namespace.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NumberOfAnObjectPropertyIsWrittenAsTypedElement()
    {
        var xaml = XamlWriter.Save(new SaveContainer { Payload = OtherCount });
        var loaded = (SaveContainer)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("<SaveContainer.Payload><s:Int32>6</s:Int32></SaveContainer.Payload>");
        await Assert.That(xaml).Contains("xmlns:s=\"clr-namespace:System;assembly=System.Private.CoreLib\"");
        await Assert.That(loaded.Payload).IsEqualTo(OtherCount);
    }

    /// <summary>Verifies significant whitespace in text content writes xml:space and loads back unchanged.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SignificantWhitespaceWritesXmlSpace()
    {
        var neutral = XamlWriter.Save(new SaveText { Text = "a b" });
        var significant = XamlWriter.Save(new SaveText { Text = "a  b" });
        var loaded = (SaveText)XamlReader.Parse(significant);

        await Assert.That(neutral).IsEqualTo($"<SaveText {TestDeclaration}>a b</SaveText>");
        await Assert.That(significant).IsEqualTo($"<SaveText {TestDeclaration} xml:space=\"preserve\">a  b</SaveText>");
        await Assert.That(loaded.Text).IsEqualTo("a  b");
    }

    /// <summary>Verifies a dependency property is written when it is set locally and an attached property gets a prefix.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DependencyPropertiesAreWrittenWhenSetLocally()
    {
        var button = new Button();
        SaveElement.SetRank(button, Rank);
        var element = new SaveElement { Size = ElementSize };

        var buttonXaml = XamlWriter.Save(button);
        var elementXaml = XamlWriter.Save(element);
        var untouched = XamlWriter.Save(new SaveElement());

        await Assert.That(buttonXaml).Contains("rpfpt:SaveElement.Rank=\"4\"");
        await Assert.That(buttonXaml).Contains("xmlns:rpfpt=\"clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests\"");
        await Assert.That(elementXaml).IsEqualTo($"<SaveElement Size=\"3\" {TestDeclaration} />");
        await Assert.That(untouched).IsEqualTo($"<SaveElement {TestDeclaration} />");
        await Assert.That(SaveElement.GetRank((Button)XamlReader.Parse(buttonXaml))).IsEqualTo(Rank);
    }

    /// <summary>Verifies a type that is not public cannot be written.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NonPublicTypeIsRejected()
    {
        await Assert.That(static () => XamlWriter.Save(new SaveHidden())).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a generic type cannot be written.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task GenericTypeIsRejected()
    {
        await Assert.That(static () => XamlWriter.Save(new List<int>())).Throws<InvalidOperationException>();
    }
}
