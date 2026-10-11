// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text and inline serialization paths do not duplicate content.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks WPF designer decisions distinguish simple text, inline content and an XML writer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBlockDesignerSerializationDecisionsMatchContentState()
    {
        var target = new TextBlock();
        var empty = target.ShouldSerializeText();
        target.Text = InitialText;
        var simple = target.ShouldSerializeText();
        var manager = new System.Windows.Markup.XamlDesignerSerializationManager(null!);
        var simpleInlines = target.ShouldSerializeInlines(manager);
        target.Inlines.Add(new Run(ChangedText));
        var complexText = target.ShouldSerializeText();
        var complexInlines = target.ShouldSerializeInlines(manager);
        await using var writer = System.Xml.XmlWriter.Create(new System.Text.StringBuilder(), new() { Async = true });
        var xmlInlines = target.ShouldSerializeInlines(new(writer));
        var missingManager = target.ShouldSerializeInlines(null);
        await Assert.That(empty).IsFalse();
        await Assert.That(simple).IsTrue();
        await Assert.That(simpleInlines).IsFalse();
        await Assert.That(complexText).IsFalse();
        await Assert.That(complexInlines).IsTrue();
        await Assert.That(xmlInlines).IsFalse();
        await Assert.That(missingManager).IsFalse();
    }

    /// <summary>Checks simple text and materialized inline graphs survive repeated runtime serialization.</summary>
    /// <param name="complex">Whether the source has already materialized inline content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TextBlockSerializationRoundTripsOneContentRepresentation(bool complex)
    {
        var original = new TextBlock { Text = InitialText };
        if (complex)
        {
            original.Inlines.Add(new Run(ChangedText));
        }

        var initialDecision = original.ShouldSerializeText();
        var serialized = XamlServices.Save(original);
        var first = (TextBlock)XamlServices.Parse(serialized);
        var second = (TextBlock)XamlServices.Parse(XamlServices.Save(first));
        await Assert.That(initialDecision).IsEqualTo(!complex);
        await Assert.That(first.Text).IsEqualTo(complex ? string.Empty : InitialText);
        await Assert.That(second.Text).IsEqualTo(complex ? string.Empty : InitialText);
        if (!complex)
        {
            return;
        }

        const int InlineCount = 2;
        await Assert.That(first.Inlines.Count).IsEqualTo(InlineCount);
        await Assert.That(second.Inlines.Count).IsEqualTo(InlineCount);
        await Assert.That(((Run)first.Inlines[0]).Text).IsEqualTo(InitialText);
        await Assert.That(((Run)first.Inlines[1]).Text).IsEqualTo(ChangedText);
        await Assert.That(((Run)second.Inlines[0]).Text).IsEqualTo(InitialText);
        await Assert.That(((Run)second.Inlines[1]).Text).IsEqualTo(ChangedText);
    }
}
