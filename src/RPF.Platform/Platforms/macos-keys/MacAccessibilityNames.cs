// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The values of the <c>NSAccessibility</c> constants that the bridge uses, so the rules that choose them need no AppKit reference.</summary>
internal static class MacAccessibilityNames
{
    /// <summary>The role of the application.</summary>
    internal const string Application = "AXApplication";

    /// <summary>The role of a window.</summary>
    internal const string Window = "AXWindow";

    /// <summary>The role of a push button.</summary>
    internal const string Button = "AXButton";

    /// <summary>The role of a button that opens a menu.</summary>
    internal const string MenuButton = "AXMenuButton";

    /// <summary>The role of a check box.</summary>
    internal const string CheckBox = "AXCheckBox";

    /// <summary>The role of a radio button.</summary>
    internal const string RadioButton = "AXRadioButton";

    /// <summary>The role of a combo box.</summary>
    internal const string ComboBox = "AXComboBox";

    /// <summary>The role of a one line text field.</summary>
    internal const string TextField = "AXTextField";

    /// <summary>The role of a text area.</summary>
    internal const string TextArea = "AXTextArea";

    /// <summary>The role of a text label.</summary>
    internal const string StaticText = "AXStaticText";

    /// <summary>The role of a link.</summary>
    internal const string Link = "AXLink";

    /// <summary>The role of an image.</summary>
    internal const string Image = "AXImage";

    /// <summary>The role of a list.</summary>
    internal const string List = "AXList";

    /// <summary>The role of a row of a list, table or outline.</summary>
    internal const string Row = "AXRow";

    /// <summary>The role of a menu.</summary>
    internal const string Menu = "AXMenu";

    /// <summary>The role of a menu bar.</summary>
    internal const string MenuBar = "AXMenuBar";

    /// <summary>The role of an item of a menu bar.</summary>
    internal const string MenuBarItem = "AXMenuBarItem";

    /// <summary>The role of an item of a menu.</summary>
    internal const string MenuItem = "AXMenuItem";

    /// <summary>The role of a progress indicator.</summary>
    internal const string ProgressIndicator = "AXProgressIndicator";

    /// <summary>The role of a scroll bar.</summary>
    internal const string ScrollBar = "AXScrollBar";

    /// <summary>The role of a slider.</summary>
    internal const string Slider = "AXSlider";

    /// <summary>The role of a stepper.</summary>
    internal const string Incrementor = "AXIncrementor";

    /// <summary>The role of the tab group.</summary>
    internal const string TabGroup = "AXTabGroup";

    /// <summary>The role of a tool bar.</summary>
    internal const string Toolbar = "AXToolbar";

    /// <summary>The role of a help tag.</summary>
    internal const string HelpTag = "AXHelpTag";

    /// <summary>The role of an outline.</summary>
    internal const string Outline = "AXOutline";

    /// <summary>The role of a table.</summary>
    internal const string Table = "AXTable";

    /// <summary>The role of a group of elements.</summary>
    internal const string Group = "AXGroup";

    /// <summary>The role of the handle of a slider or scroll bar.</summary>
    internal const string ValueIndicator = "AXValueIndicator";

    /// <summary>The role of a heading.</summary>
    internal const string Heading = "AXHeading";

    /// <summary>The role of a splitter, which also stands for a separator.</summary>
    internal const string Splitter = "AXSplitter";

    /// <summary>The subrole of a password field.</summary>
    internal const string SecureTextField = "AXSecureTextField";

    /// <summary>The subrole of an ordinary window.</summary>
    internal const string StandardWindow = "AXStandardWindow";

    /// <summary>The subrole of a dialog.</summary>
    internal const string Dialog = "AXDialog";

    /// <summary>The subrole of a list of content.</summary>
    internal const string ContentList = "AXContentList";

    /// <summary>The subrole of a row of a table.</summary>
    internal const string TableRow = "AXTableRow";

    /// <summary>The subrole of a row of an outline.</summary>
    internal const string OutlineRow = "AXOutlineRow";

    /// <summary>The name of the key that holds the announcement text.</summary>
    internal const string AnnouncementKey = "AXAnnouncement";

    /// <summary>The name of the key that holds the announcement priority.</summary>
    internal const string PriorityKey = "AXPriority";

    /// <summary>The priority that waits for the speech in progress (<c>NSAccessibilityPriorityMedium</c>).</summary>
    internal const int PoliteAnnouncementPriority = 50;

    /// <summary>The priority that interrupts the speech in progress (<c>NSAccessibilityPriorityHigh</c>).</summary>
    internal const int AssertiveAnnouncementPriority = 90;

    /// <summary>The name of the notification that a title changed.</summary>
    private const string TitleChanged = "AXTitleChanged";

    /// <summary>The name of the notification that a value changed.</summary>
    private const string ValueChanged = "AXValueChanged";

    /// <summary>The name of the notification that the children of an element were laid out again.</summary>
    private const string LayoutChanged = "AXLayoutChanged";

    /// <summary>The name of the notification that an element moved.</summary>
    private const string Moved = "AXMoved";

    /// <summary>The name of the notification that an element changed its size.</summary>
    private const string Resized = "AXResized";

    /// <summary>The name of the notification that the selected text changed.</summary>
    private const string SelectedTextChanged = "AXSelectedTextChanged";

    /// <summary>The name of the notification that the selected children changed.</summary>
    private const string SelectedChildrenChanged = "AXSelectedChildrenChanged";

    /// <summary>The name of the notification that a row opened.</summary>
    private const string RowExpanded = "AXRowExpanded";

    /// <summary>The name of the notification that a row closed.</summary>
    private const string RowCollapsed = "AXRowCollapsed";

    /// <summary>The name of the notification that the focused element changed.</summary>
    private const string FocusedUIElementChanged = "AXFocusedUIElementChanged";

    /// <summary>The name of the notification that an element was created.</summary>
    private const string Created = "AXCreated";

    /// <summary>The name of the notification that an element was destroyed.</summary>
    private const string UIElementDestroyed = "AXUIElementDestroyed";

    /// <summary>The name of the notification that asks for an announcement.</summary>
    private const string AnnouncementRequested = "AXAnnouncementRequested";

    /// <summary>Gets the name of a notification.</summary>
    /// <param name="notification">The notification.</param>
    /// <returns>The name that <c>NSAccessibilityPostNotification</c> takes.</returns>
    internal static string NotificationName(MacNotification notification) => notification switch
    {
        MacNotification.TitleChanged => TitleChanged,
        MacNotification.ValueChanged => ValueChanged,
        MacNotification.LayoutChanged => LayoutChanged,
        MacNotification.Moved => Moved,
        MacNotification.Resized => Resized,
        MacNotification.SelectedTextChanged => SelectedTextChanged,
        MacNotification.SelectedChildrenChanged => SelectedChildrenChanged,
        MacNotification.RowExpanded => RowExpanded,
        MacNotification.RowCollapsed => RowCollapsed,
        MacNotification.FocusedUIElementChanged => FocusedUIElementChanged,
        MacNotification.Created => Created,
        MacNotification.UIElementDestroyed => UIElementDestroyed,
        MacNotification.AnnouncementRequested => AnnouncementRequested,
        _ => string.Empty,
    };
}
