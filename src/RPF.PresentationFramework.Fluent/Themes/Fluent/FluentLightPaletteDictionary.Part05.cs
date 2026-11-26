// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Resources/Theme/Light.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;

namespace Microsoft.Windows.Themes;

/// <summary>Part 5 of the theme dictionary resources/theme/light: instance methods that create its resources.</summary>
internal sealed partial class FluentLightPaletteDictionary
{
    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build520()
    {
        _resources.Add(TextControlStrongStrokeColorDisa, ThemeBuildSupport.ColorOf(Text37000000));
        _resources.Add(TextSurfaceStrokeColorDefault, ThemeBuildSupport.ColorOf("#66757575"));
        _resources.Add(TextSurfaceStrokeColorFlyout, ThemeBuildSupport.ColorOf(Text0F000000));
        _resources.Add(TextSurfaceStrokeColorInverse, ThemeBuildSupport.ColorOf("#15FFFFFF"));
        _resources.Add(TextDividerStrokeColorDefault, ThemeBuildSupport.ColorOf(Text0F000000));
        _resources.Add(TextFocusStrokeColorOuter, ThemeBuildSupport.ColorOf(TextE4000000));
        _resources.Add(TextFocusStrokeColorInner, ThemeBuildSupport.ColorOf(TextB3FFFFFF));
        _resources.Add(TextCardBackgroundFillColorDefau, ThemeBuildSupport.ColorOf(TextB3FFFFFF));
        _resources.Add(TextCardBackgroundFillColorSecon, ThemeBuildSupport.ColorOf(Text80F6F6F6));
        _resources.Add(TextSmokeFillColorDefault, ThemeBuildSupport.ColorOf("#4D000000"));
        _resources.Add(TextLayerFillColorDefault, ThemeBuildSupport.ColorOf("#80FFFFFF"));
        _resources.Add(TextLayerFillColorAlt, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add(TextLayerOnAcrylicFillColorDefau, ThemeBuildSupport.ColorOf(Text40FFFFFF));
        _resources.Add(TextLayerOnAccentAcrylicFillColo, ThemeBuildSupport.ColorOf(Text40FFFFFF));
        _resources.Add(TextAcrylicBackgroundFillColorDe, ThemeBuildSupport.ColorOf(TextF9F9F9));
        _resources.Add(TextLayerOnMicaBaseAltFillColorD, ThemeBuildSupport.ColorOf(TextB3FFFFFF));
        _resources.Add(TextLayerOnMicaBaseAltFillColorS, ThemeBuildSupport.ColorOf("#0A000000"));
        _resources.Add(TextLayerOnMicaBaseAltFillColorT, ThemeBuildSupport.ColorOf(TextF9F9F9));
        _resources.Add(TextLayerOnMicaBaseAltFillColorT2, ThemeBuildSupport.ColorOf("#00000000"));
        _resources.Add(TextSolidBackgroundFillColorBase, ThemeBuildSupport.ColorOf(TextF3F3F3));
        _resources.Add(TextSolidBackgroundFillColorSeco, ThemeBuildSupport.ColorOf("#EEEEEE"));
        _resources.Add(TextSolidBackgroundFillColorTert, ThemeBuildSupport.ColorOf(TextF9F9F9));
        _resources.Add(TextSolidBackgroundFillColorQuar, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add("SolidBackgroundFillColorTransparent", ThemeBuildSupport.ColorOf("#00F3F3F3"));
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build521()
    {
        _resources.Add(TextSolidBackgroundFillColorBase2, ThemeBuildSupport.ColorOf("#DADADA"));
        _resources.Add(TextSystemFillColorSuccess, ThemeBuildSupport.ColorOf("#0F7B0F"));
        _resources.Add(TextSystemFillColorCaution, ThemeBuildSupport.ColorOf("#9D5D00"));
        _resources.Add(TextSystemFillColorCritical, ThemeBuildSupport.ColorOf("#C42B1C"));
        _resources.Add(TextSystemFillColorNeutral, ThemeBuildSupport.ColorOf(Text72000000));
        _resources.Add(TextSystemFillColorSolidNeutral, ThemeBuildSupport.ColorOf("#8A8A8A"));
        _resources.Add(TextSystemFillColorAttentionBack, ThemeBuildSupport.ColorOf(Text80F6F6F6));
        _resources.Add(TextSystemFillColorSuccessBackgr, ThemeBuildSupport.ColorOf("#DFF6DD"));
        _resources.Add(TextSystemFillColorCautionBackgr, ThemeBuildSupport.ColorOf("#FFF4CE"));
        _resources.Add(TextSystemFillColorCriticalBackg, ThemeBuildSupport.ColorOf("#FDE7E9"));
        _resources.Add(TextSystemFillColorNeutralBackgr, ThemeBuildSupport.ColorOf(Text06000000));
        _resources.Add(TextSystemFillColorSolidAttentio, ThemeBuildSupport.ColorOf("#F7F7F7"));
        _resources.Add(TextSystemFillColorSolidNeutralB, ThemeBuildSupport.ColorOf(TextF3F3F3));
        _resources.Add(TextSystemAccentColor, SystemColors.AccentColor);
        _resources.Add("SystemAccentColorLight1", SystemColors.AccentColorLight1);
        _resources.Add("SystemAccentColorLight2", SystemColors.AccentColorLight2);
        _resources.Add("SystemAccentColorLight3", SystemColors.AccentColorLight3);
        _resources.Add(TextSystemAccentColorDark1, SystemColors.AccentColorDark1);
        _resources.Add(TextSystemAccentColorDark2, SystemColors.AccentColorDark2);
        _resources.Add(TextSystemAccentColorDark3, SystemColors.AccentColorDark3);
        _resources.Add("AccentTextFillColorPrimaryBrush", Create3());
        _resources.Add("AccentTextFillColorSecondaryBrush", Create4());
        _resources.Add("AccentTextFillColorTertiaryBrush", Create5());
        _resources.Add("AccentTextFillColorDisabledBrush", Create6());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build522()
    {
        _resources.Add("TextOnAccentFillColorSelectedTextBrush", Create7());
        _resources.Add("TextOnAccentFillColorPrimaryBrush", Create8());
        _resources.Add("TextOnAccentFillColorSecondaryBrush", Create9());
        _resources.Add("TextOnAccentFillColorDisabledBrush", Create10());
        _resources.Add("AccentFillColorSelectedTextBackgroundBrush", Create11());
        _resources.Add("AccentFillColorDefaultBrush", Create5());
        _resources.Add("AccentFillColorSecondaryBrush", Create13());
        _resources.Add("AccentFillColorTertiaryBrush", Create14());
        _resources.Add("AccentFillColorDisabledBrush", Create15());
        _resources.Add("SystemFillColorAttentionBrush", Create11());
        _resources.Add(TextSystemColorWindowTextColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorWindowColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorButtonFaceColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorButtonTextColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorHighlightColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorHighlightTextColo, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorHotlightColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add(TextSystemColorGrayTextColor, ThemeBuildSupport.ColorOf(TextFF00FF));
        _resources.Add("TextFillColorPrimaryBrush", Create17());
        _resources.Add("TextFillColorSecondaryBrush", Create18());
        _resources.Add("TextFillColorTertiaryBrush", Create19());
        _resources.Add("TextFillColorDisabledBrush", Create20());
        _resources.Add("TextFillColorInverseBrush", Create21());
        _resources.Add("ControlFillColorDefaultBrush", Create22());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build523()
    {
        _resources.Add("ControlFillColorSecondaryBrush", Create23());
        _resources.Add("ControlFillColorTertiaryBrush", Create24());
        _resources.Add("ControlFillColorDisabledBrush", Create25());
        _resources.Add("ControlFillColorTransparentBrush", Create26());
        _resources.Add("ControlFillColorInputActiveBrush", Create27());
        _resources.Add("ControlStrongFillColorDefaultBrush", Create28());
        _resources.Add("ControlStrongFillColorDisabledBrush", Create29());
        _resources.Add("ControlSolidFillColorDefaultBrush", Create30());
        _resources.Add("SubtleFillColorTransparentBrush", Create31());
        _resources.Add("SubtleFillColorSecondaryBrush", Create32());
        _resources.Add("SubtleFillColorTertiaryBrush", Create33());
        _resources.Add("SubtleFillColorDisabledBrush", Create34());
        _resources.Add("ControlAltFillColorTransparentBrush", Create35());
        _resources.Add("ControlAltFillColorSecondaryBrush", Create36());
        _resources.Add("ControlAltFillColorTertiaryBrush", Create37());
        _resources.Add("ControlAltFillColorQuarternaryBrush", Create38());
        _resources.Add("ControlAltFillColorDisabledBrush", Create39());
        _resources.Add("ControlOnImageFillColorDefaultBrush", Create40());
        _resources.Add("ControlOnImageFillColorSecondaryBrush", Create41());
        _resources.Add("ControlOnImageFillColorTertiaryBrush", Create42());
        _resources.Add("ControlOnImageFillColorDisabledBrush", Create43());
        _resources.Add("ControlStrokeColorDefaultBrush", Create44());
        _resources.Add("ControlStrokeColorSecondaryBrush", Create45());
        _resources.Add("ControlStrokeColorOnAccentDefaultBrush", Create46());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build524()
    {
        _resources.Add("ControlStrokeColorOnAccentSecondaryBrush", Create47());
        _resources.Add("ControlStrokeColorOnAccentTertiaryBrush", Create48());
        _resources.Add("ControlStrokeColorOnAccentDisabledBrush", Create49());
        _resources.Add("ControlStrokeColorForStrongFillWhenOnImageBrush", Create50());
        _resources.Add("CardStrokeColorDefaultBrush", Create51());
        _resources.Add("CardStrokeColorDefaultSolidBrush", Create52());
        _resources.Add("ControlStrongStrokeColorDefaultBrush", Create53());
        _resources.Add("ControlStrongStrokeColorDisabledBrush", Create54());
        _resources.Add("SurfaceStrokeColorDefaultBrush", Create55());
        _resources.Add("SurfaceStrokeColorFlyoutBrush", Create56());
        _resources.Add("SurfaceStrokeColorInverseBrush", Create57());
        _resources.Add("DividerStrokeColorDefaultBrush", Create58());
        _resources.Add("FocusStrokeColorOuterBrush", Create59());
        _resources.Add("FocusStrokeColorInnerBrush", Create60());
        _resources.Add("CardBackgroundFillColorDefaultBrush", Create61());
        _resources.Add("CardBackgroundFillColorSecondaryBrush", Create62());
        _resources.Add("SmokeFillColorDefaultBrush", Create63());
        _resources.Add("LayerFillColorDefaultBrush", Create64());
        _resources.Add("LayerFillColorAltBrush", Create65());
        _resources.Add("LayerOnAcrylicFillColorDefaultBrush", Create66());
        _resources.Add("LayerOnAccentAcrylicFillColorDefaultBrush", Create67());
        _resources.Add("LayerOnMicaBaseAltFillColorDefaultBrush", Create68());
        _resources.Add("LayerOnMicaBaseAltFillColorSecondaryBrush", Create69());
        _resources.Add("LayerOnMicaBaseAltFillColorTertiaryBrush", Create70());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build525()
    {
        _resources.Add("LayerOnMicaBaseAltFillColorTransparentBrush", Create71());
        _resources.Add("SolidBackgroundFillColorBaseBrush", Create72());
        _resources.Add("SolidBackgroundFillColorSecondaryBrush", Create73());
        _resources.Add("SolidBackgroundFillColorTertiaryBrush", Create74());
        _resources.Add("SolidBackgroundFillColorQuarternaryBrush", Create75());
        _resources.Add("SolidBackgroundFillColorBaseAltBrush", Create76());
        _resources.Add("SystemFillColorSuccessBrush", Create77());
        _resources.Add("SystemFillColorCautionBrush", Create78());
        _resources.Add("SystemFillColorCriticalBrush", Create79());
        _resources.Add("SystemFillColorNeutralBrush", Create80());
        _resources.Add("SystemFillColorSolidNeutralBrush", Create81());
        _resources.Add("SystemFillColorAttentionBackgroundBrush", Create82());
        _resources.Add("SystemFillColorSuccessBackgroundBrush", Create83());
        _resources.Add("SystemFillColorCautionBackgroundBrush", Create84());
        _resources.Add("SystemFillColorCriticalBackgroundBrush", Create85());
        _resources.Add("SystemFillColorNeutralBackgroundBrush", Create86());
        _resources.Add("SystemFillColorSolidAttentionBackgroundBrush", Create87());
        _resources.Add("SystemFillColorSolidNeutralBackgroundBrush", Create88());
        _resources.Add("ControlElevationBorderBrush", Create89());
        _resources.Add("CircleElevationBorderBrush", Create90());
        _resources.Add("AccentControlElevationBorderBrush", Create91());
        _resources.Add("TextControlElevationBorderBrush", Create92());
        _resources.Add("TextControlElevationBorderFocusedBrush", Create93());
        _resources.Add("SystemColorWindowTextColorBrush", Create94());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build526()
    {
        _resources.Add("SystemColorWindowColorBrush", Create95());
        _resources.Add("SystemColorButtonFaceColorBrush", Create96());
        _resources.Add("SystemColorButtonTextColorBrush", Create97());
        _resources.Add("SystemColorHighlightColorBrush", Create98());
        _resources.Add("SystemColorHighlightTextColorBrush", Create99());
        _resources.Add("SystemColorHotlightColorBrush", Create100());
        _resources.Add("SystemColorGrayTextColorBrush", Create101());
        _resources.Add("TextControlButtonBackground", Create26());
        _resources.Add("TextControlButtonBackgroundPointerOver", Create32());
        _resources.Add("TextControlButtonBackgroundPressed", Create33());
        _resources.Add("TextControlButtonBorderBrush", Create26());
        _resources.Add("TextControlButtonBorderBrushPointerOver", Create26());
        _resources.Add("TextControlButtonBorderBrushPressed", Create26());
        _resources.Add("TextControlButtonForeground", Create18());
        _resources.Add("TextControlButtonForegroundPointerOver", Create18());
        _resources.Add("TextControlButtonForegroundPressed", Create19());
        _resources.Add("BreadcrumbBarNormalForegroundBrush", Create17());
        _resources.Add("BreadcrumbBarHoverForegroundBrush", Create18());
        _resources.Add("BreadcrumbBarCurrentNormalForegroundBrush", Create17());
        _resources.Add("AccentButtonBackground", Create5());
        _resources.Add("AccentButtonBackgroundPointerOver", Create115());
        _resources.Add("AccentButtonBackgroundPressed", Create116());
        _resources.Add("AccentButtonBackgroundDisabled", Create15());
        _resources.Add("AccentButtonForeground", Create8());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build527()
    {
        _resources.Add("AccentButtonForegroundPointerOver", Create8());
        _resources.Add("AccentButtonForegroundPressed", Create9());
        _resources.Add("AccentButtonForegroundDisabled", Create10());
        _resources.Add("AccentButtonBorderBrush", Create91());
        _resources.Add("AccentButtonBorderBrushPointerOver", Create91());
        _resources.Add("AccentButtonBorderBrushPressed", Create124());
        _resources.Add("AccentButtonBorderBrushDisabled", Create124());
        _resources.Add("ButtonBackground", Create22());
        _resources.Add("ButtonBackgroundPointerOver", Create23());
        _resources.Add("ButtonBackgroundPressed", Create24());
        _resources.Add("ButtonBackgroundDisabled", Create25());
        _resources.Add("ButtonForeground", Create17());
        _resources.Add("ButtonForegroundPointerOver", Create17());
        _resources.Add("ButtonForegroundPressed", Create18());
        _resources.Add("ButtonForegroundDisabled", Create20());
        _resources.Add("ButtonBorderBrush", Create89());
        _resources.Add("ButtonBorderBrushPointerOver", Create89());
        _resources.Add("ButtonBorderBrushPressed", Create44());
        _resources.Add("ButtonBorderBrushDisabled", Create44());
        _resources.Add("CalendarViewForeground", Create17());
        _resources.Add("CalendarViewBackground", Create27());
        _resources.Add("CalendarViewBorderBrush", Create44());
        _resources.Add("CalendarViewItemBackgroundPointerOver", Create32());
        _resources.Add("CalendarViewSelectedBackground", Create5());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build528()
    {
        _resources.Add("CalendarViewSelectedBorderBrush", Create5());
        _resources.Add("CalendarViewTodayBackground", Create5());
        _resources.Add("CalendarViewTodayForeground", Create8());
        _resources.Add("CalendarViewNavigationButtonForeground", Create18());
        _resources.Add("CardBackground", Create61());
        _resources.Add("CardBackgroundPointerOver", Create23());
        _resources.Add("CardBackgroundPressed", Create24());
        _resources.Add("CardBackgroundDisabled", Create25());
        _resources.Add("CardForeground", Create17());
        _resources.Add("CardForegroundPointerOver", Create17());
        _resources.Add("CardForegroundPressed", Create18());
        _resources.Add("CardForegroundDisabled", Create20());
        _resources.Add("CardBorderBrush", Create51());
        _resources.Add("CardBorderBrushPressed", Create44());
        _resources.Add("CardBorderBrushDisabled", Create44());
        _resources.Add("CardFooterBackground", Create62());
        _resources.Add("CheckBoxForegroundUnchecked", Create17());
        _resources.Add("CheckBoxForegroundUncheckedDisabled", Create20());
        _resources.Add("CheckBoxCheckBackgroundFillUnchecked", Create36());
        _resources.Add("CheckBoxCheckBackgroundFillUncheckedPointerOver", Create37());
        _resources.Add("CheckBoxCheckBackgroundFillUncheckedPressed", Create38());
        _resources.Add("CheckBoxCheckBackgroundFillUncheckedDisabled", Create39());
        _resources.Add("CheckBoxCheckBackgroundFillIndeterminate", Create5());
        _resources.Add("CheckBoxCheckBackgroundFillIndeterminatePointerOver", Create115());
    }

    /// <summary>Adds the top level resources 265 to 288 to the dictionary.</summary>
    private void Build529()
    {
        _resources.Add("CheckBoxCheckBackgroundFillIndeterminatePressed", Create116());
        _resources.Add("CheckBoxCheckBackgroundFillChecked", Create5());
        _resources.Add("CheckBoxCheckBackgroundFillCheckedPointerOver", Create115());
        _resources.Add("CheckBoxCheckBackgroundFillCheckedPressed", Create116());
        _resources.Add("CheckBoxCheckBackgroundStrokeUnchecked", Create53());
        _resources.Add("CheckBoxCheckBackgroundStrokeUncheckedPointerOver", Create53());
        _resources.Add("CheckBoxCheckBackgroundStrokeUncheckedPressed", Create54());
        _resources.Add("CheckBoxCheckBackgroundStrokeUncheckedDisabled", Create54());
        _resources.Add("CheckBoxCheckBackgroundStrokeIndeterminate", Create5());
        _resources.Add("CheckBoxCheckBackgroundStrokeIndeterminatePointerOver", Create115());
        _resources.Add("CheckBoxCheckBackgroundStrokeIndeterminatePressed", Create116());
        _resources.Add("CheckBoxCheckBackgroundStrokeChecked", Create5());
        _resources.Add("CheckBoxCheckBackgroundStrokeCheckedPointerOver", Create115());
        _resources.Add("CheckBoxCheckBackgroundStrokeCheckedPressed", Create116());
        _resources.Add("CheckBoxBackgroundUnchecked", Create31());
        _resources.Add("CheckBoxBackgroundUncheckedPointerOver", Create31());
        _resources.Add("CheckBoxBackgroundUncheckedPressed", Create31());
        _resources.Add("CheckBoxBackgroundIndeterminate", Create31());
        _resources.Add("CheckBoxBackgroundIndeterminatePointerOver", Create31());
        _resources.Add("CheckBoxBackgroundIndeterminatePressed", Create31());
        _resources.Add("CheckBoxBackgroundChecked", Create31());
        _resources.Add("CheckBoxBackgroundCheckedPointerOver", Create31());
        _resources.Add("CheckBoxBackgroundCheckedPressed", Create31());
        _resources.Add("CheckBoxBorderBrushUnchecked", Create31());
    }

    /// <summary>Adds the top level resources 289 to 312 to the dictionary.</summary>
    private void Build530()
    {
        _resources.Add("CheckBoxBorderBrushUncheckedPointerOver", Create31());
        _resources.Add("CheckBoxBorderBrushUncheckedPressed", Create31());
        _resources.Add("CheckBoxBorderBrushIndeterminate", Create31());
        _resources.Add("CheckBoxBorderBrushIndeterminatePointerOver", Create31());
        _resources.Add("CheckBoxBorderBrushIndeterminatePressed", Create31());
        _resources.Add("CheckBoxBorderBrushChecked", Create31());
        _resources.Add("CheckBoxBorderBrushCheckedPointerOver", Create31());
        _resources.Add("CheckBoxBorderBrushCheckedPressed", Create31());
        _resources.Add("CheckBoxCheckGlyphForeground", Create8());
        _resources.Add("CheckBoxCheckGlyphForegroundPressed", Create9());
        _resources.Add("CheckBoxCheckGlyphForegroundDisabled", Create20());
        _resources.Add("ComboBoxBackground", Create22());
        _resources.Add("ComboBoxBackgroundPointerOver", Create23());
        _resources.Add("ComboBoxBackgroundPressed", Create24());
        _resources.Add("ComboBoxBackgroundDisabled", Create25());
        _resources.Add("ComboBoxForeground", Create17());
        _resources.Add("ComboBoxForegroundPointerOver", Create17());
        _resources.Add("ComboBoxForegroundPressed", Create17());
        _resources.Add("ComboBoxForegroundDisabled", Create20());
        _resources.Add("ComboBoxForegroundFocused", Create17());
        _resources.Add("ComboBoxForegroundFocusedPressed", Create17());
        _resources.Add("ComboBoxBorderBrush", Create89());
        _resources.Add("ComboBoxBorderBrushPointerOver", Create89());
        _resources.Add("ComboBoxBorderBrushPressed", Create44());
    }

    /// <summary>Adds the top level resources 313 to 336 to the dictionary.</summary>
    private void Build531()
    {
        _resources.Add("ComboBoxBorderBrushDisabled", Create44());
        _resources.Add("ComboBoxDropDownGlyphForeground", Create18());
        _resources.Add("ComboBoxDropDownGlyphForegroundFocused", Create18());
        _resources.Add("ComboBoxDropDownGlyphForegroundFocusedPressed", Create18());
        _resources.Add("ComboBoxDropDownGlyphForegroundDisabled", Create20());
        _resources.Add("ComboBoxDropDownForeground", Create17());
        _resources.Add("ComboBoxDropDownBackground", Create221());
        _resources.Add("ComboBoxDropDownBorderBrush", Create56());
        _resources.Add("ComboBoxDropDownBackgroundPointerOver", Create32());
        _resources.Add("ComboBoxDropDownBackgroundPointerPressed", Create33());
        _resources.Add("ComboBoxFocusedDropDownBackgroundPointerPressed", Create38());
        _resources.Add("ComboBoxEditableDropDownGlyphForeground", Create18());
        _resources.Add("ComboBoxBorderBrushFocused", Create5());
        _resources.Add("ComboBoxItemPillFillBrush", Create5());
        _resources.Add("ComboBoxItemBackgroundSelected", Create32());
        _resources.Add("ComboBoxItemForeground", Create17());
        _resources.Add("ComboBoxItemForegroundSelected", Create17());
        _resources.Add("ContentDialogSmokeFill", Create63());
        _resources.Add("ContentDialogBackground", Create72());
        _resources.Add("ContentDialogTopOverlay", Create65());
        _resources.Add("ContentDialogBorderBrush", Create55());
        _resources.Add("ContentDialogSeparatorBorderBrush", Create51());
        _resources.Add("ContentDialogForeground", Create17());
        _resources.Add("ContextMenuBackground", Create221());
    }

    /// <summary>Adds the top level resources 337 to 360 to the dictionary.</summary>
    private void Build532()
    {
        _resources.Add("ContextMenuBorderBrush", Create56());
        _resources.Add("ContextMenuForeground", Create17());
        _resources.Add("DataGridColumnFloatingHeaderBorderBrush", Create53());
        _resources.Add("DataGridHeaderDropSeparatorBackground", Create53());
        _resources.Add("DataGridHeaderSeparatorBrush", Create45());
        _resources.Add("DataGridColumnHeaderForeground", Create17());
        _resources.Add("DataGridColumnHeaderBackground", Create31());
        _resources.Add("DataGridHeaderBackground", Create33());
        _resources.Add("DataGridHeaderBackgroundPointerOver", Create32());
        _resources.Add("DataGridHeaderBackgroundPressed", Create33());
        _resources.Add("DataGridHeaderBackgroundDisabled", Create34());
        _resources.Add("DataGridHeaderBackgroundSelected", Create33());
        _resources.Add("DataGridHeaderBorderBrush", Create45());
        _resources.Add("DataGridHeaderBorderBrushPointerOver", Create45());
        _resources.Add("DataGridHeaderBorderBrushPressed", Create45());
        _resources.Add("DataGridHeaderBorderBrushDisabled", Create45());
        _resources.Add("DataGridHeaderBorderBrushSelected", Create45());
        _resources.Add("DataGridHeaderForegroundDisabled", Create20());
        _resources.Add("DataGridRowSelectedBackgroundThemeBrush", Create5());
        _resources.Add("DataGridRowSelectedForegroundThemeBrush", Create8());
        _resources.Add("DatePickerForeground", Create17());
        _resources.Add("DatePickerBackground", Create22());
        _resources.Add("DatePickerTextBoxForeground", Create17());
        _resources.Add("DatePickerTextBoxCaretBrush", Create17());
    }

    /// <summary>Adds the top level resources 361 to 384 to the dictionary.</summary>
    private void Build533()
    {
        _resources.Add("DatePickerBorderBrushFocused", Create5());
        _resources.Add("DatePickerBackgroundFocused", Create27());
        _resources.Add("DatePickerBackgroundPointerOver", Create23());
        _resources.Add("DatePickerPopupBackground", Create221());
        _resources.Add("ScrollBarButtonBackground", Create31());
        _resources.Add("ScrollBarButtonArrowForeground", Create28());
        _resources.Add("ScrollBarThumbFill", Create28());
        _resources.Add("ExpanderHeaderBackground", Create61());
        _resources.Add("ExpanderHeaderForeground", Create17());
        _resources.Add("ExpanderHeaderBorderBrush", Create51());
        _resources.Add("ExpanderHeaderBorderPointerOverBrush", Create51());
        _resources.Add("ExpanderHeaderDisabledForeground", Create20());
        _resources.Add("ExpanderHeaderDisabledBorderBrush", Create51());
        _resources.Add("ExpanderContentBackground", Create62());
        _resources.Add("WindowBackground", Create1());
        _resources.Add("WindowForeground", Create17());
        _resources.Add("FlyoutBackground", Create221());
        _resources.Add("FlyoutBorderBrush", Create56());
        _resources.Add("FrameBackground", Create281());
        _resources.Add("FrameForeground", Create17());
        _resources.Add("FrameMenuItemBackground", Create281());
        _resources.Add("FrameMenuItemBorderBrush", Create281());
        _resources.Add("FrameMenuItemBackgroundSelected", Create33());
        _resources.Add("FrameMenuItemForegroundDisabled", Create20());
    }

    /// <summary>Adds the top level resources 385 to 408 to the dictionary.</summary>
    private void Build534()
    {
        _resources.Add("GridsplitterBackground", Create35());
        _resources.Add("GridsplitterBackgroundPointerOver", Create37());
        _resources.Add("GridsplitterBackgroundPressed", Create38());
        _resources.Add("GridsplitterBackgroundDisabled", Create39());
        _resources.Add("GridsplitterForeground", Create28());
        _resources.Add("GridViewColumnHeaderGripperThumbFill", Create45());
        _resources.Add("GridViewColumnHeaderForeground", Create17());
        _resources.Add("GridViewColumnHeaderBackground", Create281());
        _resources.Add("GridViewColumnHeaderBackgroundPointerOver", Create32());
        _resources.Add("GridViewColumnHeaderBackgroundPressed", Create33());
        _resources.Add("GridViewColumnHeaderBackgroundDisabled", Create34());
        _resources.Add("GridViewColumnHeaderBorderBrush", Create281());
        _resources.Add("GridViewColumnHeaderBorderBrushPointerOver", Create281());
        _resources.Add("GridViewColumnHeaderBorderBrushPressed", Create281());
        _resources.Add("GridViewColumnHeaderBorderBrushDisabled", Create281());
        _resources.Add("GroupBoxBackground", Create281());
        _resources.Add("GroupBoxBorderBrush", Create281());
        _resources.Add("GroupBoxHeaderForeground", Create17());
        _resources.Add("HyperlinkForeground", Create3());
        _resources.Add("HyperlinkForegroundPointerOver", Create3());
        _resources.Add("HyperlinkForegroundDisabled", Create20());
        _resources.Add("HyperlinkButtonBackground", Create31());
        _resources.Add("HyperlinkButtonBackgroundPointerOver", Create32());
        _resources.Add("HyperlinkButtonBackgroundPressed", Create33());
    }

    /// <summary>Adds the top level resources 409 to 432 to the dictionary.</summary>
    private void Build535()
    {
        _resources.Add("HyperlinkButtonBackgroundDisabled", Create34());
        _resources.Add("HyperlinkButtonForeground", Create3());
        _resources.Add("HyperlinkButtonForegroundPointerOver", Create313());
        _resources.Add("HyperlinkButtonForegroundPressed", Create116());
        _resources.Add("HyperlinkButtonForegroundDisabled", Create20());
        _resources.Add("InfoBarBorderBrush", Create51());
        _resources.Add("InfoBarTitleForeground", Create17());
        _resources.Add("InfoBarErrorSeverityBackgroundBrush", Create85());
        _resources.Add("InfoBarWarningSeverityBackgroundBrush", Create84());
        _resources.Add("InfoBarSuccessSeverityBackgroundBrush", Create83());
        _resources.Add("InfoBarInformationalSeverityBackgroundBrush", Create82());
        _resources.Add("InfoBarErrorSeverityIconBackground", Create79());
        _resources.Add("InfoBarWarningSeverityIconBackground", Create78());
        _resources.Add("InfoBarSuccessSeverityIconBackground", Create77());
        _resources.Add("InfoBarInformationalSeverityIconBackground", Create11());
        _resources.Add("LabelForeground", Create17());
        _resources.Add(TextSystemChromeMediumLowColor, ThemeBuildSupport.ColorOf("#FFF2F2F2"));
        _resources.Add("ListBoxBackground", Create327());
        _resources.Add("ListBoxItemForeground", Create17());
        _resources.Add("ListBoxItemSelectedBackgroundThemeBrush", Create329());
        _resources.Add("ListBoxItemSelectedBackgroundPointerOverThemeBrush", Create330());
        _resources.Add("ListBoxItemSelectedBackgroundPressedThemeBrush", Create331());
        _resources.Add("ListBoxItemSelectedForegroundThemeBrush", Create17());
        _resources.Add("ListBoxItemUnselectedBackgroundPointerOverThemeBrush", Create37());
    }

    /// <summary>Adds the top level resources 433 to 456 to the dictionary.</summary>
    private void Build536()
    {
        _resources.Add("ListViewBackground", Create31());
        _resources.Add("ListViewBorderBrush", Create31());
        _resources.Add("ListViewItemForeground", Create17());
        _resources.Add("ListViewItemPillFillBrush", Create5());
        _resources.Add("ListViewItemBackgroundPointerOver", Create32());
        _resources.Add("LoadingScreenBackground", Create1());
        _resources.Add("LoadingScreenForeground", Create17());
        _resources.Add("MenuBarBackground", Create31());
        _resources.Add("MenuBarForeground", Create17());
        _resources.Add("MenuBarItemBackgroundSelected", Create33());
        _resources.Add("MenuBarItemBorderBrush", Create37());
        _resources.Add("MenuBarItemBackgroundPointerOver", Create33());
        _resources.Add("MessageBoxBackground", Create72());
        _resources.Add("MessageBoxForeground", Create17());
        _resources.Add("MessageBoxSeparatorBorderBrush", Create51());
        _resources.Add("MessageBoxTopOverlay", Create65());
        _resources.Add("NavigationViewItemForeground", Create17());
        _resources.Add("NavigationViewItemForegroundPointerOver", Create17());
        _resources.Add("NavigationViewItemForegroundPressed", Create18());
        _resources.Add("NavigationViewSelectionIndicatorForeground", Create5());
        _resources.Add("NavigationViewItemSeparatorForeground", Create58());
        _resources.Add("NavigationViewItemBackground", Create31());
        _resources.Add("NavigationViewItemBackgroundPointerOver", Create32());
        _resources.Add("NavigationViewItemBackgroundSelected", Create32());
    }

    /// <summary>Adds the top level resources 457 to 480 to the dictionary.</summary>
    private void Build537()
    {
        _resources.Add("NavigationViewItemBackgroundPressed", Create33());
        _resources.Add("NavigationViewItemBorderBrush", Create31());
        _resources.Add("NavigationViewContentBackground", Create64());
        _resources.Add("NavigationViewContentGridBorderBrush", Create51());
        _resources.Add("NavigationViewItemBackgroundSelectedLeftFluent", Create22());
        _resources.Add("NavigationViewItemForegroundLeftFluent", Create17());
        _resources.Add("NavigationViewItemForegroundPointerOverLeftFluent", Create17());
        _resources.Add("NavigationWindowBackground", Create1());
        _resources.Add("NavigationWindowForeground", Create17());
        _resources.Add("PageForeground", Create17());
        _resources.Add("PageBackground", Create31());
        _resources.Add("ProgressBarForeground", Create5());
        _resources.Add("ProgressBarBackground", Create53());
        _resources.Add("ProgressBarBorderBrush", Create44());
        _resources.Add("ProgressBarIndeterminateBackground", Create124());
        _resources.Add("ProgressBarIndeterminateBorderBrush", Create124());
        _resources.Add("ProgressRingForegroundThemeBrush", Create5());
        _resources.Add("ProgressRingBackgroundThemeBrush", Create26());
        _resources.Add("RadioButtonForeground", Create17());
        _resources.Add("RadioButtonForegroundDisabled", Create20());
        _resources.Add("RadioButtonBackground", Create31());
        _resources.Add("RadioButtonBackgroundPointerOver", Create31());
        _resources.Add("RadioButtonBackgroundPressed", Create31());
        _resources.Add("RadioButtonBackgroundDisabled", Create26());
    }

    /// <summary>Adds the top level resources 481 to 504 to the dictionary.</summary>
    private void Build538()
    {
        _resources.Add("RadioButtonBorderBrush", Create31());
        _resources.Add("RadioButtonBorderBrushPointerOver", Create31());
        _resources.Add("RadioButtonBorderBrushPressed", Create31());
        _resources.Add("RadioButtonOuterEllipseCheckedStroke", Create5());
        _resources.Add("RadioButtonOuterEllipseCheckedStrokePointerOver", Create115());
        _resources.Add("RadioButtonCheckGlyphFill", Create8());
        _resources.Add("RadioButtonCheckOuterEllipseCheckedStrokePressed", Create116());
        _resources.Add("RadioButtonCheckOuterEllipseCheckedFillPointerOver", Create115());
        _resources.Add("RadioButtonCheckOuterEllipseCheckedFillPressed", Create116());
        _resources.Add("RadioButtonOuterEllipseFill", Create36());
        _resources.Add("RadioButtonOuterEllipseFillPointerOver", Create37());
        _resources.Add("RadioButtonOuterEllipseFillPressed", Create38());
        _resources.Add("RadioButtonOuterEllipseFillDisabled", Create39());
        _resources.Add("RadioButtonOuterEllipseStroke", Create53());
        _resources.Add("RadioButtonOuterEllipseStrokePointerOver", Create53());
        _resources.Add("RadioButtonOuterEllipseStrokePressed", Create54());
        _resources.Add("RadioButtonOuterEllipseStrokeDisabled", Create54());
        _resources.Add("RadioButtonOuterEllipseCheckedFill", Create5());
        _resources.Add("RadioButtonOuterEllipseCheckedFillDisabled", Create15());
        _resources.Add("RadioButtonOuterEllipseCheckedStrokeDisabled", Create15());
        _resources.Add("RatingControlSelectedForeground", Create5());
        _resources.Add("ResizeGripForeground", Create28());
        _resources.Add("RepeatButtonBackground", Create22());
        _resources.Add("RepeatButtonBackgroundPointerOver", Create23());
    }

    /// <summary>Adds the top level resources 505 to 528 to the dictionary.</summary>
    private void Build539()
    {
        _resources.Add("RepeatButtonBackgroundPressed", Create24());
        _resources.Add("RepeatButtonBackgroundDisabled", Create25());
        _resources.Add("RepeatButtonBorderBrushDisabled", Create44());
        _resources.Add("RepeatButtonBorderBrushPressed", Create44());
        _resources.Add("RepeatButtonForeground", Create17());
        _resources.Add("RepeatButtonForegroundPressed", Create18());
        _resources.Add("RepeatButtonForegroundDisabled", Create20());
        _resources.Add("ScrollBarTrackFill", Create31());
        _resources.Add("ScrollBarTrackStroke", Create31());
        _resources.Add("ScrollBarTrackFillPointerOver", Create221());
        _resources.Add("SeparatorBorderBrush", Create58());
        _resources.Add("SliderTrackFill", Create28());
        _resources.Add("SliderTrackFillPointerOver", Create28());
        _resources.Add("SliderTickBarFill", Create28());
        _resources.Add("SliderOuterThumbBackground", Create30());
        _resources.Add("SliderThumbBackground", Create5());
        _resources.Add("SliderThumbBackgroundPointerOver", Create115());
        _resources.Add("SnackBarBackground", Create221());
        _resources.Add("SnackBarForeground", Create17());
        _resources.Add("SnackBarBorderBrush", Create56());
        _resources.Add("StatusBarItemBackground", Create281());
        _resources.Add("StatusBarItemBackgroundDisabled", Create25());
        _resources.Add("StatusBarItemForegroundDisabled", Create20());
        _resources.Add("TabViewBackground", Create31());
    }

    /// <summary>Adds the top level resources 529 to 552 to the dictionary.</summary>
    private void Build540()
    {
        _resources.Add("TabViewForeground", Create17());
        _resources.Add("TabViewItemForegroundSelected", Create17());
        _resources.Add("TabViewBorderBrush", Create51());
        _resources.Add("TabViewItemHeaderBackground", Create71());
        _resources.Add("TabViewItemHeaderBackgroundSelected", Create74());
        _resources.Add("TabViewSelectedItemBorderBrush", Create51());
        _resources.Add("TextControlBackground", Create22());
        _resources.Add("TextControlBackgroundPointerOver", Create23());
        _resources.Add("TextControlBackgroundFocused", Create27());
        _resources.Add("TextControlBackgroundDisabled", Create25());
        _resources.Add("TextControlForeground", Create17());
        _resources.Add("TextControlForegroundPointerOver", Create17());
        _resources.Add("TextControlForegroundFocused", Create17());
        _resources.Add("TextControlForegroundDisabled", Create20());
        _resources.Add("TextControlBorderBrush", Create92());
        _resources.Add("TextControlBorderBrushPointerOver", Create92());
        _resources.Add("TextControlBorderBrushFocused", Create93());
        _resources.Add("TextControlBorderBrushDisabled", Create44());
        _resources.Add("TextControlSelectionHighlightColor", Create11());
        _resources.Add("TextControlFocusedBorderBrush", Create5());
        _resources.Add("TextControlPlaceholderForeground", Create18());
        _resources.Add("ThumbBackground", Create28());
        _resources.Add("ThumbBackgroundDisabled", Create29());
        _resources.Add("ThumbRateForeground", Create5());
    }

    /// <summary>Adds the top level resources 553 to 576 to the dictionary.</summary>
    private void Build541()
    {
        _resources.Add("TimePickerButtonBackground", Create24());
        _resources.Add("TimePickerButtonBackgroundPointerOver", Create23());
        _resources.Add("TimePickerButtonBackgroundPressed", Create24());
        _resources.Add("TimePickerButtonBackgroundDisabled", Create25());
        _resources.Add("TimePickerButtonBorderBrushPressed", Create44());
        _resources.Add("TimePickerButtonBorderBrushDisabled", Create44());
        _resources.Add("TimePickerButtonForegroundDefault", Create18());
        _resources.Add("TimePickerButtonForegroundPointerOver", Create17());
        _resources.Add("TimePickerButtonForegroundPressed", Create18());
        _resources.Add("TimePickerButtonForegroundDisabled", Create20());
        _resources.Add("ToggleButtonBackground", Create22());
        _resources.Add("ToggleButtonBackgroundPointerOver", Create23());
        _resources.Add("ToggleButtonBackgroundPressed", Create24());
        _resources.Add("ToggleButtonBackgroundDisabled", Create25());
        _resources.Add("ToggleButtonBackgroundChecked", Create5());
        _resources.Add("ToggleButtonBackgroundCheckedPointerOver", Create115());
        _resources.Add("ToggleButtonBackgroundCheckedPressed", Create116());
        _resources.Add("ToggleButtonBackgroundCheckedDisabled", Create15());
        _resources.Add("ToggleButtonBorderBrushDisabled", Create44());
        _resources.Add("ToggleButtonBorderBrushPressed", Create44());
        _resources.Add("ToggleButtonBorderBrushCheckedPressed", Create26());
        _resources.Add("ToggleButtonBorderBrushCheckedDisabled", Create26());
        _resources.Add("ToggleButtonForeground", Create17());
        _resources.Add("ToggleButtonForegroundPressed", Create18());
    }

    /// <summary>Adds the top level resources 577 to 600 to the dictionary.</summary>
    private void Build542()
    {
        _resources.Add("ToggleButtonForegroundChecked", Create8());
        _resources.Add("ToggleButtonForegroundDisabled", Create20());
        _resources.Add("ToggleButtonForegroundCheckedPressed", Create9());
        _resources.Add("ToggleButtonForegroundCheckedDisabled", Create10());
        _resources.Add("ToggleSwitchContentForeground", Create17());
        _resources.Add("ToggleSwitchContentForegroundDisabled", Create20());
        _resources.Add("ToggleSwitchStrokeOff", Create53());
        _resources.Add("ToggleSwitchStrokeOffPointerOver", Create53());
        _resources.Add("ToggleSwitchStrokeOffDisabled", Create54());
        _resources.Add("ToggleSwitchStrokeOn", Create5());
        _resources.Add("ToggleSwitchStrokeOnPointerOver", Create5());
        _resources.Add("ToggleSwitchStrokeOnDisabled", Create15());
        _resources.Add("ToggleSwitchFillOn", Create5());
        _resources.Add("ToggleSwitchFillOnPointerOver", Create115());
        _resources.Add("ToggleSwitchFillOnDisabled", Create15());
        _resources.Add("ToggleSwitchFillOff", Create36());
        _resources.Add("ToggleSwitchFillOffPointerOver", Create37());
        _resources.Add("ToggleSwitchFillOffDisabled", Create39());
        _resources.Add("ToggleSwitchKnobFillOff", Create18());
        _resources.Add("ToggleSwitchKnobFillOffPointerOver", Create18());
        _resources.Add("ToggleSwitchKnobFillOffPressed", Create18());
        _resources.Add("ToggleSwitchKnobFillOffDisabled", Create20());
        _resources.Add("ToggleSwitchKnobFillOn", Create8());
        _resources.Add("ToggleSwitchKnobFillOnPointerOver", Create8());
    }

    /// <summary>Adds the top level resources 601 to 616 to the dictionary.</summary>
    private void Build543()
    {
        _resources.Add("ToggleSwitchKnobFillOnPressed", Create8());
        _resources.Add("ToggleSwitchKnobFillOnDisabled", Create10());
        _resources.Add("ToolTipBackgroundBrush", Create221());
        _resources.Add("ToolTipBorderBrush", Create56());
        _resources.Add("ToolTipForegroundBrush", Create17());
        _resources.Add("ToolTipForeground", Create17());
        _resources.Add("ToolTipBackground", Create221());
        _resources.Add("TreeViewItemBackground", Create31());
        _resources.Add("TreeViewItemBackgroundPointerOver", Create32());
        _resources.Add("TreeViewItemBackgroundSelected", Create32());
        _resources.Add("TreeViewItemForeground", Create17());
        _resources.Add("TreeViewItemSelectionIndicatorForeground", Create5());
        _resources.Add("CalendarViewButtonForeground", Create18());
        _resources.Add("DatePickerFocusedBorderBrush", Create5());
        _resources.Add("ListBoxItemBackgroundSelectedPressedThemeBrush", Create331());
        _resources.Add("MenuBarItemBackgroundMousePointer", Create33());
    }
}
