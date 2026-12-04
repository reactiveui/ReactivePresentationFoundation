// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides inherited drag-and-drop configuration for framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Initializes inherited drag-and-drop and stylus metadata and tool tip class handlers.</summary>
    static FrameworkContentElement()
    {
        AllowDropProperty.OverrideMetadata(
            typeof(FrameworkContentElement),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));
        MS.Internal.Text.NumberSubstitutionMetadata.Register(typeof(FrameworkContentElement), NumberCultureSource.Text);
        StylusPropertyInheritance.AddOwner(typeof(FrameworkContentElement));
        CursorQuery.Register(typeof(FrameworkContentElement));
        KeyboardNavigation.RegisterClassHandlers(typeof(FrameworkContentElement));
        EventManager.RegisterClassHandler(typeof(FrameworkContentElement), ToolTipOpeningEvent, new ToolTipEventHandler(static (sender, e) => ((FrameworkContentElement)sender).OnToolTipOpening(e)));
        EventManager.RegisterClassHandler(typeof(FrameworkContentElement), ToolTipClosingEvent, new ToolTipEventHandler(static (sender, e) => ((FrameworkContentElement)sender).OnToolTipClosing(e)));
    }
}
