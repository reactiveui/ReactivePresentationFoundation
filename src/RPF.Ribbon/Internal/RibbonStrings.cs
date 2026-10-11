// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Resources/Strings.resx.
using System.Globalization;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Holds the strings of the ribbon: the neutral text of WPF, or its translation for the UI culture of the thread when WPF ships one.</summary>
internal static partial class RibbonStrings
{
    /// <summary>The letters of the Latin alphabet, which most languages use for the key tips of the quick access toolbar.</summary>
    private const string LatinAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>The neutral strings, in the order of the string identifiers.</summary>
    private static readonly string[] Neutral =
    [
        "Element is not a valid KeyTip scope.",
        "Row Down",
        "Row Up",
        "'{0}' can only host a RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery or RibbonSepara" +
            "tor. '{1}' is an invalid container.",
        "'{0}' parameter cannot be Infinity for RibbonControlLengthUnitType.Star.",
        "'{0}' parameter cannot be NaN.",
        "'{0}' parameter is not valid. Valid values are RibbonControlLengthUnitType.Auto, RibbonControlLengthUnitType.P" +
            "ixel, RibbonControlLengthUnitType.Item, or RibbonControlLengthUnitType.Star.",
        "Offset cannot be infinity or NaN.",
        "'{0}' can only host a RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery or RibbonSeparator. '{1}' is an inval" +
            "id container.",
        LatinAlphabet,
        "Resize parameters out of bounds.",
        "_Add gallery to Quick Access Toolbar",
        "_Add to Quick Access Toolbar",
        "Ma_ximize the Ribbon",
        "Mi_nimize the Ribbon",
        "_Remove from Quick Access Toolbar",
        "_Show Quick Access Toolbar above the Ribbon",
        "_Show Quick Access Toolbar below the Ribbon",
        "All",
        "RibbonGroupsPanel RegisterStarLayoutProvider and UnregisterStarLayoutProvider accepts only IProvideStarLayoutI" +
            "nfo instances.",
        "More controls",
        "Window must be shown before extending glass",
        "Cannot set both ContextualTabGroupHeadersSource and ContextualTabGroupHeaders.",
        "The target element cannot receive focus.",
        "Cannot perform operation.",
        "Element does not exist or it is virtualized.",
    ];

    /// <summary>The strings, in the order of the tables.</summary>
    private enum StringId
    {
        /// <summary>The string ElementNotKeyTipScope.</summary>
        ElementNotKeyTipScope,

        /// <summary>The string InRibbonGalleryScrollDownButtonAutomationName.</summary>
        InRibbonGalleryScrollDownButtonAutomationName,

        /// <summary>The string InRibbonGalleryScrollUpButtonAutomationName.</summary>
        InRibbonGalleryScrollUpButtonAutomationName,

        /// <summary>The string InvalidApplicationMenuOrItemContainer.</summary>
        InvalidApplicationMenuOrItemContainer,

        /// <summary>The string InvalidCtorParameterNoInfinityForStarSize.</summary>
        InvalidCtorParameterNoInfinityForStarSize,

        /// <summary>The string InvalidCtorParameterNoNaN.</summary>
        InvalidCtorParameterNoNaN,

        /// <summary>The string InvalidCtorParameterUnknownRibbonControlLengthUnitType.</summary>
        InvalidCtorParameterUnknownRibbonControlLengthUnitType,

        /// <summary>The string InvalidKeyTipOffset.</summary>
        InvalidKeyTipOffset,

        /// <summary>The string InvalidMenuButtonOrItemContainer.</summary>
        InvalidMenuButtonOrItemContainer,

        /// <summary>The string QATKeyTipCharacters.</summary>
        QATKeyTipCharacters,

        /// <summary>The string ResizeParametersNotValid.</summary>
        ResizeParametersNotValid,

        /// <summary>The string AddGalleryToQuickAccessToolBar.</summary>
        AddGalleryToQuickAccessToolBar,

        /// <summary>The string AddToQuickAccessToolBar.</summary>
        AddToQuickAccessToolBar,

        /// <summary>The string MaximizeTheRibbon.</summary>
        MaximizeTheRibbon,

        /// <summary>The string MinimizeTheRibbon.</summary>
        MinimizeTheRibbon,

        /// <summary>The string RemoveFromQuickAccessToolBar.</summary>
        RemoveFromQuickAccessToolBar,

        /// <summary>The string ShowQuickAccessToolBarAbove.</summary>
        ShowQuickAccessToolBarAbove,

        /// <summary>The string ShowQuickAccessToolBarBelow.</summary>
        ShowQuickAccessToolBarBelow,

        /// <summary>The string GalleryAllFilter.</summary>
        GalleryAllFilter,

        /// <summary>The string RibbonGroupsPanelInvalidRegistrationParameter.</summary>
        RibbonGroupsPanelInvalidRegistrationParameter,

        /// <summary>The string QuickAccessToolBarOverflowButtonToolTip.</summary>
        QuickAccessToolBarOverflowButtonToolTip,

        /// <summary>The string ExtendUnShownGlass.</summary>
        ExtendUnShownGlass,

        /// <summary>The string ContextualTabHeadersSourceInvalid.</summary>
        ContextualTabHeadersSourceInvalid,

        /// <summary>The string SetFocusFailed.</summary>
        SetFocusFailed,

        /// <summary>The string UiaOperationCannotBePerformed.</summary>
        UiaOperationCannotBePerformed,

        /// <summary>The string VirtualizedElement.</summary>
        VirtualizedElement,
    }

    /// <summary>Gets the string ElementNotKeyTipScope.</summary>
    internal static string ElementNotKeyTipScope => Get(StringId.ElementNotKeyTipScope);

