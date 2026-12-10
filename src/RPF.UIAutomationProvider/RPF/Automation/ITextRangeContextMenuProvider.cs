// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.UiaCore;

/// <summary>Lets a text range show the context menu at its position, as <c>ITextRangeProvider2::ShowContextMenu</c> of Windows UI Automation does.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart. A text range that does not implement it reports that the operation is not supported.</remarks>
public interface ITextRangeContextMenuProvider
{
    /// <summary>Shows the context menu for the range.</summary>
    void ShowContextMenu();
}
