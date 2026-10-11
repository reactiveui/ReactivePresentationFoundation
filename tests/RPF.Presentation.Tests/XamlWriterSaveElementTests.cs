// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Tests that XamlWriter.Save writes elements, content, panels and attached properties, and that the output loads back.</summary>
[NotInParallel]
public sealed class XamlWriterSaveElementTests
{
    /// <summary>The presentation namespace declaration of the root element.</summary>
    private const string PresentationDeclaration = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"";

    /// <summary>The text of the button.</summary>
    private const string ButtonText = "Hello";

    /// <summary>The width of the canvas.</summary>
    private const double CanvasWidth = 100;

    /// <summary>The width of the rectangle.</summary>
    private const double RectangleWidth = 10;

    /// <summary>The height of the rectangle.</summary>
    private const double RectangleHeight = 20;

    /// <summary>The left offset of the rectangle.</summary>
    private const double LeftOffset = 5;

    /// <summary>The top offset of the rectangle.</summary>
    private const double TopOffset = 7;

    /// <summary>The height of the row definition.</summary>
    private const double RowHeight = 30;

    /// <summary>The angle of the gradient.</summary>
    private const double GradientAngle = 45;

    /// <summary>The top thickness side.</summary>
    private const double Top = 2;

    /// <summary>The right thickness side.</summary>
    private const double Right = 3;

    /// <summary>The bottom thickness side.</summary>
    private const double Bottom = 4;

    /// <summary>The corner radius.</summary>
    private const double Radius = 5;

    /// <summary>The number of inlines of the text block.</summary>
    private const int InlineCount = 4;

    /// <summary>The number of items of the list box.</summary>
    private const int ItemCount = 2;

    /// <summary>Verifies the exact output of a button with text content (MarkupWriter.WriteItem and IsContentProperty).</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ButtonWithContentWritesTextContent()
    {
        var xaml = XamlWriter.Save(new Button { Content = ButtonText });

        await Assert.That(xaml).IsEqualTo($"<Button {PresentationDeclaration}>Hello</Button>");
    }

    /// <summary>Verifies the text of a button survives a round trip.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ButtonContentRoundTrips()
    {
        var button = (Button)XamlReader.Parse(XamlWriter.Save(new Button { Content = ButtonText, IsEnabled = false }));

        await Assert.That(button.Content).IsEqualTo(ButtonText);
        await Assert.That(button.IsEnabled).IsFalse();
    }

    /// <summary>Verifies the children of a canvas and their attached properties are written and loaded.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CanvasWritesChildrenAndAttachedProperties()
    {
        var canvas = new Canvas { Width = CanvasWidth };
        var rectangle = new Rectangle { Width = RectangleWidth, Height = RectangleHeight };
        Canvas.SetLeft(rectangle, LeftOffset);
        Canvas.SetTop(rectangle, TopOffset);
        _ = canvas.Children.Add(rectangle);

        var xaml = XamlWriter.Save(canvas);
        var loaded = (Canvas)XamlReader.Parse(xaml);
        var loadedRectangle = (Rectangle)loaded.Children[0];

        await Assert.That(xaml).Contains("<Rectangle ");
        await Assert.That(xaml).Contains("Canvas.Left=\"5\"");
        await Assert.That(xaml).Contains("Canvas.Top=\"7\"");
        await Assert.That(loaded.Width).IsEqualTo(CanvasWidth);
        await Assert.That(loaded.Children.Count).IsEqualTo(1);
        await Assert.That(loadedRectangle.Width).IsEqualTo(RectangleWidth);
        await Assert.That(Canvas.GetLeft(loadedRectangle)).IsEqualTo(LeftOffset);
        await Assert.That(Canvas.GetTop(loadedRectangle)).IsEqualTo(TopOffset);
    }

