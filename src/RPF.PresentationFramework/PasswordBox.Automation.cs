// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>The selection and the length of the password as the text pattern of UI Automation reads them, without the characters.</content>
public sealed partial class PasswordBox
{
    /// <summary>Gets the number of characters of the password.</summary>
    internal int AutomationLength => _password.Length;

    /// <summary>Gets the scroll viewer of the template that shows the mask, or null when the template has none.</summary>
    internal ScrollViewer? AutomationScrollViewer
    {
        get
        {
            for (var visual = _view?.ParentVisual; visual is not null; visual = visual.ParentVisual)
            {
                if (visual is ScrollViewer viewer)
                {
                    return viewer;
                }
            }

            return null;
        }
    }

    /// <summary>Gets the selection.</summary>
    /// <param name="start">Receives the first selected offset.</param>
    /// <param name="end">Receives the offset after the last selected character.</param>
    internal void GetAutomationSelection(out int start, out int end)
    {
        start = SelectionStart;
        end = start + SelectionLength;
    }

    /// <summary>Selects a range of the password.</summary>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the last character.</param>
    internal void SelectForAutomation(int start, int end)
    {
        _anchor = _password.Boundary(Math.Clamp(start, 0, _password.Length), false);
        MoveCaret(_password.Boundary(Math.Clamp(end, 0, _password.Length), true), true);
    }
}
