// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>The parts of the editor that UI Automation reads.</content>
public partial class RichTextBox
{
    /// <summary>Gets the scroll viewer of the template, or null when the template has none.</summary>
    internal ScrollViewer? AutomationScrollViewer => _contentHost as ScrollViewer;
}
