// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace OperationsDashboard.App;

/// <summary>Negotiates a plain text transfer for the dashboard drag and drop workspace.</summary>
internal static class DragDropWorkspace
{
    /// <summary>The initial transferable work order.</summary>
    internal const string InitialText = "Inspect cooling pump · priority normal";

    /// <summary>Chooses a supported copy or move effect for plain text.</summary>
    /// <param name="hasText">Whether the payload supplies nonempty text.</param>
    /// <param name="allowed">The effects the source permits.</param>
    /// <param name="copyRequested">Whether Ctrl requests a copy.</param>
    /// <returns>The supported transfer effect, or none.</returns>
    internal static DragDropEffects ChooseEffect(bool hasText, DragDropEffects allowed, bool copyRequested)
    {
        if (!hasText)
        {
            return DragDropEffects.None;
        }

        var preferred = copyRequested ? DragDropEffects.Copy : DragDropEffects.Move;
        if ((allowed & preferred) != 0)
        {
            return preferred;
        }

        var fallback = copyRequested ? DragDropEffects.Move : DragDropEffects.Copy;
        return (allowed & fallback) != 0 ? fallback : DragDropEffects.None;
    }
}
