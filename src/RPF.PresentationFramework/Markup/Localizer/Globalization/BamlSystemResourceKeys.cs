// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemResourceKey.cs and SystemKeyConverter.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace MS.Internal.Globalization;

/// <summary>
/// Resolves the negative identifiers that BAML stores for the system resource keys (the keys and the values of <c>SystemColors</c>,
/// <c>SystemFonts</c>, <c>SystemParameters</c> and the system theme styles) to the static member that they name, as WPF's
/// <c>SystemResourceKey.GetSystemResourceKeyIdFromBamlId</c> and <c>SystemKeyConverter</c> do. The table is the member order of WPF's
/// <c>SystemResourceKeyID</c> enumeration, so the identifiers of a stream compiled by WPF resolve to the same members.
/// </summary>
internal static class BamlSystemResourceKeys
{
    /// <summary>The identifier of the marker before the first system color.</summary>
    private const int ColorsStart = 0;

    /// <summary>The identifier of the marker after the last system color.</summary>
    private const int ColorsEnd = 61;

    /// <summary>The identifier of the marker before the first system font.</summary>
    private const int FontsStart = 62;

    /// <summary>The identifier of the marker after the last system font.</summary>
    private const int FontsEnd = 93;

    /// <summary>The identifier of the marker before the first system parameter.</summary>
    private const int ParametersStart = 94;

    /// <summary>The identifier of the marker after the last system parameter and system theme style.</summary>
    private const int ParametersEnd = 218;

    /// <summary>The identifier of the separator style of a menu item.</summary>
    private const int MenuItemSeparatorStyle = 219;

    /// <summary>The identifier of the first style of a grid view.</summary>
    private const int GridViewFirstStyle = 220;

    /// <summary>The identifier of the last style of a grid view.</summary>
    private const int GridViewLastStyle = 222;

    /// <summary>The identifier of the separator style of a status bar.</summary>
    private const int StatusBarSeparatorStyle = 223;

    /// <summary>The identifier of the first style of a tool bar.</summary>
    private const int ToolBarFirstStyle = 224;

    /// <summary>The identifier of the last style of a tool bar.</summary>
    private const int ToolBarLastStyle = 231;

    /// <summary>The identifier of the marker after the original system resource keys.</summary>
    private const int KeysEnd = 232;

    /// <summary>The identifier of the marker before the first extended system color.</summary>
    private const int ExtendedColorsStart = 233;

    /// <summary>The identifier of the marker after the last extended system color.</summary>
    private const int ExtendedColorsEnd = 250;

    /// <summary>The BAML identifier after the values of the original system resources, which follow their keys.</summary>
    private const int ResourcesEnd = KeysEnd + KeysEnd;

    /// <summary>The BAML identifier after the keys of the extended system resources.</summary>
    private const int ExtendedKeysEnd = ResourcesEnd + (ExtendedColorsEnd - ExtendedColorsStart);

    /// <summary>The BAML identifier after the values of the extended system resources.</summary>
    private const int ExtendedResourcesEnd = ExtendedKeysEnd + (ExtendedColorsEnd - ExtendedColorsStart);

    /// <summary>The suffix of the name of the static member that holds the key of a system resource.</summary>
    private const string KeySuffix = "Key";

    /// <summary>The number of characters of the suffix of the name of a key.</summary>
    private const int KeySuffixLength = 3;

    /// <summary>The BAML identifier of the first key of the extended system resources.</summary>
    private const int ExtendedKeysStart = ResourcesEnd;

    /// <summary>The BAML identifier of the first value of the extended system resources.</summary>
    private const int ExtendedResourcesStart = ExtendedKeysEnd;

    /// <summary>The number of characters of the "ToolBar" prefix that the key of a tool bar style does not repeat.</summary>
    private const int ToolBarPrefixLength = 7;

