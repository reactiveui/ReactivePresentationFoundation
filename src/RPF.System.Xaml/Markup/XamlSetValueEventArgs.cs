// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Supplies a XAML member and a proposed value to a set-value handler.</summary>
public class XamlSetValueEventArgs : EventArgs
{
    /// <summary>Retains the assigned XAML member.</summary>
    private readonly XamlMember _member;

    /// <summary>Retains the proposed assignment value.</summary>
    private readonly object _value;

    /// <summary>Retains whether a handler has consumed the assignment.</summary>
    private bool _handled;

    /// <summary>Initializes a new instance of the <see cref="XamlSetValueEventArgs"/> class.</summary>
    /// <param name="member">The member being assigned.</param>
    /// <param name="value">The proposed value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST2241",
        Justification = "The explicit constructor preserves assignment after base construction and the canonical constructor and accessor metadata.")]
    public XamlSetValueEventArgs(XamlMember member, object value)
    {
        _member = member;
        _value = value;
    }

    /// <summary>Gets the member being assigned.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public XamlMember Member
    {
        get => _member;
    }

    /// <summary>Gets the proposed value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public object Value
    {
        get => _value;
    }

    /// <summary>Gets or sets whether the assignment has been handled.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without CompilerGenerated attributes.")]
    public bool Handled
    {
        get => _handled;
        set => _handled = value;
    }

    /// <summary>Invokes the base handler when supported by the event data.</summary>
    public virtual void CallBase()
    {
    }
}
