// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ListView"/> to automation clients.</summary>
public class ListViewAutomationPeer : ListBoxAutomationPeer
{
    /// <summary>Stores the peer contributed by the current view.</summary>
    private IViewAutomationPeer? _viewAutomationPeer;

    /// <summary>Stores whether cached item peers must be discarded before the next child read.</summary>
    private bool _refreshItemPeers;

    /// <summary>Initializes a new instance of the <see cref="ListViewAutomationPeer"/> class.</summary>
    /// <param name="owner">The list view.</param>
    public ListViewAutomationPeer(ListView owner)
        : base(owner)
    {
    }

    /// <summary>Gets or sets the peer contributed by the current view.</summary>
    protected internal IViewAutomationPeer? ViewAutomationPeer
    {
        get => _viewAutomationPeer;
        set
        {
            if (!ReferenceEquals(_viewAutomationPeer, value))
            {
                _refreshItemPeers = true;
            }

            _viewAutomationPeer = value;
        }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        _viewAutomationPeer?.GetPattern(patternInterface) ?? base.GetPattern(patternInterface);

    /// <summary>Gets the provider that represents a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The provider.</returns>
    internal Provider.IRawElementProviderSimple? Wrap(AutomationPeer peer) => ProviderFromPeer(peer);

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) =>
        _viewAutomationPeer is null ? base.CreateItemAutomationPeer(item) : _viewAutomationPeer.CreateItemAutomationPeer(item);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        _viewAutomationPeer?.GetAutomationControlType() ?? base.GetAutomationControlTypeCore();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ListView);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (_refreshItemPeers)
        {
            _refreshItemPeers = false;
            ItemPeers.Clear();
        }

        var children = base.GetChildrenCore();
        return _viewAutomationPeer is null ? children : _viewAutomationPeer.GetChildren(children);
    }
}
