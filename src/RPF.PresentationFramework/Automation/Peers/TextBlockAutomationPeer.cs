// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TextBlock"/> to automation clients.</summary>
public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The adaptor that exposes the text of the text block, created when it is first asked for.</summary>
    private FlowTextAdaptor? _textPattern;

    /// <summary>Initializes a new instance of the <see cref="TextBlockAutomationPeer"/> class.</summary>
    /// <param name="owner">The text block.</param>
    public TextBlockAutomationPeer(TextBlock owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Text ? _textPattern ??= new(this, new TextBlockTextSurface((TextBlock)Owner)) : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TextBlock);

    /// <summary>Gets the children: the peers of embedded elements, followed by those of the hyperlinks in the inline content.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var owner = (TextBlock)Owner;
        if (owner.HasComplexContent)
        {
            AddHyperlinkPeers(owner.Inlines, children);
        }

        return children;
    }

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((TextBlock)Owner).Text;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() =>
        ((TextBlock)Owner).TemplatedParent is null or ContentPresenter && ResolveParent() is not FrameworkElementAutomationPeer { NameIsContentText: true };

    /// <summary>Adds the peers of the hyperlinks among inline elements, looking into spans.</summary>
    /// <param name="inlines">The inline elements.</param>
    /// <param name="children">The list receiving the peers.</param>
    private static void AddHyperlinkPeers(InlineCollection inlines, List<AutomationPeer> children)
    {
        for (var index = 0; index < inlines.Count; index++)
        {
            var inline = inlines[index];
            if (inline is Hyperlink link)
            {
                if (ContentElementAutomationPeer.CreatePeerForElement(link) is { } peer)
                {
                    children.Add(peer);
                }
            }
            else if (inline is Span span)
            {
                AddHyperlinkPeers(span.Inlines, children);
            }
        }
    }
}
