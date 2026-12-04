// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The accessibility notifications the bridge posts, in the order a set of them is posted.</summary>
internal enum MacNotification
{
    /// <summary>No notification.</summary>
    None = 0,

    /// <summary>The title or label of an element changed.</summary>
    TitleChanged = 1,

    /// <summary>The role of an element changed, so its description is read again.</summary>
    LayoutChanged = 2,

    /// <summary>An element moved.</summary>
    Moved = 3,

    /// <summary>An element changed its size.</summary>
    Resized = 4,

    /// <summary>The value of an element changed.</summary>
    ValueChanged = 5,

    /// <summary>The caret or the selected text changed.</summary>
    SelectedTextChanged = 6,

    /// <summary>A row opened.</summary>
    RowExpanded = 7,

    /// <summary>A row closed.</summary>
    RowCollapsed = 8,

    /// <summary>The selected children of a container changed.</summary>
    SelectedChildrenChanged = 9,

    /// <summary>The focused element changed.</summary>
    FocusedUIElementChanged = 10,

    /// <summary>An element was created.</summary>
    Created = 11,

    /// <summary>An element was destroyed.</summary>
    UIElementDestroyed = 12,

    /// <summary>A message is to be spoken.</summary>
    AnnouncementRequested = 13,
}