    /// <summary>The names of the members of the enumeration, indexed by identifier.</summary>
    private static readonly string[] Names =
    [
        "InternalSystemColorsStart",
        "ActiveBorderBrush",
        "ActiveCaptionBrush",
        "ActiveCaptionTextBrush",
        "AppWorkspaceBrush",
        "ControlBrush",
        "ControlDarkBrush",
        "ControlDarkDarkBrush",
        "ControlLightBrush",
        "ControlLightLightBrush",
        "ControlTextBrush",
        "DesktopBrush",
        "GradientActiveCaptionBrush",
        "GradientInactiveCaptionBrush",
        "GrayTextBrush",
        "HighlightBrush",
        "HighlightTextBrush",
        "HotTrackBrush",
        "InactiveBorderBrush",
        "InactiveCaptionBrush",
        "InactiveCaptionTextBrush",
        "InfoBrush",
        "InfoTextBrush",
        "MenuBrush",
        "MenuBarBrush",
        "MenuHighlightBrush",
        "MenuTextBrush",
        "ScrollBarBrush",
        "WindowBrush",
        "WindowFrameBrush",
        "WindowTextBrush",
        "ActiveBorderColor",
        "ActiveCaptionColor",
        "ActiveCaptionTextColor",
        "AppWorkspaceColor",
        "ControlColor",
        "ControlDarkColor",
        "ControlDarkDarkColor",
        "ControlLightColor",
        "ControlLightLightColor",
        "ControlTextColor",
        "DesktopColor",
        "GradientActiveCaptionColor",
        "GradientInactiveCaptionColor",
        "GrayTextColor",
        "HighlightColor",
        "HighlightTextColor",
        "HotTrackColor",
        "InactiveBorderColor",
        "InactiveCaptionColor",
        "InactiveCaptionTextColor",
        "InfoColor",
        "InfoTextColor",
        "MenuColor",
        "MenuBarColor",
        "MenuHighlightColor",
        "MenuTextColor",
        "ScrollBarColor",
        "WindowColor",
        "WindowFrameColor",
        "WindowTextColor",
        "InternalSystemColorsEnd",
        "InternalSystemFontsStart",
        "CaptionFontSize",
        "CaptionFontFamily",
        "CaptionFontStyle",
        "CaptionFontWeight",
        "CaptionFontTextDecorations",
        "SmallCaptionFontSize",
        "SmallCaptionFontFamily",
        "SmallCaptionFontStyle",
        "SmallCaptionFontWeight",
        "SmallCaptionFontTextDecorations",
        "MenuFontSize",
        "MenuFontFamily",
        "MenuFontStyle",
        "MenuFontWeight",
        "MenuFontTextDecorations",
        "StatusFontSize",
        "StatusFontFamily",
        "StatusFontStyle",
        "StatusFontWeight",
        "StatusFontTextDecorations",
        "MessageFontSize",
        "MessageFontFamily",
        "MessageFontStyle",
        "MessageFontWeight",
        "MessageFontTextDecorations",
        "IconFontSize",
        "IconFontFamily",
        "IconFontStyle",
        "IconFontWeight",
        "IconFontTextDecorations",
        "InternalSystemFontsEnd",
        "InternalSystemParametersStart",
        "ThinHorizontalBorderHeight",
        "ThinVerticalBorderWidth",
        "CursorWidth",
        "CursorHeight",
        "ThickHorizontalBorderHeight",
        "ThickVerticalBorderWidth",
        "FixedFrameHorizontalBorderHeight",
        "FixedFrameVerticalBorderWidth",
        "FocusHorizontalBorderHeight",
        "FocusVerticalBorderWidth",
        "FullPrimaryScreenWidth",
        "FullPrimaryScreenHeight",
        "HorizontalScrollBarButtonWidth",
        "HorizontalScrollBarHeight",
        "HorizontalScrollBarThumbWidth",
        "IconWidth",
        "IconHeight",
        "IconGridWidth",
        "IconGridHeight",
        "MaximizedPrimaryScreenWidth",
        "MaximizedPrimaryScreenHeight",
        "MaximumWindowTrackWidth",
        "MaximumWindowTrackHeight",
        "MenuCheckmarkWidth",
        "MenuCheckmarkHeight",
        "MenuButtonWidth",
        "MenuButtonHeight",
        "MinimumWindowWidth",
        "MinimumWindowHeight",
        "MinimizedWindowWidth",
        "MinimizedWindowHeight",
        "MinimizedGridWidth",
        "MinimizedGridHeight",
        "MinimumWindowTrackWidth",
        "MinimumWindowTrackHeight",
        "PrimaryScreenWidth",
        "PrimaryScreenHeight",
        "WindowCaptionButtonWidth",
        "WindowCaptionButtonHeight",
        "ResizeFrameHorizontalBorderHeight",
        "ResizeFrameVerticalBorderWidth",
        "SmallIconWidth",
        "SmallIconHeight",
        "SmallWindowCaptionButtonWidth",
        "SmallWindowCaptionButtonHeight",
        "VirtualScreenWidth",
        "VirtualScreenHeight",
        "VerticalScrollBarWidth",
        "VerticalScrollBarButtonHeight",
        "WindowCaptionHeight",
        "KanjiWindowHeight",
        "MenuBarHeight",
        "SmallCaptionHeight",
        "VerticalScrollBarThumbHeight",
        "IsImmEnabled",
        "IsMediaCenter",
        "IsMenuDropRightAligned",
        "IsMiddleEastEnabled",
        "IsMousePresent",
        "IsMouseWheelPresent",
        "IsPenWindows",
        "IsRemotelyControlled",
        "IsRemoteSession",
        "ShowSounds",
        "IsSlowMachine",
        "SwapButtons",
        "IsTabletPC",
        "VirtualScreenLeft",
        "VirtualScreenTop",
        "FocusBorderWidth",
        "FocusBorderHeight",
        "HighContrast",
        "DropShadow",
        "FlatMenu",
        "WorkArea",
        "IconHorizontalSpacing",
        "IconVerticalSpacing",
        "IconTitleWrap",
        "KeyboardCues",
        "KeyboardDelay",
        "KeyboardPreference",
        "KeyboardSpeed",
        "SnapToDefaultButton",
        "WheelScrollLines",
        "MouseHoverTime",
        "MouseHoverHeight",
        "MouseHoverWidth",
        "MenuDropAlignment",
        "MenuFade",
        "MenuShowDelay",
        "ComboBoxAnimation",
        "ClientAreaAnimation",
        "CursorShadow",
        "GradientCaptions",
        "HotTracking",
        "ListBoxSmoothScrolling",
        "MenuAnimation",
        "SelectionFade",
        "StylusHotTracking",
        "ToolTipAnimation",
        "ToolTipFade",
        "UIEffects",
        "MinimizeAnimation",
        "Border",
        "CaretWidth",
        "ForegroundFlashCount",
        "DragFullWindows",
        "BorderWidth",
        "ScrollWidth",
        "ScrollHeight",
        "CaptionWidth",
        "CaptionHeight",
        "SmallCaptionWidth",
        "MenuWidth",
        "MenuHeight",
        "ComboBoxPopupAnimation",
        "MenuPopupAnimation",
        "ToolTipPopupAnimation",
        "PowerLineStatus",
        "InternalSystemThemeStylesStart",
        "FocusVisualStyle",
        "NavigationChromeDownLevelStyle",
        "NavigationChromeStyle",
        "InternalSystemParametersEnd",
        "MenuItemSeparatorStyle",
        "GridViewScrollViewerStyle",
        "GridViewStyle",
        "GridViewItemContainerStyle",
        "StatusBarSeparatorStyle",
        "ToolBarButtonStyle",
        "ToolBarToggleButtonStyle",
        "ToolBarSeparatorStyle",
        "ToolBarCheckBoxStyle",
        "ToolBarRadioButtonStyle",
        "ToolBarComboBoxStyle",
        "ToolBarTextBoxStyle",
        "ToolBarMenuStyle",
        "InternalSystemThemeStylesEnd",
        "InternalSystemColorsExtendedStart",
        "InactiveSelectionHighlightBrush",
        "InactiveSelectionHighlightTextBrush",
        "AccentColor",
        "AccentColorLight1",
        "AccentColorLight2",
        "AccentColorLight3",
        "AccentColorDark1",
        "AccentColorDark2",
        "AccentColorDark3",
        "AccentColorBrush",
        "AccentColorLight1Brush",
        "AccentColorLight2Brush",
        "AccentColorLight3Brush",
        "AccentColorDark1Brush",
        "AccentColorDark2Brush",
        "AccentColorDark3Brush",
        "InternalSystemColorsExtendedEnd",
    ];

