// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Writes visuals as the pages of one document in a page description format, such as PDF. RPF adds this type; WPF has none like it.</summary>
public interface IVisualDocumentWriter : IDisposable
{
    /// <summary>Adds a page to the document.</summary>
    /// <param name="visual">The content of the page, drawn from the top left corner of the page; null for an empty page.</param>
    /// <param name="pageSize">The size of the page in device-independent units.</param>
    void AddPage(Visual? visual, Size pageSize);

    /// <summary>Completes the document. A writer that is disposed before it is closed gives its document up.</summary>
    void Close();
}
