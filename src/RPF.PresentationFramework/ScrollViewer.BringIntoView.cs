// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
namespace System.Windows.Controls;

/// <content>Scrolls a descendant that asks to be brought into view.</content>
public partial class ScrollViewer
{
    /// <summary>Handles a request of a descendant to be brought into view by queuing a make visible command.</summary>
    /// <param name="sender">The scroll viewer.</param>
    /// <param name="e">The request.</param>
    private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer || e.TargetObject is not Visual child)
        {
            return;
        }

        // A request of the viewer itself, which it raises for the part it revealed, goes to the elements around it.
        if (ReferenceEquals(child, scrollViewer) || !child.IsDescendantOf(scrollViewer))
        {
            return;
        }

        e.Handled = true;
        scrollViewer.MakeVisible(child, e.TargetRect);
    }
}
