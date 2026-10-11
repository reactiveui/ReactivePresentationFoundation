// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the messages, attributes and automation of fixed pages and documents against WPF.</summary>
public sealed class FixedPageBehaviorTests
{
    /// <summary>The message for a child that is not a UI element.</summary>
    private const string NotAnElement = "Parameter is unexpected type 'System.Object'. Expected type is 'System.Windows.UIElement'.";

    /// <summary>The message for a child that is not a page content.</summary>
    private const string NotAPageContent = "Parameter is unexpected type 'System.Object'. Expected type is 'System.Windows.Documents.PageContent'.";

    /// <summary>The message for text where text is not valid.</summary>
    private const string TextNotValid = "'content' text cannot be added because text is not valid in this element.";

    /// <summary>The message for a page content added while the previous one is still loading.</summary>
    private const string PreviousPageLoading = "Cannot add PageContent while previous partial page is still loading.";

    /// <summary>The page number that the page view of the automation test shows.</summary>
    private const int ShownPage = 2;

    /// <summary>Adding a child that is not a UI element to a page throws with the WPF message and names the parameter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageRejectsAChildThatIsNotAnElement()
    {
        var error = await Assert.That(static () => ((IAddChild)new FixedPage()).AddChild(new())).ThrowsExactly<ArgumentException>();

        await Assert.That(error!.Message).StartsWith(NotAnElement);
        await Assert.That(error.ParamName).IsEqualTo("value");
    }

    /// <summary>Adding text to a page throws with the WPF message; white space is accepted.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageRejectsText()
    {
        var page = (IAddChild)new FixedPage();
        page.AddText(" \r\n");

        var error = await Assert.That(() => page.AddText("content")).ThrowsExactly<ArgumentException>();

        await Assert.That(error!.Message).IsEqualTo(TextNotValid);
    }

    /// <summary>Adding a child that is not a page content to a document throws with the WPF message.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentRejectsAChildThatIsNotAPageContent()
    {
        var error = await Assert.That(static () => ((IAddChild)new FixedDocument()).AddChild(new())).ThrowsExactly<ArgumentException>();

        await Assert.That(error!.Message).StartsWith(NotAPageContent);
    }

    /// <summary>Adding text to a document throws with the WPF message; white space is accepted.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentRejectsText()
    {
        var document = (IAddChild)new FixedDocument();
        document.AddText(" ");

        var error = await Assert.That(() => document.AddText("content")).ThrowsExactly<ArgumentException>();

        await Assert.That(error!.Message).IsEqualTo(TextNotValid);
    }

    /// <summary>A second page content that is still loading is refused with the WPF message.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentRefusesASecondPageThatIsStillLoading()
    {
        var document = (IAddChild)new FixedDocument();
        var first = new PageContent();
        var second = new PageContent();
        ((ISupportInitialize)first).BeginInit();
        ((ISupportInitialize)second).BeginInit();
        document.AddChild(first);

        var error = await Assert.That(() => document.AddChild(second)).ThrowsExactly<InvalidOperationException>();

        await Assert.That(error!.Message).IsEqualTo(PreviousPageLoading);
    }

    /// <summary>The getters of the attached offsets convert their markup values as lengths and are browsable for children.</summary>
    /// <param name="name">The name of the getter.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("GetLeft")]
    [Arguments("GetTop")]
    [Arguments("GetRight")]
    [Arguments("GetBottom")]
    public async Task OffsetGettersCarryTheWpfAttributes(string name)
    {
        var getter = typeof(FixedPage).GetMethod(name)!;

        await Assert.That(getter.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).Contains("System.Windows.LengthConverter");
        await Assert.That(getter.GetCustomAttribute<AttachedPropertyBrowsableForChildrenAttribute>()).IsNotNull();
    }

    /// <summary>The getter of the navigation address is browsable for children.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NavigateUriGetterIsBrowsableForChildren()
    {
        await Assert.That(typeof(FixedPage).GetMethod("GetNavigateUri")!.GetCustomAttribute<AttachedPropertyBrowsableForChildrenAttribute>()).IsNotNull();
    }

    /// <summary>The peer of a document has the class name Document, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentPeerHasTheClassNameDocument()
    {
        var peer = new DocumentAutomationPeer(new FixedDocument());

        await Assert.That(peer.GetClassName()).IsEqualTo("Document");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Document);
    }

    /// <summary>The peer of a page view has no children, takes its automation id from the page number, and is a custom element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageViewPeerIdentifiesThePageAndHasNoChildren()
    {
        var view = new DocumentPageView { PageNumber = ShownPage };
        var peer = new DocumentPageViewAutomationPeer(view);

        await Assert.That(peer.GetAutomationId()).IsEqualTo("DocumentPage3");
        await Assert.That(peer.GetChildren()?.Count ?? 0).IsEqualTo(0);
        await Assert.That(peer.GetClassName()).IsEqualTo("DocumentPageView");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        view.Name = "shown";
        await Assert.That(new DocumentPageViewAutomationPeer(view).GetAutomationId()).IsEqualTo("shown");
    }
}
#endif
