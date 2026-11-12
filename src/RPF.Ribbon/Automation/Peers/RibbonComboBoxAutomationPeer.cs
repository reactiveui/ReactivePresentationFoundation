// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon combo box automation peer.</summary>
public class RibbonComboBoxAutomationPeer : RibbonMenuButtonAutomationPeer, IValueProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonComboBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonComboBoxAutomationPeer(RibbonComboBox owner)
        : base(owner)
    {
    }

    /// <summary>Gets a value indicating whether is read only applies.</summary>
    public bool IsReadOnly { get; }

    /// <summary>Gets the value.</summary>
    public string Value { get; }

    /// <summary>Sets the value.</summary>
    /// <param name="value">The value.</param>
    public void SetValue(string value) => throw new NotSupportedException("RibbonComboBoxAutomationPeer.SetValue is not implemented by RPF yet.");
}
