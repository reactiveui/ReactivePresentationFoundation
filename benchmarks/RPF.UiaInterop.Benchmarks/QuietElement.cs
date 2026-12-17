// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>A managed element that answers from fixed values and does not allocate, so that a measurement holds the cost of the crossing.</summary>
internal sealed class QuietElement : IRawElementProviderSimple
{
    /// <summary>The boxed control type that the element reports.</summary>
    private readonly object _controlType = ControlType.Edit.Id;

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => null!;

    /// <summary>Gets or sets the provider of every pattern.</summary>
    internal object? Patterns { get; set; }

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => Patterns!;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId) => propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id ? _controlType : null!;
}
