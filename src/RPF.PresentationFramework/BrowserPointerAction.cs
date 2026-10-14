// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Identifies a pointer transition.</summary>
public enum BrowserPointerAction
{
    /// <summary>A pointer press.</summary>
    Pressed,
    /// <summary>Pointer motion.</summary>
    Moved,
    /// <summary>A pointer release.</summary>
    Released,
    /// <summary>The pointer left the view.</summary>
    Leave,
    /// <summary>The active pointer gesture was canceled without activation.</summary>
    Canceled,
}
