// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Clears built-in target feedback without synthesizing routed input.</summary>
internal interface IDragDropTargetCleanup
{
    /// <summary>Clears feedback for a retired native hover.</summary>
    void ClearDragFeedback();
}
