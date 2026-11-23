// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the UI Automation text pattern of the flow document viewers, of a text block and of a password box.</summary>
[NotInParallel]
public sealed class FlowViewerTextPatternTests
{
    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The width of the layout.</summary>
    private const double LayoutWidth = 300;

    /// <summary>The height of the layout.</summary>
    private const double LayoutHeight = 200;

    /// <summary>The number of values of one bounding rectangle.</summary>
    private const int NumbersPerRectangle = 4;

    /// <summary>The second word of the text.</summary>
    private const string World = "world";

    /// <summary>The first word of the text.</summary>
    private const string Hello = "Hello";

    /// <summary>The number of characters before the second word.</summary>
    private const int SixCharacters = 6;

    /// <summary>The text of the documents.</summary>
    private const string Sample = "Hello world";

    /// <summary>The password of the password box.</summary>
    private const string Secret = "secret";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The scroll viewer of a flow document exposes the text of its document, with the viewer as the enclosing element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheScrollViewerExposesTheText()
    {
        var viewer = new FlowDocumentScrollViewer { Document = CreateDocument() };
        UiaTextTestSupport.Layout(viewer, LayoutWidth, LayoutHeight);
        var peer = UIElementAutomationPeer.CreatePeerForElement(viewer)!;
        var text = (ITextProvider)peer.GetPattern(PatternInterface.Text)!;
        var word = text.DocumentRange.FindText(World, false, false);
        word.Select();

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(Sample);
        await Assert.That(text.SupportedTextSelection).IsEqualTo(SupportedTextSelection.Single);
        await Assert.That(UiaTextTestSupport.SelectedText(text)).IsEqualTo(World);
        await Assert.That(word.GetEnclosingElement().GetPropertyValue(AutomationElementIdentifiers.ClassNameProperty.Id)).IsEqualTo(nameof(FlowDocumentScrollViewer));
    }

    /// <summary>The page viewer exposes the text of its document and selects text of it, which has no rectangles without a page layout.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThePageViewerExposesTheText()
    {
        var viewer = new FlowDocumentPageViewer { Document = CreateDocument() };
        UiaTextTestSupport.Layout(viewer, LayoutWidth, LayoutHeight);
        var text = (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(viewer)!.GetPattern(PatternInterface.Text)!;
        text.DocumentRange.FindText(Hello, false, false).Select();

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(Sample);
        await Assert.That(viewer.Selection.Text).IsEqualTo(Hello);
        await Assert.That(UiaTextTestSupport.SelectedText(text)).IsEqualTo(Hello);
    }

    /// <summary>A text block exposes its text without a selection and with the rectangles of its lines.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ATextBlockExposesItsText()
    {
        var block = new TextBlock { Text = Sample, FontSize = Em };
        UiaTextTestSupport.Layout(block, LayoutWidth, LayoutHeight);
        var text = UiaTextTestSupport.TextOf(block);
        var word = text.DocumentRange.FindText(World, false, false);
        word.ExpandToEnclosingUnit(TextUnit.Word);
        var rectangles = word.GetBoundingRectangles();

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(Sample);
        await Assert.That(text.SupportedTextSelection).IsEqualTo(SupportedTextSelection.None);
        await Assert.That(() => text.GetSelection()).Throws<InvalidOperationException>();
        await Assert.That(() => word.Select()).Throws<InvalidOperationException>();
        await Assert.That(rectangles.Length).IsEqualTo(NumbersPerRectangle);
        await Assert.That(rectangles[0]).IsEqualTo(SixCharacters * Em);
    }

    /// <summary>A password box exposes one password character for each character of the password, never the password.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APasswordBoxExposesOnlyTheMask()
    {
        var box = new PasswordBox { Password = Secret, FontSize = Em };
        UiaTextTestSupport.Layout(box, LayoutWidth, LayoutHeight);
        var peer = UIElementAutomationPeer.CreatePeerForElement(box)!;
        var text = (ITextProvider)peer.GetPattern(PatternInterface.Text)!;
        box.SelectAll();
        var mask = new string(box.PasswordChar, Secret.Length);

        await Assert.That(text.DocumentRange.GetText(-1)).IsEqualTo(mask);
        await Assert.That(UiaTextTestSupport.SelectedText(text)).IsEqualTo(mask);
        await Assert.That(text.DocumentRange.GetText(-1)).DoesNotContain(Secret);
        await Assert.That(() => ((IValueProvider)peer).Value).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a document of one paragraph.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument()
    {
        var document = UiaTextTestSupport.Doc(UiaTextTestSupport.Para(new Run(Sample)));
        document.FontSize = Em;
        return document;
    }
}
#endif
