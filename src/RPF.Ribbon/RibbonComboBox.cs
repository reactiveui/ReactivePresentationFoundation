// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon combo box.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonComboBox : RibbonMenuButton
{
    /// <summary>Identifies the is editable dependency property.</summary>
    public static readonly DependencyProperty IsEditableProperty = DependencyProperty.Register(nameof(IsEditable), typeof(bool), typeof(RibbonComboBox));

    /// <summary>Identifies the is read only dependency property.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(RibbonComboBox));

    /// <summary>Identifies the selection box item dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemProperty;

    /// <summary>Identifies the selection box item string format dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemStringFormatProperty;

    /// <summary>Identifies the selection box item template dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemTemplateProperty;

    /// <summary>Identifies the selection box item template selector dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemTemplateSelectorProperty;

    /// <summary>Identifies the selection box width dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxWidthProperty = DependencyProperty.Register(nameof(SelectionBoxWidth), typeof(double), typeof(RibbonComboBox));

    /// <summary>Identifies the show keyboard cues dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty;

    /// <summary>Identifies the stays open on edit dependency property.</summary>
    public static readonly DependencyProperty StaysOpenOnEditProperty = DependencyProperty.Register(nameof(StaysOpenOnEdit), typeof(bool), typeof(RibbonComboBox));

    /// <summary>Identifies the text dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(RibbonComboBox));

    /// <summary>Stores the key that writes the selection box item dependency property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItem), typeof(object), typeof(RibbonComboBox), new(default(object)));

    /// <summary>Stores the key that writes the selection box item string format dependency property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemStringFormatPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemStringFormat), typeof(string), typeof(RibbonComboBox), new(default(string)));

    /// <summary>Stores the key that writes the selection box item template dependency property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplatePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemTemplate), typeof(DataTemplate), typeof(RibbonComboBox), new(default(DataTemplate)));

    /// <summary>Stores the key that writes the selection box item template selector dependency property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplateSelectorPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonComboBox), new(default(DataTemplateSelector)));

    /// <summary>Stores the key that writes the show keyboard cues dependency property.</summary>
    private static readonly DependencyPropertyKey ShowKeyboardCuesPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ShowKeyboardCues), typeof(bool), typeof(RibbonComboBox), new(default(bool)));

    /// <summary>Initializes static members of the <see cref="RibbonComboBox"/> class.</summary>
    static RibbonComboBox()
    {
        SelectionBoxItemProperty = SelectionBoxItemPropertyKey.DependencyProperty;
        SelectionBoxItemStringFormatProperty = SelectionBoxItemStringFormatPropertyKey.DependencyProperty;
        SelectionBoxItemTemplateProperty = SelectionBoxItemTemplatePropertyKey.DependencyProperty;
        SelectionBoxItemTemplateSelectorProperty = SelectionBoxItemTemplateSelectorPropertyKey.DependencyProperty;
        ShowKeyboardCuesProperty = ShowKeyboardCuesPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets a value indicating whether is editable applies.</summary>
    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is read only applies.</summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Gets the selection box item.</summary>
    public object SelectionBoxItem
    {
        get => GetValue(SelectionBoxItemProperty);
    }

    /// <summary>Gets the selection box item string format.</summary>
    public string SelectionBoxItemStringFormat
    {
        get => (string)GetValue(SelectionBoxItemStringFormatProperty);
    }

    /// <summary>Gets the selection box item template.</summary>
    public DataTemplate SelectionBoxItemTemplate
    {
        get => (DataTemplate)GetValue(SelectionBoxItemTemplateProperty);
    }

    /// <summary>Gets the selection box item template selector.</summary>
    public DataTemplateSelector SelectionBoxItemTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(SelectionBoxItemTemplateSelectorProperty);
    }

    /// <summary>Gets or sets the selection box width.</summary>
    public double SelectionBoxWidth
    {
        get => (double)GetValue(SelectionBoxWidthProperty);
        set => SetValue(SelectionBoxWidthProperty, value);
    }

    /// <summary>Gets a value indicating whether show keyboard cues applies.</summary>
    public bool ShowKeyboardCues
    {
        get => (bool)GetValue(ShowKeyboardCuesProperty);
    }

    /// <summary>Gets or sets a value indicating whether stays open on edit applies.</summary>
    public bool StaysOpenOnEdit
    {
        get => (bool)GetValue(StaysOpenOnEditProperty);
        set => SetValue(StaysOpenOnEditProperty, value);
    }

    /// <summary>Gets or sets the text.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the first gallery of the combo box. This is part of the port of the combo box, which is not ported yet: until then there is none.</summary>
    internal RibbonGallery FirstGallery { get; set; }

    /// <summary>Gets or sets a value indicating whether the selected item is cached. This is part of the port of the combo box, which is not ported yet.</summary>
    internal bool IsSelectedItemCached { get; set; }

    /// <summary>Takes the selection of the first gallery into the selection properties of the combo box. This is part of the port of the combo box, which is not ported yet.</summary>
    internal void UpdateSelectionProperties() => IsSelectedItemCached = false;

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonComboBoxAutomationPeer(this);
}
