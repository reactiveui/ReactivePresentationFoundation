// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that the focus visual of a focused element, or of a focused content element, is an adorner in the adorner layer above it
/// that is shown and hidden with the state of the keyboard navigation, as in WPF.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationFocusVisualTests
{
    /// <summary>The stroke width that marks the borders that a test cue draws.</summary>
    private const double CueThickness = 3;

    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The width of a text block that wraps a link onto several lines.</summary>
    private const double NarrowWidth = 60;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text metrics and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previous;
    }

    /// <summary>ShowFocusVisual of WPF: keyboard focus on an element adorns it with the focus visual in the adorner layer above it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusAddsAnAdornerToTheLayerOfTheElement()
    {
        var (decorator, first, second) = CreateButtons();
        _ = first.Focus();

        _ = Press(first, Key.Tab);
        decorator.UpdateLayout();
        var layer = AdornerLayer.GetAdornerLayer(second)!;

        await Assert.That(layer.GetAdorners(second)).IsNotNull();
        await Assert.That(layer.GetAdorners(second)!.Length).IsEqualTo(1);
        await Assert.That(layer.GetAdorners(first)).IsNull();
        await Assert.That(CountCueBorders(decorator)).IsEqualTo(1);
    }

    /// <summary>HideFocusVisual of WPF: the adorner is removed when focus leaves the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheAdornerIsRemovedWhenFocusMovesOn()
    {
        var (decorator, first, second) = CreateButtons();
        _ = first.Focus();
        _ = Press(first, Key.Tab);
        var layer = AdornerLayer.GetAdornerLayer(second)!;

        _ = Press(second, Key.Tab);
        decorator.UpdateLayout();

        await Assert.That(layer.GetAdorners(second)).IsNull();
        await Assert.That(layer.GetAdorners(first)).IsNotNull();
    }

    /// <summary>The raw UI state of Windows: pointer input removes the adorner of the focused element, and keyboard input shows it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerInputRemovesTheAdornerAndTheKeyboardShowsItAgain()
    {
        var (_, first, second) = CreateButtons();
        _ = first.Focus();
        _ = Press(first, Key.Tab);
        var layer = AdornerLayer.GetAdornerLayer(second)!;
        var shown = layer.GetAdorners(second);

        second.DispatchPointerPressed(new(1, 1));
        var hidden = layer.GetAdorners(second);
        _ = Press(second, Key.Right);
        var shownAgain = layer.GetAdorners(second);

        await Assert.That(shown).IsNotNull();
        await Assert.That(hidden).IsNull();
        await Assert.That(shownAgain).IsNotNull();
    }

    /// <summary>ShowFocusVisual of WPF: an element whose focus visual style is null gets no adorner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANullFocusVisualStyleAddsNoAdorner()
    {
        var (_, first, second) = CreateButtons();
        second.FocusVisualStyle = null;
        _ = first.Focus();

        _ = Press(first, Key.Tab);

        await Assert.That(AdornerLayer.GetAdornerLayer(second)!.GetAdorners(second)).IsNull();
    }

    /// <summary>ShowFocusVisual of WPF: changing the focus visual style of the focused element replaces its adorner with one that uses the new style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheStyleOfTheFocusedElementReplacesTheAdorner()
    {
        var (decorator, first, second) = CreateButtons();
        _ = first.Focus();
        _ = Press(first, Key.Tab);
        var layer = AdornerLayer.GetAdornerLayer(second)!;
        var before = layer.GetAdorners(second)![0];

        second.FocusVisualStyle = null;
        var removed = layer.GetAdorners(second);
        second.FocusVisualStyle = CreateCueStyle();
        decorator.UpdateLayout();

        await Assert.That(removed).IsNull();
        await Assert.That(layer.GetAdorners(second)![0]).IsNotSameReferenceAs(before);
        await Assert.That(CountCueBorders(decorator)).IsEqualTo(1);
    }

    /// <summary>The renderer path: an element that has an adorner layer is not drawn a second time by the renderer, and one without a layer still is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheRendererDrawsTheFocusVisualOnlyWhereNoAdornerLayerExists()
    {
        var (_, first, second) = CreateButtons();
        _ = first.Focus();
        _ = Press(first, Key.Tab);
        var panel = new StackPanel();
        var other = Stack(panel);
        other.FocusVisualStyle = CreateCueStyle();
        _ = Arrange(panel);
        _ = Keyboard.Focus(other);
        _ = Press(other, Key.Right);

        await Assert.That(((IFocusVisualProvider)second).CreateFocusVisual()).IsNull();
        await Assert.That(((IFocusVisualProvider)other).CreateFocusVisual()).IsNotNull();
    }

    /// <summary>ShowFocusVisual of WPF: a focused content element is adorned over the rectangles that its host gives it, one for each line it covers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFocusedLinkIsAdornedOverEveryRectangleOfItsText()
    {
        var link = new Hyperlink(new Run("onelinkthatwraps")) { NavigateUri = new(LinkAddress), FocusVisualStyle = CreateCueStyle() };
        var block = new TextBlock { FontSize = Em, Width = NarrowWidth, TextWrapping = TextWrapping.Wrap };
        block.Inlines.Add(new Run("ab"));
        block.Inlines.Add(link);
        var panel = new StackPanel { Background = Brushes.Transparent };
        _ = Stack(panel);
        _ = panel.Children.Add(block);
        var decorator = new AdornerDecorator { Child = panel };
        decorator.Measure(new(Surface, Surface));
        decorator.Arrange(new(0, 0, Surface, Surface));
        var first = (Button)panel.Children[0];
        _ = first.Focus();

        _ = Press(first, Key.Tab);
        decorator.UpdateLayout();
        var layer = AdornerLayer.GetAdornerLayer(block)!;
        var rectangles = ((IContentHost)block).GetRectangles(link);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(link);
        await Assert.That(layer.GetAdorners(block)!.Length).IsEqualTo(1);
        await Assert.That(rectangles.Count).IsGreaterThan(1);
        await Assert.That(CountCueBorders(decorator)).IsEqualTo(rectangles.Count);

        _ = Press(link, Key.Tab);
        await Assert.That(layer.GetAdorners(block)).IsNull();
    }

    /// <summary>Counts the borders of the test cue below a visual.</summary>
    /// <param name="root">The root of the search.</param>
    /// <returns>The number of borders that have the thickness of the test cue.</returns>
    private static int CountCueBorders(Visual root)
    {
        var count = root is Border { BorderThickness.Left: CueThickness } ? 1 : 0;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            count += CountCueBorders((Visual)VisualTreeHelper.GetChild(root, index));
        }

        return count;
    }

    /// <summary>Creates a focus visual style whose template is a border of a known thickness.</summary>
    /// <returns>The style.</returns>
    private static Style CreateCueStyle()
    {
        var template = new ControlTemplate
        {
            TargetType = typeof(Control),
            Factory = static _ => new Border { BorderBrush = Brushes.Cyan, BorderThickness = new(CueThickness) },
        };
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates two buttons that use the test cue, in an adorner decorator that is laid out.</summary>
    /// <returns>The decorator and the buttons.</returns>
    private static (AdornerDecorator Decorator, Button First, Button Second) CreateButtons()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        first.FocusVisualStyle = CreateCueStyle();
        second.FocusVisualStyle = CreateCueStyle();
        var decorator = new AdornerDecorator { Child = panel };
        decorator.Measure(new(Surface, Surface));
        decorator.Arrange(new(0, 0, Surface, Surface));
        return (decorator, first, second);
    }
}
