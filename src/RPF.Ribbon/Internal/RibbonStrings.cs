// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Resources/Strings.resx.
namespace System.Windows.Controls.Ribbon;

/// <summary>The texts of the Ribbon assembly. WPF reads them from its resources; RPF carries the neutral ones.</summary>
internal static class RibbonStrings
{
    /// <summary>The text of the command that adds a control to the quick access toolbar.</summary>
    internal const string AddToQuickAccessToolBar = "_Add to Quick Access Toolbar";

    /// <summary>The text of the command that adds a gallery to the quick access toolbar.</summary>
    internal const string AddGalleryToQuickAccessToolBar = "_Add gallery to Quick Access Toolbar";

    /// <summary>The message for a container template whose root cannot be the container of a ribbon menu.</summary>
    internal const string InvalidMenuButtonOrItemContainer =
        "'{0}' can only host a RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery or RibbonSeparator. '{1}' is an invalid container.";

    /// <summary>The message for a container template whose root cannot be the container of an application menu.</summary>
    internal const string InvalidApplicationMenuOrItemContainer =
        "'{0}' can only host a RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery or RibbonSeparator. '{1}' is an invalid container.";

    /// <summary>The message for a star layout provider that does not describe its columns.</summary>
    internal const string RibbonGroupsPanelInvalidRegistrationParameter =
        "RibbonGroupsPanel RegisterStarLayoutProvider and UnregisterStarLayoutProvider accepts only IProvideStarLayoutInfo instances.";

    /// <summary>The text of the command that removes a control from the quick access toolbar.</summary>
    internal const string RemoveFromQuickAccessToolBar = "_Remove from Quick Access Toolbar";

    /// <summary>The text of the command that minimizes the ribbon.</summary>
    internal const string MinimizeTheRibbon = "Mi_nimize the Ribbon";

    /// <summary>The text of the command that maximizes the ribbon.</summary>
    internal const string MaximizeTheRibbon = "Ma_ximize the Ribbon";

    /// <summary>The text of the command that shows the quick access toolbar above the ribbon.</summary>
    internal const string ShowQuickAccessToolBarAbove = "_Show Quick Access Toolbar above the Ribbon";

    /// <summary>The text of the command that shows the quick access toolbar below the ribbon.</summary>
    internal const string ShowQuickAccessToolBarBelow = "_Show Quick Access Toolbar below the Ribbon";

    /// <summary>The message for a key tip offset that is no finite number.</summary>
    internal const string InvalidKeyTipOffset = "Offset cannot be infinity or NaN.";

    /// <summary>The message for a key tip scope that is no scope.</summary>
    internal const string ElementNotKeyTipScope = "Element is not a valid KeyTip scope.";

    /// <summary>The text of the filter that shows all the categories of a gallery.</summary>
    internal const string GalleryAllFilter = "All";

    /// <summary>The title of the tooltip of the button that opens the overflow of the quick access toolbar.</summary>
    internal const string QuickAccessToolBarOverflowButtonToolTip = "More controls";

    /// <summary>The message for an automation operation the control cannot perform in its state.</summary>
    internal const string OperationCannotBePerformed = "Cannot perform operation.";

    /// <summary>The message for an automation operation that is not allowed.</summary>
    internal const string UiaOperationCannotBePerformed = "Cannot perform operation.";

    /// <summary>The message for an automation request to give the focus to an element that cannot receive it.</summary>
    internal const string SetFocusFailed = "The target element cannot receive focus.";

    /// <summary>The characters that follow the digits in generated key tips.</summary>
    internal const string QATKeyTipCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>The message for a ribbon that has contextual tab groups and a source of them.</summary>
    internal const string ContextualTabHeadersSourceInvalid = "Cannot set both ContextualTabGroupHeadersSource and ContextualTabGroupHeaders.";
}
