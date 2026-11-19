// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks that a component resource key of the PresentationUI assembly finds the resources of its generic dictionary.</summary>
public sealed class PresentationUIStyleResourceTests
{
    /// <summary>The identifier of the context menu of the flow document viewers.</summary>
    private const string ContextMenuId = "PUIFlowViewers_ContextMenu";

    /// <summary>The identifier of the style of the flow document reader.</summary>
    private const string ReaderStyleId = "PUIFlowDocumentReader";

    /// <summary>The identifier of the style of the flow document page viewer.</summary>
    private const string PageViewerStyleId = "PUIFlowDocumentPageViewer";

    /// <summary>The number of items of the context menu .</summary>
    private const int MenuItemTotal = 2;

    /// <summary>A style of the generic dictionary is found through the key and is sealed and shared by every lookup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeyFindsASharedSealedStyle()
    {
        var first = new FrameworkElement().TryFindResource(Key(ReaderStyleId)) as Style;
        var second = new FrameworkElement().TryFindResource(Key(ReaderStyleId)) as Style;
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(first!.IsSealed).IsTrue();
    }

    /// <summary>A key of the assembly that no resource has is not found.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnknownIdIsNotFound()
    {
        await Assert.That(new FrameworkElement().TryFindResource(Key("NoSuchResource"))).IsNull();
    }

    /// <summary>The styles of the two viewers are found through their keys, with the target types of the viewers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeysFindTheStylesOfTheViewers()
    {
        var reader = new FrameworkElement().TryFindResource(Key(ReaderStyleId)) as Style;
        var pageViewer = new FrameworkElement().TryFindResource(Key(PageViewerStyleId)) as Style;
        await Assert.That(reader?.TargetType).IsEqualTo(typeof(FlowDocumentReader));
        await Assert.That(pageViewer?.TargetType).IsEqualTo(typeof(FlowDocumentPageViewer));
    }

    /// <summary>The context menu is not shared: each lookup creates a menu with the Copy and Select All items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContextMenuIsCreatedForEachLookup()
    {
        var first = new FrameworkElement().TryFindResource(Key(ContextMenuId)) as ContextMenu;
        var second = new FrameworkElement().TryFindResource(Key(ContextMenuId)) as ContextMenu;
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(first!.Items.Count).IsEqualTo(MenuItemTotal);
        await Assert.That(((MenuItem)first.Items[0]!).Command).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(((MenuItem)first.Items[1]!).Command).IsSameReferenceAs(ApplicationCommands.SelectAll);
    }

    /// <summary>Creates the key of a resource of the PresentationUI assembly.</summary>
    /// <param name="id">The resource identifier.</param>
    /// <returns>The key.</returns>
    private static ComponentResourceKey Key(string id) => new(typeof(PresentationUIStyleResources), id);
}
#endif
