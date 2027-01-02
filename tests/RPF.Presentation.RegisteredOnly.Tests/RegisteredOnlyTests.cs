// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.TextChangeBlockContract;

/// <summary>Verifies missing custom split metadata fails before the editor changes existing content.</summary>
public sealed class RegisteredOnlyTests
{
    /// <summary>Registered exact types split without reflection fallback and retain surrounding nodes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredSplitRetainsDocument()
    {
        TextElementSplitTypeRegistry.Register(typeof(RegisteredRun));
        var run = new RegisteredRun { Text = "abc", FontWeight = System.Windows.FontWeights.Bold };
        var paragraph = new Paragraph(run);
        var preceding = new Paragraph(new Run("before"));
        var document = new FlowDocument(preceding);
        document.Blocks.Add(paragraph);
        var box = new RichTextBox(document);
        box.AppendText("g\nQ");
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        var last = ((Paragraph)document.Blocks.LastBlock!).Inlines.FirstInline!;
        var retained = ReferenceEquals(preceding, document.Blocks.FirstBlock) && ReferenceEquals(paragraph, preceding.NextBlock) && ReferenceEquals(run, paragraph.Inlines.FirstInline);
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(text).IsEqualTo("before\r\nabcg\r\nQ\r\n");
        await Assert.That(retained).IsTrue();
        await Assert.That(last.GetType()).IsEqualTo(typeof(RegisteredRun));
        await Assert.That(((Run)last).FontWeight).IsEqualTo(System.Windows.FontWeights.Bold);
    }

    /// <summary>Unknown custom run types are rejected before a multiline append mutates any scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredSplitPreservesDocument()
    {
        var run = new UnknownRun<Guid> { Text = "abc" };
        var paragraph = new Paragraph(run);
        var document = new FlowDocument(paragraph);
        var box = new RichTextBox(document);
        var events = 0;
        box.TextChanged += (_, _) => events++;
        var rejected = false;
        try
        {
            box.AppendText("g\nQ");
        }
        catch (RuntimeTypeRegistrationException)
        {
            rejected = true;
        }

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        var retained = ReferenceEquals(paragraph, document.Blocks.FirstBlock) && ReferenceEquals(run, paragraph.Inlines.FirstInline);
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(rejected).IsTrue();
        await Assert.That(text).IsEqualTo("abc\r\n");
        await Assert.That(retained).IsTrue();
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(box.CanUndo).IsFalse();
    }

    /// <summary>A closed generic run that has no split-type registration.</summary>
    /// <typeparam name="T">The unused identity parameter.</typeparam>
    public sealed class UnknownRun<T> : Run
    {
        /// <summary>Gets or sets the generic run's identity value.</summary>
        public T? Identity { get; set; }
    }

    /// <summary>A custom run with preserved constructor metadata.</summary>
    public sealed class RegisteredRun : Run;
}
