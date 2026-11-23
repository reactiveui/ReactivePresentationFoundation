// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace MS.Internal.Automation;

/// <summary>A range of the text of a control for the UI Automation text pattern.</summary>
internal sealed partial class FlowTextRangeAdaptor : ITextRangeProvider
{
    /// <summary>The adaptor of the text pattern that created the range.</summary>
    private readonly FlowTextAdaptor _adaptor;

    /// <summary>The start of the range.</summary>
    private int _start;

    /// <summary>The end of the range.</summary>
    private int _end;

    /// <summary>Initializes a new instance of the <see cref="FlowTextRangeAdaptor"/> class.</summary>
    /// <param name="adaptor">The adaptor of the text pattern.</param>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    internal FlowTextRangeAdaptor(FlowTextAdaptor adaptor, int start, int end)
    {
        _adaptor = adaptor;
        _start = start;
        _end = end;
        Normalize();
    }

    /// <inheritdoc/>
    public ITextRangeProvider Clone() => new FlowTextRangeAdaptor(_adaptor, _start, _end);

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range)
    {
        var other = Check(range);
        return other._start == _start && other._end == _end;
    }

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = Check(targetRange);
        return Get(endpoint).CompareTo(target.Get(targetEndpoint));
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrEmpty(text);
        Normalize();
        if (_start == _end)
        {
            return null!;
        }

        var comparison = ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture;
        var span = _adaptor.Surface.Text.AsSpan(_start, _end - _start);
        var index = backward ? span.LastIndexOf(text, comparison) : span.IndexOf(text, comparison);
        return index < 0 ? null! : new FlowTextRangeAdaptor(_adaptor, _start + index, _start + index + text.Length);
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement()
    {
        Normalize();
        var element = _adaptor.Surface.GetEnclosingElement(_start, _end);
        var peer = element switch
        {
            UIElement ui => UIElementAutomationPeer.CreatePeerForElement(ui),
            ContentElement content => ContentElementAutomationPeer.CreatePeerForElement(content),
            _ => null,
        };
        return peer is null ? _adaptor.GetEnclosingProvider() : peer.GetProvider();
    }

    /// <inheritdoc/>
    public string GetText(int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, -1);
        Normalize();
        var length = _end - _start;
        return _adaptor.Surface.Text.Substring(_start, maxLength >= 0 && maxLength < length ? maxLength : length);
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The control has no selection.</exception>
    public void Select()
    {
        if (!_adaptor.Surface.CanSelect)
        {
            throw new InvalidOperationException("The text provider does not support a selection.");
        }

        Normalize();
        _adaptor.Surface.Select(_start, _end);
    }

    /// <inheritdoc/>
    public void AddToSelection() => throw new InvalidOperationException("The text provider does not support more than one selection.");

    /// <inheritdoc/>
    public void RemoveFromSelection() => throw new InvalidOperationException("The text provider does not support more than one selection.");

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop)
    {
        Normalize();
        _adaptor.Surface.ScrollIntoView(_start, _end, alignToTop);
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetChildren()
    {
        Normalize();
        List<DependencyObject> elements = [];
        _adaptor.Surface.GetChildElements(_start, _end, elements);
        List<IRawElementProviderSimple> providers = [];
        foreach (var element in elements)
        {
            var peer = element is UIElement ui ? UIElementAutomationPeer.CreatePeerForElement(ui) : ContentElementAutomationPeer.CreatePeerForElement((ContentElement)element);
            if (peer is not null)
            {
                providers.Add(peer.GetProvider());
            }
        }

        return [.. providers];
    }

    /// <summary>Gets a range of this provider.</summary>
    /// <param name="range">The range given by a client.</param>
    /// <returns>The range.</returns>
    private FlowTextRangeAdaptor Check(ITextRangeProvider range)
    {
        ArgumentNullException.ThrowIfNull(range);
        return range is FlowTextRangeAdaptor other && ReferenceEquals(other._adaptor.Surface.Owner, _adaptor.Surface.Owner)
            ? other
            : throw new ArgumentException("The range belongs to another provider.", nameof(range));
    }

    /// <summary>Gets an end of the range.</summary>
    /// <param name="endpoint">The end.</param>
    /// <returns>The offset.</returns>
    private int Get(TextPatternRangeEndpoint endpoint) => endpoint == TextPatternRangeEndpoint.Start ? _start : _end;

    /// <summary>Puts the ends of the range inside the text and in order.</summary>
    private void Normalize()
    {
        var length = _adaptor.Surface.Text.Length;
        _start = Math.Clamp(_start, 0, length);
        _end = Math.Clamp(_end, _start, length);
    }
}
