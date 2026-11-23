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

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => null!;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "Document";

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;
}