    /// <summary>The first and last identifier of each run of members that one class declares, and the name of the class.</summary>
    private static readonly (int First, int Last, string TypeName)[] Classes =
    [
        (ColorsStart + 1, ColorsEnd - 1, "SystemColors"),
        (ExtendedColorsStart + 1, ExtendedColorsEnd - 1, "SystemColors"),
        (FontsStart + 1, FontsEnd - 1, "SystemFonts"),
        (ParametersStart + 1, ParametersEnd - 1, "SystemParameters"),
        (MenuItemSeparatorStyle, MenuItemSeparatorStyle, "MenuItem"),
        (GridViewFirstStyle, GridViewLastStyle, "GridView"),
        (StatusBarSeparatorStyle, StatusBarSeparatorStyle, "StatusBar"),
        (ToolBarFirstStyle, ToolBarLastStyle, "ToolBar"),
    ];

    /// <summary>
    /// Finds the identifier that WPF's BAML writer stores for a static property that names a system resource key or its value, as
    /// <c>SystemResourceKey.GetBamlIdBasedOnSystemResourceKeyId</c> does: the name without the suffix "Key" is looked up in the
    /// enumeration, and the key has the negated identifier where the value has it displaced by the number of keys.
    /// </summary>
    /// <param name="targetType">The type that declares the property.</param>
    /// <param name="memberName">The name of the property, such as "ControlBrushKey" or "ControlBrush".</param>
    /// <returns>The negative identifier, or 0 when the name is not that of a system resource.</returns>
    internal static short GetBamlId(Type targetType, string memberName)
    {
        var isKey = memberName.EndsWith(KeySuffix, StringComparison.Ordinal);
        var id = Array.IndexOf(Names, GetEnumerationName(targetType, memberName, isKey));
        if (id < 0)
        {
            return 0;
        }

        if (id is > ExtendedColorsStart and < ExtendedColorsEnd)
        {
            return (short)-(id - ExtendedColorsStart + (isKey ? ExtendedKeysStart : ExtendedResourcesStart));
        }

        return (short)-(isKey ? id : id + KeysEnd);
    }

