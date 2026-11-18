// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Shows its list items with a marker, such as a bullet or a number.</summary>
[ContentProperty("ListItems")]
public class List : Block
{
    /// <summary>Identifies the MarkerOffset dependency property.</summary>
    public static readonly DependencyProperty MarkerOffsetProperty = DependencyProperty.Register(
        nameof(MarkerOffset),
        typeof(double),
        typeof(List),
        new(double.NaN));

    /// <summary>Identifies the MarkerStyle dependency property.</summary>
    public static readonly DependencyProperty MarkerStyleProperty = DependencyProperty.Register(
        nameof(MarkerStyle),
        typeof(TextMarkerStyle),
        typeof(List),
        new(TextMarkerStyle.Disc));

    /// <summary>Identifies the StartIndex dependency property.</summary>
    public static readonly DependencyProperty StartIndexProperty = DependencyProperty.Register(
        nameof(StartIndex),
        typeof(int),
        typeof(List),
        new(DefaultStartIndex));

    /// <summary>The number of the first list item when none is set.</summary>
    private const int DefaultStartIndex = 1;

    /// <summary>Stores the list items owned by this list.</summary>
    private ListItemCollection _listItems;

    /// <summary>Initializes static members of the <see cref="List"/> class: its default style key.</summary>
    static List() => DefaultStyleKeyProperty.OverrideMetadata(typeof(List), new FrameworkPropertyMetadata(typeof(List)));

    /// <summary>Initializes a new instance of the <see cref="List"/> class.</summary>
    public List()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="List"/> class that starts with a list item.</summary>
    /// <param name="listItem">The first list item.</param>
    public List(ListItem listItem)
        : this()
    {
        ListItems.Add(listItem);
    }

    /// <summary>Gets the list items of the list.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ListItemCollection ListItems => _listItems ??= new(this);

    /// <summary>Gets or sets the horizontal offset of the markers from the list item content.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MarkerOffset
    {
        get => (double)GetValue(MarkerOffsetProperty);
        set => SetValue(MarkerOffsetProperty, value);
    }

    /// <summary>Gets or sets the style of the markers.</summary>
    public TextMarkerStyle MarkerStyle
    {
        get => (TextMarkerStyle)GetValue(MarkerStyleProperty);
        set => SetValue(MarkerStyleProperty, value);
    }

    /// <summary>Gets or sets the number of the first list item of a numbered list.</summary>
    public int StartIndex
    {
        get => (int)GetValue(StartIndexProperty);
        set => SetValue(StartIndexProperty, value);
    }

    /// <summary>Gets the content of the list, which is its list items.</summary>
    internal override IEnumerable<TextElement> Children => ListItems;
}

#nullable restore annotations
