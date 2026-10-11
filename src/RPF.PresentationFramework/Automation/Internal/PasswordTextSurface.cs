// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a <see cref="PasswordBox"/> for the UI Automation text pattern: only the password character, once for each character of the password.</summary>
/// <param name="box">The password box.</param>
internal sealed class PasswordTextSurface(PasswordBox box) : IFlowTextSurface
{
    /// <summary>The password box.</summary>
    private readonly PasswordBox _box = box;

    /// <inheritdoc/>
    public UIElement? RenderScope => _box;

    /// <inheritdoc/>
    public DependencyObject Owner => _box;

    /// <inheritdoc/>
    public string Text => new(_box.PasswordChar, _box.AutomationLength);

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public bool CanSelect => true;

    /// <inheritdoc/>
    public void GetSelection(out int start, out int end) => _box.GetAutomationSelection(out start, out end);

    /// <inheritdoc/>
    public void Select(int start, int end) => _box.SelectForAutomation(start, end);

    /// <inheritdoc/>
    public Rect GetSpanRect(int start, int end) => _box.GetAutomationSpanRect(start, end);

    /// <inheritdoc/>
    public bool TryGetLine(int offset, out int start, out int end)
    {
        start = 0;
        end = _box.AutomationLength;
        return true;
    }

    /// <inheritdoc/>
    public int GetOffset(TextPointer pointer) => -1;

    /// <inheritdoc/>
    public IDisposable? ObserveTextChanges(Action changed) => null;

    /// <inheritdoc/>
    public int GetOffsetFromPoint(Point point) => _box.GetAutomationOffsetFromPoint(point);

    /// <inheritdoc/>
    public bool TryGetVisibleRange(out int start, out int end) => _box.TryGetAutomationVisibleRange(out start, out end);

    /// <inheritdoc/>
    public Rect GetVisibleArea() => _box.AutomationMaskArea;

    /// <inheritdoc/>
    public void ScrollIntoView(int start, int end, bool alignToTop) => _box.ScrollIntoViewForAutomation(start, end, alignToTop);

    /// <inheritdoc/>
    public void GetRuns(int start, int end, List<FlowTextRun> runs) => runs.Add(new(0, _box.AutomationLength, _box));

    /// <inheritdoc/>
    public bool TryGetElementRange(DependencyObject element, out int start, out int end)
    {
        start = 0;
        end = 0;
        return false;
    }

    /// <inheritdoc/>
    public DependencyObject? GetEnclosingElement(int start, int end) => null;

    /// <inheritdoc/>
    public void GetChildElements(int start, int end, List<DependencyObject> elements)
    {
    }
}
