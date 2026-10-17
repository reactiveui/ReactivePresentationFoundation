// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Specifies the formats that an <c>System.Windows.Controls.InkCanvas</c> will accept from the Clipboard. </summary>
public enum InkCanvasClipboardFormat
{
    /// <summary> Indicates that the <c>System.Windows.Controls.InkCanvas</c> accepts Ink Serialized Format (ISF). </summary>
    InkSerializedFormat = 0,

    /// <summary> Indicates that the <c>System.Windows.Controls.InkCanvas</c> accepts text. </summary>
    Text = 1,

    /// <summary> Indicates that the <c>System.Windows.Controls.InkCanvas</c> accepts "Extensible Application Markup Language" (XAML) format. </summary>
    Xaml = 2,
}
