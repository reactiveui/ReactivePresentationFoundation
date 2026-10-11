// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Names viewing modes for the <c>System.Windows.Controls.FlowDocumentReader</c> control.</summary>
public enum FlowDocumentReaderViewingMode
{
    /// <summary>Indicates that the <c>System.Windows.Controls.FlowDocumentReader</c> should show content one page at a time.</summary>
    Page = 0,

    /// <summary>Indicates that the <c>System.Windows.Controls.FlowDocumentReader</c> should show content two pages at a time, similar to an open book.</summary>
    TwoPage = 1,

    /// <summary>Indicates that the <c>System.Windows.Controls.FlowDocumentReader</c> should show content in continuous scrolling mode.</summary>
    Scroll = 2,
}
