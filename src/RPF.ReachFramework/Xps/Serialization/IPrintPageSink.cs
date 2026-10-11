// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Takes the pages of a print job that is not written as XPS. A serialization manager created for a sink lays its documents out page
/// by page and hands each page over, the way WPF prints to a printer that takes no XPS.
/// </summary>
internal interface IPrintPageSink
{
    /// <summary>Adds a page to the job.</summary>
    /// <param name="visual">The content of the page, which is drawn from the top left corner of the page; null for an empty page.</param>
    /// <param name="size">The size of the page in device-independent units.</param>
    void AddPage(Visual visual, Size size);
}
