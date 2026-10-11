// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;

namespace System.Windows.Automation;

/// <summary>Identifies the control type of an automation element.</summary>
public class ControlType : AutomationIdentifier
{
    /// <summary>Identifies the button control type.</summary>
    public static readonly ControlType Button = Create(50_000, "ControlType.Button", "button", requiredPatternSets: [[InvokePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the calendar control type.</summary>
    public static readonly ControlType Calendar = Create(
        50_001,
        "ControlType.Calendar",
        "calendar",
        requiredPatternSets: [[GridPatternIdentifiers.Pattern, ValuePatternIdentifiers.Pattern, SelectionPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the check box control type.</summary>
    public static readonly ControlType CheckBox = Create(50_002, "ControlType.CheckBox", "check box", requiredPatternSets: [[TogglePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the combo box control type.</summary>
    public static readonly ControlType ComboBox = Create(
        50_003,
        "ControlType.ComboBox",
        "combo box",
        requiredPatternSets: [[SelectionPatternIdentifiers.Pattern, ExpandCollapsePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the edit control type.</summary>
    public static readonly ControlType Edit = Create(50_004, "ControlType.Edit", "edit", requiredPatternSets: [[ValuePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the hyperlink control type.</summary>
    public static readonly ControlType Hyperlink = Create(50_005, "ControlType.Hyperlink", "hyperlink", requiredPatternSets: [[InvokePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the image control type.</summary>
    public static readonly ControlType Image = Create(50_006, "ControlType.Image", "image");

    /// <summary>Identifies the list item control type.</summary>
    public static readonly ControlType ListItem = Create(50_007, "ControlType.ListItem", "list item", requiredPatternSets: [[SelectionItemPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the list control type.</summary>
    public static readonly ControlType List = Create(
        50_008,
        "ControlType.List",
        "list",
        requiredPatternSets: [[SelectionPatternIdentifiers.Pattern, TablePatternIdentifiers.Pattern, GridPatternIdentifiers.Pattern, MultipleViewPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the menu control type.</summary>
    public static readonly ControlType Menu = Create(50_009, "ControlType.Menu", "menu");

    /// <summary>Identifies the menu bar control type.</summary>
    public static readonly ControlType MenuBar = Create(50_010, "ControlType.MenuBar", "menu bar");

    /// <summary>Identifies the menu item control type.</summary>
    public static readonly ControlType MenuItem = Create(
        50_011,
        "ControlType.MenuItem",
        "menu item",
        requiredPatternSets: [[InvokePatternIdentifiers.Pattern], [ExpandCollapsePatternIdentifiers.Pattern], [TogglePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the progress bar control type.</summary>
    public static readonly ControlType ProgressBar = Create(50_012, "ControlType.ProgressBar", "progress bar", requiredPatternSets: [[ValuePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the radio button control type.</summary>
    public static readonly ControlType RadioButton = Create(50_013, "ControlType.RadioButton", "radio button");

    /// <summary>Identifies the scroll bar control type.</summary>
    public static readonly ControlType ScrollBar = Create(50_014, "ControlType.ScrollBar", "scroll bar");

    /// <summary>Identifies the slider control type.</summary>
    public static readonly ControlType Slider = Create(
        50_015,
        "ControlType.Slider",
        "slider",
        requiredPatternSets: [[RangeValuePatternIdentifiers.Pattern], [SelectionPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the spinner control type.</summary>
    public static readonly ControlType Spinner = Create(
        50_016,
        "ControlType.Spinner",
        "spinner",
        requiredPatternSets: [[RangeValuePatternIdentifiers.Pattern], [SelectionPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the status bar control type.</summary>
    public static readonly ControlType StatusBar = Create(50_017, "ControlType.StatusBar", "status bar");

    /// <summary>Identifies the tab control type.</summary>
    public static readonly ControlType Tab = Create(50_018, "ControlType.Tab", "tab");

    /// <summary>Identifies the tab item control type.</summary>
    public static readonly ControlType TabItem = Create(50_019, "ControlType.TabItem", "tab item");

    /// <summary>Identifies the text control type.</summary>
    public static readonly ControlType Text = Create(50_020, "ControlType.Text", "text");

    /// <summary>Identifies the tool bar control type.</summary>
    public static readonly ControlType ToolBar = Create(50_021, "ControlType.ToolBar", "tool bar");

    /// <summary>Identifies the tool tip control type.</summary>
    public static readonly ControlType ToolTip = Create(50_022, "ControlType.ToolTip", "tool tip");

    /// <summary>Identifies the tree control type.</summary>
    public static readonly ControlType Tree = Create(50_023, "ControlType.Tree", "tree");

    /// <summary>Identifies the tree item control type.</summary>
    public static readonly ControlType TreeItem = Create(50_024, "ControlType.TreeItem", "tree item");

    /// <summary>Identifies the custom control type.</summary>
    public static readonly ControlType Custom = Create(50_025, "ControlType.Custom", "custom");

    /// <summary>Identifies the group control type.</summary>
    public static readonly ControlType Group = Create(50_026, "ControlType.Group", "group");

    /// <summary>Identifies the thumb control type.</summary>
    public static readonly ControlType Thumb = Create(50_027, "ControlType.Thumb", "thumb");

    /// <summary>Identifies the datagrid control type.</summary>
    public static readonly ControlType DataGrid = Create(
        50_028,
        "ControlType.DataGrid",
        "datagrid",
        requiredPatternSets: [[GridPatternIdentifiers.Pattern], [SelectionPatternIdentifiers.Pattern], [TablePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the dataitem control type.</summary>
    public static readonly ControlType DataItem = Create(50_029, "ControlType.DataItem", "dataitem", requiredPatternSets: [[SelectionItemPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the document control type.</summary>
    public static readonly ControlType Document = Create(
        50_030,
        "ControlType.Document",
        "document",
        requiredPatternSets: [[ScrollPatternIdentifiers.Pattern], [TextPatternIdentifiers.Pattern]],
        neverSupportedPatterns: [ValuePatternIdentifiers.Pattern]);

    /// <summary>Identifies the split button control type.</summary>
    public static readonly ControlType SplitButton = Create(
        50_031,
        "ControlType.SplitButton",
        "split button",
        requiredPatternSets: [[InvokePatternIdentifiers.Pattern], [ExpandCollapsePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the window control type.</summary>
    public static readonly ControlType Window = Create(
        50_032,
        "ControlType.Window",
        "window",
        requiredPatternSets: [[TransformPatternIdentifiers.Pattern], [WindowPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the pane control type.</summary>
    public static readonly ControlType Pane = Create(50_033, "ControlType.Pane", "pane", requiredPatternSets: [[TransformPatternIdentifiers.Pattern]]);

    /// <summary>Identifies the header control type.</summary>
    public static readonly ControlType Header = Create(50_034, "ControlType.Header", "header");

    /// <summary>Identifies the header item control type.</summary>
    public static readonly ControlType HeaderItem = Create(50_035, "ControlType.HeaderItem", "header item");

    /// <summary>Identifies the table control type.</summary>
    public static readonly ControlType Table = Create(
        50_036,
        "ControlType.Table",
        "table",
        requiredPatternSets: [[GridPatternIdentifiers.Pattern], [SelectionPatternIdentifiers.Pattern], [TablePatternIdentifiers.Pattern]]);

    /// <summary>Identifies the title bar control type.</summary>
    public static readonly ControlType TitleBar = Create(50_037, "ControlType.TitleBar", "title bar");

    /// <summary>Identifies the separator control type.</summary>
    public static readonly ControlType Separator = Create(50_038, "ControlType.Separator", "separator");

    /// <summary>Loads the WPF control-type descriptions for the current UI culture.</summary>
    private static readonly ResourceManager Descriptions = new("RPF.UIAutomationTypes.Automation.ControlTypeStrings", typeof(ControlType).Assembly);

    /// <summary>Stores the resource key for the control type.</summary>
    private readonly string _descriptionKey;

    /// <summary>Stores the fallback description for the control type.</summary>
    private readonly string _fallbackDescription;

    /// <summary>Stores the sets of patterns of which a control of this type supports at least one set.</summary>
    private readonly AutomationPattern[][] _requiredPatternSets;

    /// <summary>Stores the patterns a control of this type never supports.</summary>
    private readonly AutomationPattern[] _neverSupportedPatterns;

    /// <summary>Initializes a new instance of the <see cref="ControlType"/> class and registers it.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    /// <param name="localizedControlType">The description of the control type.</param>
    /// <param name="requiredPatternSets">The sets of patterns of which the control supports at least one set.</param>
    /// <param name="neverSupportedPatterns">The patterns the control never supports.</param>
    internal ControlType(int id, string programmaticName, string localizedControlType, AutomationPattern[][] requiredPatternSets, AutomationPattern[] neverSupportedPatterns)
        : base(id, programmaticName)
    {
        _fallbackDescription = localizedControlType;
        _descriptionKey = programmaticName switch
        {
            "ControlType.List" => "LocalizedControlTypeListView",
            "ControlType.Tree" => "LocalizedControlTypeTreeView",
            "ControlType.TreeItem" => "LocalizedControlTypeTreeViewItem",
            _ => $"LocalizedControlType{programmaticName["ControlType.".Length..]}",
        };
        _requiredPatternSets = requiredPatternSets;
        _neverSupportedPatterns = neverSupportedPatterns;
    }

    /// <summary>Gets the description of the control type.</summary>
    public string LocalizedControlType => Descriptions.GetString(_descriptionKey, CultureInfo.CurrentUICulture) ?? _fallbackDescription;

    /// <summary>Finds a registered control type by its numeric identifier.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <returns>The control type, or null when no control type has the identifier.</returns>
    public static ControlType LookupById(int id)
    {
        var found = ControlTypeRegistry.Lookup(id);
        return found is null && AutomationIdentifierInitializer.EnsureInitialized() ? ControlTypeRegistry.Lookup(id)! : found!;
    }

    /// <summary>Gets the patterns a control of this type never supports.</summary>
    /// <returns>A copy of the patterns.</returns>
    public AutomationPattern[] GetNeverSupportedPatterns() => (AutomationPattern[])_neverSupportedPatterns.Clone();

    /// <summary>Gets the sets of patterns of which a control of this type supports at least one set.</summary>
    /// <returns>A copy of the pattern sets.</returns>
    public AutomationPattern[][] GetRequiredPatternSets()
    {
        var copy = new AutomationPattern[_requiredPatternSets.Length][];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] = (AutomationPattern[])_requiredPatternSets[index].Clone();
        }

        return copy;
    }

    /// <summary>Gets the properties a control of this type must support.</summary>
    /// <returns>A copy of the properties.</returns>
    public AutomationProperty[] GetRequiredProperties() => (AutomationProperty[])Array.Empty<AutomationProperty>().Clone();

    /// <summary>Creates and registers a control type.</summary>
    /// <param name="id">The numeric identifier.</param>
    /// <param name="programmaticName">The programmatic name.</param>
    /// <param name="localizedControlType">The description of the control type.</param>
    /// <param name="requiredPatternSets">The sets of patterns of which the control supports at least one set.</param>
    /// <param name="neverSupportedPatterns">The patterns the control never supports.</param>
    /// <returns>The registered control type.</returns>
    private static ControlType Create(
        int id,
        string programmaticName,
        string localizedControlType,
        AutomationPattern[][]? requiredPatternSets = null,
        AutomationPattern[]? neverSupportedPatterns = null)
    {
        ControlType controlType = new(id, programmaticName, localizedControlType, requiredPatternSets ?? [], neverSupportedPatterns ?? []);
        ControlTypeRegistry.Register(controlType);
        return controlType;
    }
}
