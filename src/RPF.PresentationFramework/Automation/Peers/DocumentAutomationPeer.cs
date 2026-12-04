// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using System.Windows.Documents;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a document content element to automation clients.</summary>
public class DocumentAutomationPeer : ContentTextAutomationPeer
{
    /// <summary>The share of the width and of the height of the bounds at which the clickable point lies.</summary>
    private const double ClickableFraction = 0.1;

    /// <summary>The adaptor that exposes the text of the document, created when it is first asked for.</summary>
    private FixedTextAdaptor? _textPattern;

    /// <summary>The adaptor that exposes the text of a flow document, created when it is first asked for.</summary>
    private FlowTextAdaptor? _flowPattern;

    /// <summary>Initializes a new instance of the <see cref="DocumentAutomationPeer"/> class.</summary>
    /// <param name="owner">The document content element.</param>
    public DocumentAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface != PatternInterface.Text)
        {
            return base.GetPattern(patternInterface);
        }

        if (Owner is FlowDocument document)
        {
            return _flowPattern ??= new(this, new DocumentTextSurface(document, this));
        }

        if (_textPattern is null && Owner is IServiceProvider provider && provider.GetService(typeof(FixedTextContainer)) is FixedTextContainer container)
        {
            _textPattern = new(this, container);
        }

        return _textPattern;
    }

    /// <summary>Gets the provider of the element that holds the text of the document: the viewer when the document is shown in one.</summary>
    /// <returns>The provider.</returns>
    internal IRawElementProviderSimple? GetEnclosingProvider() => ProviderFromPeer(EventsSource ?? this);

    /// <summary>Tells the peer that it is no longer the document peer of a viewer.</summary>
    internal void OnDisconnected()
    {
        _textPattern = null;
        _flowPattern = null;
    }

    /// <summary>Gets the bounds of the element that shows the document, since the document has no bounds of its own.</summary>
    /// <returns>The bounds, or the empty rectangle when no element shows the document.</returns>
    protected override Rect GetBoundingRectangleCore() => GetScopePeer()?.GetBoundingRectangle() ?? Rect.Empty;

    /// <summary>Gets a point near the top left corner of the bounds of the document, where its first text lies.</summary>
    /// <returns>The point, or a point of NaN when the document has no bounds.</returns>
    protected override Point GetClickablePointCore()
    {
        var bounds = GetBoundingRectangleCore();
        return bounds.IsEmpty ? new(double.NaN, double.NaN) : new(bounds.Left + (bounds.Width * ClickableFraction), bounds.Top + (bounds.Height * ClickableFraction));
    }

    /// <summary>Tells whether the document is off screen, which the automation property can force and which otherwise follows the bounds.</summary>
    /// <returns>Whether the document is off screen.</returns>
    protected override bool IsOffscreenCore() => AutomationProperties.GetIsOffscreenBehavior(Owner) switch
    {
        IsOffscreenBehavior.Onscreen => false,
        IsOffscreenBehavior.Offscreen => true,
        _ => GetBoundingRectangleCore().IsEmpty,
    };

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => null!;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "Document";

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <summary>Gets the peer of the element that shows the document: the rich text box that hosts it, or the viewer that owns the peer.</summary>
    /// <returns>The peer, or null when no element shows the document.</returns>
    private AutomationPeer? GetScopePeer() => Owner is FlowDocument { FormattingOwner: RichTextBox host }
        ? UIElementAutomationPeer.CreatePeerForElement(host)
        : EventsSource ?? GetParent();
}
