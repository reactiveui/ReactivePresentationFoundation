// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks inherited language values and their observable framework layout behavior.</summary>
public sealed class FrameworkLanguageApiParityInheritanceTests
{
    /// <summary>The layout constraint used to establish a valid measure before changing language.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The first inherited language tag.</summary>
    private const string FrenchLanguageTag = "fr-FR";

    /// <summary>The second inherited language tag.</summary>
    private const string GermanLanguageTag = "de-DE";

    /// <summary>The local language tag.</summary>
    private const string JapaneseLanguageTag = "ja-JP";

    /// <summary>Framework and content descendants inherit, override, clear and reparent through real ownership.</summary>
    /// <param name="content">Whether the owned child is nonvisual.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InheritedLanguageTracksLocalOverrideAndReparenting(bool content)
    {
        var french = XmlLanguage.GetLanguage(FrenchLanguageTag);
        var german = XmlLanguage.GetLanguage(GermanLanguageTag);
        var japanese = XmlLanguage.GetLanguage(JapaneseLanguageTag);
        var italian = XmlLanguage.GetLanguage("it-IT");
        DependencyObject child = content ? new Run("text") : new Border();
        var first = new ContentControl { Language = french, Content = child };
        var inherited = child.GetValue(FrameworkElement.LanguageProperty);
        var inheritedLocal = child.ReadLocalValue(FrameworkElement.LanguageProperty);
        first.Language = german;
        var updated = child.GetValue(FrameworkElement.LanguageProperty);
        child.SetValue(FrameworkElement.LanguageProperty, japanese);
        first.Language = italian;
        var overridden = child.GetValue(FrameworkElement.LanguageProperty);
        child.ClearValue(FrameworkElement.LanguageProperty);
        var restored = child.GetValue(FrameworkElement.LanguageProperty);
        first.Content = null;
        var detached = child.GetValue(FrameworkElement.LanguageProperty);
        var second = new ContentControl { Language = french, Content = child };
        var reparented = child.GetValue(FrameworkElement.LanguageProperty);
        child.SetValue(FrameworkElement.LanguageProperty, null);
        second.Language = german;
        var nullOverride = child.GetValue(FrameworkElement.LanguageProperty);
        var nullLocal = child.ReadLocalValue(FrameworkElement.LanguageProperty);
        child.ClearValue(FrameworkElement.LanguageProperty);
        var restoredAfterNull = child.GetValue(FrameworkElement.LanguageProperty);
        await Assert.That(inherited).IsSameReferenceAs(french);
        await Assert.That(inheritedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(updated).IsSameReferenceAs(german);
        await Assert.That(overridden).IsSameReferenceAs(japanese);
        await Assert.That(restored).IsSameReferenceAs(italian);
        await Assert.That(detached).IsSameReferenceAs(XmlLanguage.GetLanguage("en-US"));
        await Assert.That(reparented).IsSameReferenceAs(french);
        await Assert.That(nullOverride).IsNull();
        await Assert.That(nullLocal).IsNull();
        await Assert.That(restoredAfterNull).IsSameReferenceAs(german);
    }

    /// <summary>Nonvisual document ownership carries the same property down multiple content levels.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentLanguageInheritsThroughDocumentOwnership()
    {
        var run = new Run("text");
        var paragraph = new Paragraph(run);
        var french = XmlLanguage.GetLanguage(FrenchLanguageTag);
        var japanese = XmlLanguage.GetLanguage(JapaneseLanguageTag);
        var document = new FlowDocument(paragraph) { Language = french };
        var paragraphInherited = paragraph.Language;
        var runInherited = run.Language;
        paragraph.Language = japanese;
        var runOverridden = run.Language;
        paragraph.ClearValue(FrameworkContentElement.LanguageProperty);
        var runRestored = run.Language;
        document.Language = XmlLanguage.GetLanguage(GermanLanguageTag);
        var runUpdated = run.Language;
        await Assert.That(paragraphInherited).IsSameReferenceAs(french);
        await Assert.That(runInherited).IsSameReferenceAs(french);
        await Assert.That(runOverridden).IsSameReferenceAs(japanese);
        await Assert.That(runRestored).IsSameReferenceAs(french);
        await Assert.That(runUpdated).IsSameReferenceAs(document.Language);
    }

    /// <summary>A real language change invalidates an already measured owner, and clearing restores its default.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalLanguageChangeInvalidatesMeasure()
    {
        var element = new Border();
        element.Measure(new(LayoutExtent, LayoutExtent));
        var initiallyValid = element.IsMeasureValid;
        element.Language = XmlLanguage.GetLanguage(FrenchLanguageTag);
        var invalidAfterSet = !element.IsMeasureValid;
        element.Measure(new(LayoutExtent, LayoutExtent));
        var validAfterMeasure = element.IsMeasureValid;
        element.ClearValue(FrameworkElement.LanguageProperty);
        var invalidAfterClear = !element.IsMeasureValid;
        await Assert.That(initiallyValid).IsTrue();
        await Assert.That(invalidAfterSet).IsTrue();
        await Assert.That(validAfterMeasure).IsTrue();
        await Assert.That(invalidAfterClear).IsTrue();
    }

    /// <summary>A changed inherited value invalidates descendant measure without requiring a language getter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedLanguageChangeInvalidatesDescendantMeasure()
    {
        var child = new Border();
        var parent = new Border { Child = child };
        parent.Measure(new(LayoutExtent, LayoutExtent));
        var initiallyValid = child.IsMeasureValid;
        parent.Language = XmlLanguage.GetLanguage(FrenchLanguageTag);
        var invalidAfterInheritance = !child.IsMeasureValid;
        parent.Measure(new(LayoutExtent, LayoutExtent));
        var validAfterMeasure = child.IsMeasureValid;
        child.Language = XmlLanguage.GetLanguage(JapaneseLanguageTag);
        parent.Measure(new(LayoutExtent, LayoutExtent));
        child.Measure(new(LayoutExtent, LayoutExtent));
        var localValidBeforeParentChange = child.IsMeasureValid;
        parent.Language = XmlLanguage.GetLanguage(GermanLanguageTag);
        var localStillValid = child.IsMeasureValid;
        await Assert.That(initiallyValid).IsTrue();
        await Assert.That(invalidAfterInheritance).IsTrue();
        await Assert.That(validAfterMeasure).IsTrue();
        await Assert.That(localValidBeforeParentChange).IsTrue();
        await Assert.That(localStillValid).IsTrue();
    }
}
