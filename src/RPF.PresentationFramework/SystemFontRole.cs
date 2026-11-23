// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Names a font of the desktop that <see cref="ISystemMetricsSource"/> can supply: the fonts that <c>SystemFonts</c> exposes.</summary>
public enum SystemFontRole
{
    /// <summary>The font of the caption of a window.</summary>
    Caption,

    /// <summary>The font of the caption of a tool window.</summary>
    SmallCaption,

    /// <summary>The font of menus.</summary>
    Menu,

    /// <summary>The font of message boxes and the default font of controls.</summary>
    Message,

    /// <summary>The font of status bars and tooltips.</summary>
    Status,

    /// <summary>The font of the titles of icons.</summary>
    Icon,
}
