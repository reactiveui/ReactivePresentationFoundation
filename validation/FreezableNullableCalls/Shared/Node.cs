// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace FreezableDeclaredFixture;

/// <summary>Represents a custom WPF Freezable with CLR fields and an owned child.</summary>
public sealed class Node : Freezable
{
    /// <summary>Stores a guarded CLR field.</summary>
    private int _number;

    /// <summary>Stores a guarded CLR child field.</summary>
    private Node? _child;

    /// <summary>Gets or sets the guarded CLR number.</summary>
    public int Number
    {
        get
        {
            ReadPreamble();
            return _number;
        }

        set
        {
            WritePreamble();
            _number = value;
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the guarded owned CLR child.</summary>
    public Node? Child
    {
        get
        {
            ReadPreamble();
            return _child;
        }

        set
        {
            WritePreamble();
            OnFreezablePropertyChanged(oldValue: _child, newValue: value);
            _child = value;
            WritePostscript();
        }
    }

    /// <summary>Forwards a nullable event subscription as permitted by WPF.</summary>
    /// <param name="handler">The optional event handler.</param>
    public void ChangeSubscription(EventHandler? handler)
    {
        Changed += handler;
        Changed -= handler;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Node();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable? sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyFields(sourceFreezable, static child => child.Clone());
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable? sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyFields(sourceFreezable, static child => child.CloneCurrentValue());
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable? sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyFields(sourceFreezable, static child => child.GetAsFrozen());
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable? sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyFields(sourceFreezable, static child => child.GetCurrentValueAsFrozen());
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => base.FreezeCore(isChecking) && Freeze(freezable: _child, isChecking: isChecking);

    /// <summary>Copies the actual custom fields after the base copy hook.</summary>
    /// <param name="source">The source instance accepted by the base copy hook.</param>
    /// <param name="copy">The selected child copy operation.</param>
    private void CopyFields(Freezable? source, Func<Node, Freezable> copy)
    {
        if (source is not Node node)
        {
            return;
        }

        _number = node._number;
        Child = node._child is { } child ? (Node)copy(child) : null;
    }
}
