// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedElement.cs.
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>
/// A flow element or object of a fixed document, such as a paragraph, a run or a table cell. The elements make a tree whose edges are the start and
/// end positions of the elements in the flow order; the tree carries the properties that the text object model reads from a position.
/// It does not imply a Z order.
/// </summary>
internal sealed class FixedElement : DependencyObject
{
    /// <summary>The language, which applies to every element.</summary>
    public static readonly DependencyProperty LanguageProperty = FrameworkElement.LanguageProperty.AddOwner(typeof(FixedElement));

    /// <summary>The font family, which applies to runs.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(FixedElement));

    /// <summary>The font style, which applies to runs.</summary>
    public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(FixedElement));

    /// <summary>The font weight, which applies to runs.</summary>
    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(FixedElement));

    /// <summary>The font stretch, which applies to runs.</summary>
    public static readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(typeof(FixedElement));

    /// <summary>The font size, which applies to runs.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(FixedElement));

    /// <summary>The foreground brush, which applies to runs.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(FixedElement));

    /// <summary>The flow direction, which applies to runs.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = FrameworkElement.FlowDirectionProperty.AddOwner(typeof(FixedElement));

    /// <summary>The cell spacing, which applies to tables.</summary>
    public static readonly DependencyProperty CellSpacingProperty = Table.CellSpacingProperty.AddOwner(typeof(FixedElement));

    /// <summary>The border thickness, which applies to table cells.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = Block.BorderThicknessProperty.AddOwner(typeof(FixedElement));

    /// <summary>The border brush, which applies to table cells.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Block.BorderBrushProperty.AddOwner(typeof(FixedElement));

    /// <summary>The column span, which applies to table cells.</summary>
    public static readonly DependencyProperty ColumnSpanProperty = TableCell.ColumnSpanProperty.AddOwner(typeof(FixedElement));

    /// <summary>The destination, which applies to hyperlinks.</summary>
    public static readonly DependencyProperty NavigateUriProperty = Hyperlink.NavigateUriProperty.AddOwner(typeof(FixedElement));

    /// <summary>The automation name, which applies to images and hyperlinks.</summary>
    public static readonly DependencyProperty NameProperty = AutomationProperties.NameProperty.AddOwner(typeof(FixedElement));

    /// <summary>The automation help text, which applies to images and hyperlinks.</summary>
    public static readonly DependencyProperty HelpTextProperty = AutomationProperties.HelpTextProperty.AddOwner(typeof(FixedElement));

    /// <summary>The logical type that the element represents.</summary>
    private readonly ElementType _type;

    /// <summary>The embedded object, or the object tree that was built from the element.</summary>
    private object? _object;

    /// <summary>Initializes a new instance of the <see cref="FixedElement"/> class.</summary>
    /// <param name="type">The logical type that the element represents.</param>
    /// <param name="start">The position behind the start of the element.</param>
    /// <param name="end">The position before the end of the element.</param>
    /// <param name="pageIndex">The index of the page of the element.</param>
    internal FixedElement(ElementType type, FixedTextPointer start, FixedTextPointer end, int pageIndex)
    {
        _type = type;
        Start = start;
        End = end;
        PageIndex = pageIndex;
    }

    /// <summary>The logical types of elements.</summary>
    internal enum ElementType
    {
        /// <summary>A paragraph.</summary>
        Paragraph,

        /// <summary>An inline.</summary>
        Inline,

        /// <summary>A run of text.</summary>
        Run,

        /// <summary>A span.</summary>
        Span,

        /// <summary>A bold span.</summary>
        Bold,

        /// <summary>An italic span.</summary>
        Italic,

        /// <summary>An underlined span.</summary>
        Underline,

        /// <summary>An embedded object, such as an image.</summary>
        Object,

        /// <summary>The container of the whole document.</summary>
        Container,

        /// <summary>A section.</summary>
        Section,

        /// <summary>A figure.</summary>
        Figure,

        /// <summary>A table.</summary>
        Table,

        /// <summary>A group of rows of a table.</summary>
        TableRowGroup,

        /// <summary>A row of a table.</summary>
        TableRow,

        /// <summary>A cell of a table.</summary>
        TableCell,

        /// <summary>A list.</summary>
        List,

        /// <summary>An item of a list.</summary>
        ListItem,

        /// <summary>A header.</summary>
        Header,

        /// <summary>A footer.</summary>
        Footer,

        /// <summary>A hyperlink.</summary>
        Hyperlink,

        /// <summary>An inline container of a UI element.</summary>
        InlineUIContainer,
    }

    /// <summary>Gets a value indicating whether the element is a text element, which is neither an object nor the container.</summary>
    internal bool IsTextElement => _type is not (ElementType.Object or ElementType.Container);

    /// <summary>Gets the type that a text object model gives to the element; <see cref="object"/> for an object or a container.</summary>
    internal Type Type => _type switch
    {
        ElementType.Paragraph => typeof(Paragraph),
        ElementType.Inline => typeof(Inline),
        ElementType.Run => typeof(Run),
        ElementType.Span => typeof(Span),
        ElementType.Bold => typeof(Bold),
        ElementType.Italic => typeof(Italic),
        ElementType.Underline => typeof(Underline),
        ElementType.Table => typeof(Table),
        ElementType.TableRowGroup => typeof(TableRowGroup),
        ElementType.TableRow => typeof(TableRow),
        ElementType.TableCell => typeof(TableCell),
        ElementType.List => typeof(List),
        ElementType.ListItem => typeof(ListItem),
        ElementType.Section => typeof(Section),
        ElementType.Figure => typeof(Figure),
        ElementType.Hyperlink => typeof(Hyperlink),
        ElementType.InlineUIContainer => typeof(InlineUIContainer),
        _ => typeof(object),
    };

    /// <summary>Gets the logical type that the element represents.</summary>
    internal ElementType Kind => _type;

    /// <summary>Gets the position behind the start of the element.</summary>
    internal FixedTextPointer Start { get; }

    /// <summary>Gets the position before the end of the element.</summary>
    internal FixedTextPointer End { get; }

    /// <summary>Gets the index of the page of the element.</summary>
    internal int PageIndex { get; }

    /// <summary>Gets the elements that the element holds, in the order of the flow; they do not imply a Z order.</summary>
    internal List<FixedElement> Children { get; } = [];

    /// <summary>Sets the embedded object: the address of the picture of an image element.</summary>
    /// <param name="value">The object.</param>
    internal void SetObject(object? value) => _object = value;

    /// <summary>Adds a child element.</summary>
    /// <param name="element">The child.</param>
    internal void Append(FixedElement element)
    {
        Children.Add(element);
        if (_type == ElementType.InlineUIContainer && _object is null && element._type == ElementType.Object)
        {
            _object = element._object;
        }
    }

    /// <summary>Gets the object that the element stands for in the text object model.</summary>
    /// <returns>A hyperlink, paragraph or table element with its content; an image, or an inline container that holds one; null for the other types.</returns>
    internal object? GetObject()
    {
        if (_type is ElementType.Hyperlink or ElementType.Paragraph or (>= ElementType.Table and <= ElementType.TableCell))
        {
            return _object ??= BuildObjectTree();
        }

        if (_type is not (ElementType.Object or ElementType.InlineUIContainer))
        {
            return null;
        }

        var image = GetImage();
        return _type == ElementType.InlineUIContainer ? new InlineUIContainer { Child = image } : image;
    }

    /// <summary>Builds the object tree of a paragraph, hyperlink or table element from the symbols between its start and end.</summary>
    /// <returns>The root of the tree.</returns>
    internal object BuildObjectTree()
    {
        IAddChild root = _type switch
        {
            ElementType.Table => new Table(),
            ElementType.TableRowGroup => new TableRowGroup(),
            ElementType.TableRow => new TableRow(),
            ElementType.TableCell => new TableCell(),
            ElementType.Paragraph => new Paragraph(),
            _ => CreateHyperlink(),
        };

        var pos = ((ITextPointer)Start).CreatePointer();
        while (pos.CompareTo(End) < 0)
        {
            var context = pos.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.Text)
            {
                root.AddText(pos.GetTextInRun(LogicalDirection.Forward));
            }
            else if (context == TextPointerContext.EmbeddedElement)
            {
                root.AddChild(pos.GetAdjacentElement(LogicalDirection.Forward)!);
            }
            else if (context == TextPointerContext.ElementStart && pos.GetAdjacentElement(LogicalDirection.Forward) is { } child)
            {
                root.AddChild(child);
                _ = pos.MoveToNextContextPosition(LogicalDirection.Forward);
                pos.MoveToElementEdge(ElementEdge.BeforeEnd);
            }

            _ = pos.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        return root;
    }

    /// <summary>Creates the hyperlink of a hyperlink element.</summary>
    /// <returns>The hyperlink.</returns>
    private Hyperlink CreateHyperlink()
    {
        var link = new Hyperlink { NavigateUri = GetValue(NavigateUriProperty) as Uri };
        link.RequestNavigate += ClickHyperlink;
        AutomationProperties.SetHelpText(link, (string)GetValue(HelpTextProperty));
        AutomationProperties.SetName(link, (string)GetValue(NameProperty));
        return link;
    }

    /// <summary>Creates the image of an object element from its address.</summary>
    /// <returns>The image; null when the element has no address.</returns>
    private Image? GetImage()
    {
        if (_object is not Uri source)
        {
            return null;
        }

        var bitmap = new BitmapImage(source);
        var image = new Image { Source = bitmap, Width = bitmap.Width, Height = bitmap.Height };
        AutomationProperties.SetName(image, (string)GetValue(NameProperty));
        AutomationProperties.SetHelpText(image, (string)GetValue(HelpTextProperty));
        return image;
    }

    /// <summary>Raises the navigation of a hyperlink on the page that holds it.</summary>
    /// <param name="sender">The hyperlink.</param>
    /// <param name="args">The arguments.</param>
    private void ClickHyperlink(object sender, RequestNavigateEventArgs args)
    {
        var container = Start.FixedTextContainer;
        if (container.GetPage(container.GetPageNumber(Start)) is { } page)
        {
            Hyperlink.RaiseNavigate(page, args.Uri, null!);
        }
    }
}