    /// <summary>Resolves a BAML identifier of a system resource to the static member that it names.</summary>
    /// <param name="bamlId">The identifier of the value, which is the negation of the negative identifier of the record.</param>
    /// <param name="typeName">The name of the type that declares the member, such as "SystemColors".</param>
    /// <param name="memberName">The name of the member, such as "ControlBrushKey" for a key or "ControlBrush" for the value.</param>
    /// <returns>Whether the identifier names a system resource.</returns>
    internal static bool TryGetStaticMember(int bamlId, out string typeName, out string memberName)
    {
        typeName = string.Empty;
        memberName = string.Empty;
        var (id, isKey) = ToKeyId(bamlId);
        if (id < 0 || id >= Names.Length)
        {
            return false;
        }

        typeName = GetClassName(id);
        if (typeName.Length == 0)
        {
            return false;
        }

        memberName = isKey ? GetKeyName(id, typeName) : Names[id];
        return true;
    }

    /// <summary>Gets the name that the enumeration of the system resource keys gives a static property.</summary>
    /// <param name="targetType">The type that declares the property.</param>
    /// <param name="memberName">The name of the property.</param>
    /// <param name="isKey">Whether the name ends with the suffix of a key.</param>
    /// <returns>The name without the suffix, which has the name of the control in front for the keys of the styles of a menu item, a tool bar and a status bar.</returns>
    private static string GetEnumerationName(Type targetType, string memberName, bool isKey)
    {
        if (!isKey)
        {
            return memberName;
        }

        var field = memberName[..^KeySuffixLength];
        return targetType == typeof(MenuItem) || targetType == typeof(ToolBar) || targetType == typeof(StatusBar) ? targetType.Name + field : field;
    }

    /// <summary>Takes a BAML identifier to the identifier of the enumeration, as <c>GetSystemResourceKeyIdFromBamlId</c> does.</summary>
    /// <param name="bamlId">The BAML identifier.</param>
    /// <returns>The identifier of the member and whether the BAML identifier is that of a key and not of its value.</returns>
    private static (int Id, bool IsKey) ToKeyId(int bamlId) => bamlId switch
    {
        > KeysEnd and < ResourcesEnd => (bamlId - KeysEnd, false),
        > ResourcesEnd and < ExtendedKeysEnd => (bamlId - (ResourcesEnd - ExtendedColorsStart), true),
        > ExtendedKeysEnd and < ExtendedResourcesEnd => (bamlId - (ExtendedKeysEnd - ExtendedColorsStart), false),
        _ => (bamlId, true),
    };

    /// <summary>Gets the name of the class that declares a system resource.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The class name, or an empty string for a marker.</returns>
    private static string GetClassName(int id)
    {
        for (var index = 0; index < Classes.Length; index++)
        {
            var (first, last, typeName) = Classes[index];
            if (id >= first && id <= last)
            {
                return typeName;
            }
        }

        return string.Empty;
    }

    /// <summary>Gets the name of the static member that holds the key of a system resource.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="typeName">The class that declares it.</param>
    /// <returns>The member name.</returns>
    private static string GetKeyName(int id, string typeName) => typeName switch
    {
        "MenuItem" or "StatusBar" => "SeparatorStyleKey",
        "ToolBar" => $"{Names[id]}Key"[ToolBarPrefixLength..],
        _ => $"{Names[id]}Key",
    };
}
