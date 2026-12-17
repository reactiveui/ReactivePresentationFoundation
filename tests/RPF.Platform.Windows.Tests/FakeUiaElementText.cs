// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows.Tests;

/// <summary>A text range that reports an element as the value of one attribute.</summary>
/// <param name="name">The name that the log entries carry.</param>
/// <param name="log">The log that the calls are written to.</param>
internal sealed class FakeUiaElementText(string name, List<string> log) : FakeUiaText(name, log), ITextRangeProvider
{
    /// <summary>The attribute whose value is the element.</summary>
    public const int ElementAttribute = 6;

    /// <summary>Gets or sets the element that the attribute reports.</summary>
    internal IRawElementProviderSimple? Element { get; set; }

    /// <summary>Gets the value of an attribute: the element for <see cref="ElementAttribute"/>, otherwise the value of the base range.</summary>
    /// <param name="attribute">The attribute identifier.</param>
    /// <returns>The value.</returns>
    public new object GetAttributeValue(int attribute) => attribute == ElementAttribute ? Element! : base.GetAttributeValue(attribute);
}
