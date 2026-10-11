// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Supplies a derived private-type grant for the qualified factory owner.</summary>
public sealed class XamlConstructionReentrancyParityTestsFactoryDerivedAccessCaller : XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityTestsFactoryDerivedAccessCaller"/> class.</summary>
    public XamlConstructionReentrancyParityTestsFactoryDerivedAccessCaller()
        : base(new())
    {
    }

    /// <summary>Gets a marker identifying the derived grant.</summary>
    public string Marker { get; } = "derived";
}
