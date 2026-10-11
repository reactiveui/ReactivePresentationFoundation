// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks resource lookups below an element whose style is a <c>DynamicResource</c>, as the scroll viewer in the template of a grid view has:
/// the implicit style selections are cached, and they follow the resource and the reference when either changes.
/// </summary>
[NotInParallel]
public sealed class DynamicResourceStyleLookupCacheTests
{
    /// <summary>The key of the style that the reference resolves.</summary>
    private const string StyleKey = "ReferencedStyle";

    /// <summary>The key of a second style that the reference can name instead.</summary>
    private const string OtherStyleKey = "OtherReferencedStyle";

    /// <summary>A key that no dictionary holds.</summary>
    private const string MissingKey = "MissingResource";

    /// <summary>The tag that the implicit style of the first referenced style sets.</summary>
    private const string FirstTag = "first";

    /// <summary>The tag that the implicit style of the second referenced style sets.</summary>
    private const string SecondTag = "second";

    /// <summary>The size of the layout.</summary>
    private const double Extent = 300;

    /// <summary>The width of a grid view column.</summary>
    private const double ColumnWidth = 80;

    /// <summary>The number of grid view columns.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of list view items.</summary>
    private const int ItemCount = 3;

    /// <summary>
    /// The bytes that laying out a small grid view may allocate. Without a cache below the <c>DynamicResource</c> style of its scroll viewer it
    /// allocated about 575 MB; with the cache it allocates a few megabytes.
    /// </summary>
    private const long GridViewLayoutBudget = 64L * 1024 * 1024;

    /// <summary>The field that holds the cached implicit style selection of an element.</summary>
    private static readonly FieldInfo SelectionField = typeof(FrameworkElement).GetField("_resourceStyleSelection", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A lookup below a resolved <c>DynamicResource</c> style keeps its implicit style selection rather than walking the scopes again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionBelowAResolvedReferenceIsCached()
    {
        var (root, _, inner) = CreateTree(CreateStyle(FirstTag));
        root.Measure(new(Extent, Extent));

        _ = inner.TryFindResource(MissingKey);

        await Assert.That(SelectionField.GetValue(inner)).IsNotNull();
    }

    /// <summary>Replacing the resource that the reference resolves gives the descendants the implicit styles of the new style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescendantsFollowAReplacedResource()
    {
        var (root, _, inner) = CreateTree(CreateStyle(FirstTag));
        root.Measure(new(Extent, Extent));
        var before = inner.Tag;

        root.Resources[StyleKey] = CreateStyle(SecondTag);
        root.UpdateLayout();

        await Assert.That(before).IsEqualTo(FirstTag);
        await Assert.That(inner.Tag).IsEqualTo(SecondTag);
    }

    /// <summary>Pointing the reference at another key gives the descendants the implicit styles of the style under that key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescendantsFollowANewReference()
    {
        var (root, border, inner) = CreateTree(CreateStyle(FirstTag));
        root.Resources.Add(OtherStyleKey, CreateStyle(SecondTag));
        root.Measure(new(Extent, Extent));
        var before = inner.Tag;

        border.SetResourceReference(FrameworkElement.StyleProperty, OtherStyleKey);
        root.UpdateLayout();

        await Assert.That(before).IsEqualTo(FirstTag);
        await Assert.That(inner.Tag).IsEqualTo(SecondTag);
    }

    /// <summary>Revalidates a content scope moved between two cached implicit style routes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentStyleFollowsAParagraphMovedBetweenResourceOwners()
    {
        var first = new FlowDocument();
        var second = new FlowDocument();
        var firstStyle = new Style(typeof(Paragraph));
        var secondStyle = new Style(typeof(Paragraph));
        firstStyle.Setters.Add(new Setter(FrameworkContentElement.TagProperty, FirstTag));
        secondStyle.Setters.Add(new Setter(FrameworkContentElement.TagProperty, SecondTag));
        first.Resources[typeof(Paragraph)] = firstStyle;
        second.Resources[typeof(Paragraph)] = secondStyle;
        var paragraph = new Paragraph();
        first.Blocks.Add(paragraph);
        var before = paragraph.Tag;

        _ = first.Blocks.Remove(paragraph);
        second.Blocks.Add(paragraph);
        var moved = paragraph.Tag;
        _ = second.Blocks.Remove(paragraph);
        first.Blocks.Add(paragraph);

        await Assert.That(before).IsEqualTo(FirstTag);
        await Assert.That(moved).IsEqualTo(SecondTag);
        await Assert.That(paragraph.Tag).IsEqualTo(FirstTag);
    }

    /// <summary>A list view that shows a grid view, whose scroll viewer takes its style by a <c>DynamicResource</c>, lays out without excess work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GridViewLayoutStaysWithinItsAllocationBudget()
    {
        var view = new GridView();
        for (var index = 0; index < ColumnCount; index++)
        {
            view.Columns.Add(new GridViewColumn { Header = index, Width = ColumnWidth, DisplayMemberBinding = new Binding(nameof(string.Length)) });
        }

        var listView = new ListView { View = view, Width = Extent, Height = Extent };
        for (var index = 0; index < ItemCount; index++)
        {
            _ = listView.Items.Add(MissingKey);
        }

        var host = new StackPanel();
        _ = host.Children.Add(listView);
        var before = GC.GetAllocatedBytesForCurrentThread();

        host.Measure(new(Extent, Extent));
        host.Arrange(new(0, 0, Extent, Extent));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(listView.ActualWidth).IsEqualTo(Extent);
        await Assert.That(allocated).IsLessThan(GridViewLayoutBudget);
    }

    /// <summary>Creates a style for a border whose resources give buttons an implicit style that sets their tag.</summary>
    /// <param name="tag">The tag that the implicit style sets.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(string tag)
    {
        var style = new Style(typeof(Border));
        style.Resources.Add(typeof(Button), new Style(typeof(Button)) { Setters = { new Setter(FrameworkElement.TagProperty, tag) } });
        return style;
    }

    /// <summary>Creates a panel that holds the style under <see cref="StyleKey"/>, a border that references it and a button inside the border.</summary>
    /// <param name="style">The style under <see cref="StyleKey"/>.</param>
    /// <returns>The panel, the border and the button.</returns>
    private static (StackPanel Root, Border Border, Button Inner) CreateTree(Style style)
    {
        var root = new StackPanel();
        root.Resources.Add(StyleKey, style);
        var border = new Border();
        border.SetResourceReference(FrameworkElement.StyleProperty, StyleKey);
        var inner = new Button();
        border.Child = inner;
        _ = root.Children.Add(border);
        return (root, border, inner);
    }
}
#endif
