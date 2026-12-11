// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the plain text of a range that holds a block container: WPF writes a space for the embedded object and a paragraph break after it (TextRangeBase.GetTextInternal).</summary>
[NotInParallel]
public sealed class FlowBlockContainerPlainTextTests
{
    /// <summary>The width of the element of the container.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element of the container.</summary>
    private const double ElementHeight = 20;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The text of a document with a container between two paragraphs holds a space for the element and a break after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerWritesASpaceAndAParagraphBreak()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))), TextParagraph("cd"));

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).IsEqualTo("ab\r\n \r\ncd\r\n");
    }

    /// <summary>A container without an element writes only the paragraph break, because WPF has no embedded object symbol for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerWithoutAnElementWritesOnlyTheBreak()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(), TextParagraph("cd"));

        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).IsEqualTo("ab\r\n\r\ncd\r\n");
    }
}
