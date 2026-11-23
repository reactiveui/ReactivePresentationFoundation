// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Lets the text pattern of UI Automation go to a page.</content>
public partial class FlowDocumentReader
{
    /// <summary>Goes to a page of the document when the reader shows pages.</summary>
    /// <param name="pageNumber">The one based number of the page.</param>
    internal void GoToPageForAutomation(int pageNumber)
    {
        if (!CanGoToPage(pageNumber))
        {
            return;
        }

        PageViewer.GoToPage(pageNumber);
    }
}
