// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Tracks factory entry for one qualified-factory invocation.</summary>
public sealed class XamlConstructionReentrancyParityTestsFactoryDerivedAccessState
{
    /// <summary>Gets or sets the factory body entry count.</summary>
    public int Calls { get; set; }
}
