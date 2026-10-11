// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the attached number substitution properties inherit on framework elements and content elements, as WPF registers them.</summary>
public sealed class NumberSubstitutionInheritanceTests
{
    /// <summary>The culture the inheritance tests override the digits with.</summary>
    private const string OverrideCulture = "ar-SA";

    /// <summary>The three text hosts and a content element read what a parent sets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextHostsReadTheValuesOfTheirParent()
    {
        var parent = new StackPanel();
        var box = new TextBox();
        var password = new PasswordBox();
        var block = new TextBlock();
        var access = new AccessText();
        foreach (var child in new FrameworkElement[] { box, password, block, access })
        {
            _ = parent.Children.Add(child);
        }

        var culture = CultureInfo.GetCultureInfo(OverrideCulture);
        NumberSubstitution.SetCultureSource(parent, NumberCultureSource.Override);
        NumberSubstitution.SetCultureOverride(parent, culture);
        NumberSubstitution.SetSubstitution(parent, NumberSubstitutionMethod.Traditional);
        foreach (var child in new FrameworkElement[] { box, password, block, access })
        {
            await Assert.That(NumberSubstitution.GetCultureSource(child)).IsEqualTo(NumberCultureSource.Override);
            await Assert.That(NumberSubstitution.GetCultureOverride(child)).IsSameReferenceAs(culture);
            await Assert.That(NumberSubstitution.GetSubstitution(child)).IsEqualTo(NumberSubstitutionMethod.Traditional);
        }
    }

    /// <summary>The runs of a document read the values of the document, and a local value on the run wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunsReadTheValuesOfTheirDocument()
    {
        var run = new Run("123");
        var local = new Run("456");
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(run);
        paragraph.Inlines.Add(local);
        var document = new FlowDocument(paragraph);
        NumberSubstitution.SetSubstitution(local, NumberSubstitutionMethod.European);
        NumberSubstitution.SetSubstitution(document, NumberSubstitutionMethod.Traditional);
        await Assert.That(NumberSubstitution.GetSubstitution(run)).IsEqualTo(NumberSubstitutionMethod.Traditional);
        await Assert.That(NumberSubstitution.GetSubstitution(local)).IsEqualTo(NumberSubstitutionMethod.European);
    }

    /// <summary>Elements default to the user culture and content elements to the culture of the text, and no text control registers its own metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndMetadataComeFromTheFrameworkBaseTypes()
    {
        await Assert.That(NumberSubstitution.GetCultureSource(new TextBox())).IsEqualTo(NumberCultureSource.User);
        await Assert.That(NumberSubstitution.GetCultureSource(new TextBlock())).IsEqualTo(NumberCultureSource.User);
        await Assert.That(NumberSubstitution.GetCultureSource(new Run())).IsEqualTo(NumberCultureSource.Text);
        var property = NumberSubstitution.CultureSourceProperty;
        await Assert.That(property.GetMetadata(typeof(TextBox))).IsSameReferenceAs(property.GetMetadata(typeof(FrameworkElement)));
        await Assert.That(property.GetMetadata(typeof(PasswordBox))).IsSameReferenceAs(property.GetMetadata(typeof(FrameworkElement)));
        await Assert.That(property.GetMetadata(typeof(Run))).IsSameReferenceAs(property.GetMetadata(typeof(FrameworkContentElement)));
        await Assert.That(((FrameworkPropertyMetadata)property.GetMetadata(typeof(TextBox))).Inherits).IsTrue();
    }
}
