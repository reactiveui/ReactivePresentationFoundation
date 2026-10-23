// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the selection behavior shared by selector peers.</summary>
public abstract class SelectorAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    /// <summary>Initializes a new instance of the <see cref="SelectorAutomationPeer"/> class.</summary>
    /// <param name="owner">The selector.</param>
    protected SelectorAutomationPeer(Selector owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public virtual bool CanSelectMultiple => false;

    /// <inheritdoc/>
    public virtual bool IsSelectionRequired => false;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection()
    {
        var selected = new List<IRawElementProviderSimple>();
        var children = GetChildren();
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is ISelectionItemProvider { IsSelected: true } && ProviderFromPeer(children[index]) is { } provider)
            {
                selected.Add(provider);
            }
        }

        return [.. selected];
    }

    /// <summary>Gets the class name, which each concrete selector peer supplies.</summary>
    /// <returns>The class name.</returns>
    protected abstract override string GetClassNameCore();
}
