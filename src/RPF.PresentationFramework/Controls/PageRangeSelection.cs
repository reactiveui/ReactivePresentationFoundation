// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Specifies whether all the pages or only a limited range will be processed by an operation, usually printing. </summary>
public enum PageRangeSelection
{
    /// <summary> All pages. </summary>
    AllPages = 0,

    /// <summary> A user-specified range of pages. </summary>
    UserPages = 1,

    /// <summary> The current page. </summary>
    CurrentPage = 2,

    /// <summary> The selected pages. </summary>
    SelectedPages = 3,
}