    /// <summary>Gets the string InRibbonGalleryScrollDownButtonAutomationName.</summary>
    internal static string InRibbonGalleryScrollDownButtonAutomationName => Get(StringId.InRibbonGalleryScrollDownButtonAutomationName);

    /// <summary>Gets the string InRibbonGalleryScrollUpButtonAutomationName.</summary>
    internal static string InRibbonGalleryScrollUpButtonAutomationName => Get(StringId.InRibbonGalleryScrollUpButtonAutomationName);

    /// <summary>Gets the string InvalidApplicationMenuOrItemContainer.</summary>
    internal static string InvalidApplicationMenuOrItemContainer => Get(StringId.InvalidApplicationMenuOrItemContainer);

    /// <summary>Gets the string InvalidCtorParameterNoInfinityForStarSize.</summary>
    internal static string InvalidCtorParameterNoInfinityForStarSize => Get(StringId.InvalidCtorParameterNoInfinityForStarSize);

    /// <summary>Gets the string InvalidCtorParameterNoNaN.</summary>
    internal static string InvalidCtorParameterNoNaN => Get(StringId.InvalidCtorParameterNoNaN);

    /// <summary>Gets the string InvalidCtorParameterUnknownRibbonControlLengthUnitType.</summary>
    internal static string InvalidCtorParameterUnknownRibbonControlLengthUnitType => Get(StringId.InvalidCtorParameterUnknownRibbonControlLengthUnitType);

    /// <summary>Gets the string InvalidKeyTipOffset.</summary>
    internal static string InvalidKeyTipOffset => Get(StringId.InvalidKeyTipOffset);

    /// <summary>Gets the string InvalidMenuButtonOrItemContainer.</summary>
    internal static string InvalidMenuButtonOrItemContainer => Get(StringId.InvalidMenuButtonOrItemContainer);

    /// <summary>Gets the string QATKeyTipCharacters.</summary>
    internal static string QATKeyTipCharacters => Get(StringId.QATKeyTipCharacters);

    /// <summary>Gets the string ResizeParametersNotValid.</summary>
    internal static string ResizeParametersNotValid => Get(StringId.ResizeParametersNotValid);

    /// <summary>Gets the string AddGalleryToQuickAccessToolBar.</summary>
    internal static string AddGalleryToQuickAccessToolBar => Get(StringId.AddGalleryToQuickAccessToolBar);

    /// <summary>Gets the string AddToQuickAccessToolBar.</summary>
    internal static string AddToQuickAccessToolBar => Get(StringId.AddToQuickAccessToolBar);

    /// <summary>Gets the string MaximizeTheRibbon.</summary>
    internal static string MaximizeTheRibbon => Get(StringId.MaximizeTheRibbon);

    /// <summary>Gets the string MinimizeTheRibbon.</summary>
    internal static string MinimizeTheRibbon => Get(StringId.MinimizeTheRibbon);

    /// <summary>Gets the string RemoveFromQuickAccessToolBar.</summary>
    internal static string RemoveFromQuickAccessToolBar => Get(StringId.RemoveFromQuickAccessToolBar);

    /// <summary>Gets the string ShowQuickAccessToolBarAbove.</summary>
    internal static string ShowQuickAccessToolBarAbove => Get(StringId.ShowQuickAccessToolBarAbove);

    /// <summary>Gets the string ShowQuickAccessToolBarBelow.</summary>
    internal static string ShowQuickAccessToolBarBelow => Get(StringId.ShowQuickAccessToolBarBelow);

    /// <summary>Gets the string GalleryAllFilter.</summary>
    internal static string GalleryAllFilter => Get(StringId.GalleryAllFilter);

    /// <summary>Gets the string RibbonGroupsPanelInvalidRegistrationParameter.</summary>
    internal static string RibbonGroupsPanelInvalidRegistrationParameter => Get(StringId.RibbonGroupsPanelInvalidRegistrationParameter);

    /// <summary>Gets the string QuickAccessToolBarOverflowButtonToolTip.</summary>
    internal static string QuickAccessToolBarOverflowButtonToolTip => Get(StringId.QuickAccessToolBarOverflowButtonToolTip);

    /// <summary>Gets the string ExtendUnShownGlass.</summary>
    internal static string ExtendUnShownGlass => Get(StringId.ExtendUnShownGlass);

    /// <summary>Gets the string ContextualTabHeadersSourceInvalid.</summary>
    internal static string ContextualTabHeadersSourceInvalid => Get(StringId.ContextualTabHeadersSourceInvalid);

    /// <summary>Gets the string SetFocusFailed.</summary>
    internal static string SetFocusFailed => Get(StringId.SetFocusFailed);

    /// <summary>Gets the string UiaOperationCannotBePerformed.</summary>
    internal static string UiaOperationCannotBePerformed => Get(StringId.UiaOperationCannotBePerformed);

    /// <summary>Gets the string VirtualizedElement.</summary>
    internal static string VirtualizedElement => Get(StringId.VirtualizedElement);

    /// <summary>Gets the string OperationCannotBePerformed.</summary>
    internal static string OperationCannotBePerformed => Get(StringId.UiaOperationCannotBePerformed);

    /// <summary>Gets a string in the language of the UI culture of the thread, trying the parent cultures, and the neutral text when there is none.</summary>
    /// <param name="id">The string.</param>
    /// <returns>The text.</returns>
    private static string Get(StringId id)
    {
        var index = (int)id;
        for (var culture = CultureInfo.CurrentUICulture; !string.IsNullOrEmpty(culture.Name); culture = culture.Parent)
        {
            var table = GetTranslations(culture.Name);
            if (table is not null && !string.IsNullOrEmpty(table[index]))
            {
                return table[index];
            }
        }

        return Neutral[index];
    }
}