    /// <summary>Verifies the definitions of a grid and the attached row and column of a child.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task GridWritesDefinitionsAndAttachedProperties()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = new(RowHeight) });
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new());
        var button = new Button();
        Grid.SetRow(button, 0);
        Grid.SetColumn(button, 1);
        _ = grid.Children.Add(button);

        var xaml = XamlWriter.Save(grid);
        var loaded = (Grid)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("<Grid.RowDefinitions><RowDefinition Height=\"30\" /></Grid.RowDefinitions>");
        await Assert.That(loaded.RowDefinitions.Count).IsEqualTo(1);
        var expectedHeight = new GridLength(RowHeight);
        await Assert.That(loaded.RowDefinitions[0].Height).IsEqualTo(expectedHeight);
        await Assert.That(loaded.ColumnDefinitions.Count).IsEqualTo(ItemCount);
        await Assert.That(Grid.GetColumn(loaded.Children[0])).IsEqualTo(1);
    }

    /// <summary>Verifies a stack panel inside a border keeps its brushes, thickness and corner radius.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BorderWithBrushesRoundTrips()
    {
        var stack = new StackPanel { Orientation = Orientation.Horizontal };
        _ = stack.Children.Add(new Button { Content = "A" });
        var border = new Border
        {
            Child = stack,
            Background = Brushes.Red,
            BorderBrush = new LinearGradientBrush(Colors.Red, Colors.Blue, GradientAngle),
            BorderThickness = new(1, Top, Right, Bottom),
            CornerRadius = new(Radius),
        };

        var xaml = XamlWriter.Save(border);
        var loaded = (Border)XamlReader.Parse(xaml);
        var background = loaded.Background as SolidColorBrush;
        var gradient = loaded.BorderBrush as LinearGradientBrush;
        var loadedStack = loaded.Child as StackPanel;

        await Assert.That(xaml).Contains("Background=\"#FFFF0000\"");
        await Assert.That(xaml).Contains("BorderThickness=\"1,2,3,4\"");
        await Assert.That(xaml).Contains("<GradientStop Color=\"#FF0000FF\" Offset=\"1\" />");
        await Assert.That(background!.Color).IsEqualTo(Colors.Red);
        await Assert.That(loaded.BorderThickness).IsEqualTo(border.BorderThickness);
        await Assert.That(loaded.CornerRadius).IsEqualTo(border.CornerRadius);
        await Assert.That(gradient!.GradientStops.Count).IsEqualTo(ItemCount);
        await Assert.That(gradient.GradientStops[1].Color).IsEqualTo(Colors.Blue);
        await Assert.That(loadedStack!.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(((Button)loadedStack.Children[0]).Content).IsEqualTo("A");
    }

    /// <summary>Verifies the inlines of a text block, including a line break and a hyperlink.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TextBlockWritesInlines()
    {
        var text = new TextBlock();
        text.Inlines.Add(new Run("a "));
        text.Inlines.Add(new Bold(new Run("b")));
        text.Inlines.Add(new LineBreak());
        text.Inlines.Add(new Hyperlink(new Run("link")));

        var xaml = XamlWriter.Save(text);
        var inlines = new List<Inline>(((TextBlock)XamlReader.Parse(xaml)).Inlines);

        await Assert.That(xaml).Contains("<LineBreak />");
        await Assert.That(xaml).Contains("<Run xml:space=\"preserve\">a </Run>");
        await Assert.That(xaml).Contains("<Hyperlink><Run>link</Run></Hyperlink>");
        await Assert.That(inlines.Count).IsEqualTo(InlineCount);
        await Assert.That(inlines[1]).IsTypeOf<Bold>();
        await Assert.That(inlines[ItemCount]).IsTypeOf<LineBreak>();
        await Assert.That(inlines[InlineCount - 1]).IsTypeOf<Hyperlink>();
    }

    /// <summary>Verifies a list box writes its string and container items.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ListBoxWritesItems()
    {
        var list = new ListBox();
        _ = list.Items.Add("one");
        _ = list.Items.Add(new ListBoxItem { Content = "two" });

        var xaml = XamlWriter.Save(list);
        var loaded = (ListBox)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("<s:String>one</s:String>");
        await Assert.That(xaml).Contains("<ListBoxItem>two</ListBoxItem>");
        await Assert.That(loaded.Items.Count).IsEqualTo(ItemCount);
        await Assert.That(loaded.Items[0]).IsEqualTo("one");
        await Assert.That(((ListBoxItem)loaded.Items[1]!).Content).IsEqualTo("two");
    }

    /// <summary>Verifies the name and the language of an element are written as attributes.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NameAndLanguageAreWrittenAsAttributes()
    {
        var button = new Button { Name = "b1", Language = XmlLanguage.GetLanguage("de-DE") };

        var xaml = XamlWriter.Save(button);

        await Assert.That(xaml).Contains(" Name=\"b1\"");
        await Assert.That(xaml).Contains(" xml:lang=\"de-de\"");
        await Assert.That(((Button)XamlReader.Parse(xaml)).Language).IsEqualTo(XmlLanguage.GetLanguage("de-DE"));
    }

    /// <summary>Verifies an element created by the reader does not write its base URI or namespace dictionary.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ElementCreatedByTheReaderDoesNotWriteParserState()
    {
        var source = "<Button xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' x:Name='cloned' Content='x' />"u8;
        await using var stream = new MemoryStream(source.ToArray());
        var context = new ParserContext { BaseUri = new("pack://application:,,,/Test.xaml") };
        var original = (Button)XamlReader.Load(stream, context);

        var xaml = XamlWriter.Save(original);
        var loaded = (Button)XamlReader.Parse(xaml);

        await Assert.That(xaml).DoesNotContain("BaseUri");
        await Assert.That(xaml).DoesNotContain("XmlnsDictionary");
        await Assert.That(xaml).IsEqualTo($"<Button Name=\"cloned\" {PresentationDeclaration}>x</Button>");
        await Assert.That(loaded.Name).IsEqualTo("cloned");
        await Assert.That(loaded.Content).IsEqualTo("x");
    }
}
