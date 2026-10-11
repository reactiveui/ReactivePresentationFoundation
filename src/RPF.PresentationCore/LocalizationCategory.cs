// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies the kind of content supplied to localization tools.</summary>
public enum LocalizationCategory
{
    /// <summary>Uses no specific category.</summary>
    None = 0,
    /// <summary>Supplies text.</summary>
    Text = 1,
    /// <summary>Supplies a title.</summary>
    Title = 2,
    /// <summary>Supplies a label.</summary>
    Label = 3,
    /// <summary>Supplies a button caption.</summary>
    Button = 4,
    /// <summary>Supplies a check box caption.</summary>
    CheckBox = 5,
    /// <summary>Supplies a combo box caption.</summary>
    ComboBox = 6,
    /// <summary>Supplies a list box caption.</summary>
    ListBox = 7,
    /// <summary>Supplies a menu caption.</summary>
    Menu = 8,
    /// <summary>Supplies a radio button caption.</summary>
    RadioButton = 9,
    /// <summary>Supplies a tool tip.</summary>
    ToolTip = 10,
    /// <summary>Supplies a hyperlink.</summary>
    Hyperlink = 11,
    /// <summary>Supplies a text flow.</summary>
    TextFlow = 12,
    /// <summary>Supplies an XML value.</summary>
    XmlData = 13,
    /// <summary>Supplies a font.</summary>
    Font = 14,
    /// <summary>Does not supply localizable content.</summary>
    Inherit = 15,
    /// <summary>Ignores this value.</summary>
    Ignore = 16,
    /// <summary>Never localizes this value.</summary>
    NeverLocalize = 17,
}
