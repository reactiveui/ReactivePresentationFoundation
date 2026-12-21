// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using BenchmarkDotNet.Attributes;

namespace RPF.AutomationIdentifier.Benchmarks;

/// <summary>Exercises automation identifiers through the public lookup paths after registration.</summary>
public class IdentifierBenchmarks
{
    /// <summary>Looks up a control and four identifiers used by automation clients.</summary>
    /// <returns>The sum of their identifiers.</returns>
    [Benchmark]
    public int Registered() =>
        ControlType.LookupById(ControlType.Button.Id).Id +
        AutomationEvent.LookupById(AutomationElementIdentifiers.AutomationFocusChangedEvent.Id).Id +
        AutomationPattern.LookupById(InvokePatternIdentifiers.Pattern.Id).Id +
        AutomationProperty.LookupById(AutomationElementIdentifiers.NameProperty.Id).Id +
        AutomationTextAttribute.LookupById(TextPatternIdentifiers.FontNameAttribute.Id).Id;

    /// <summary>Exercises an unknown identifier after built-in initialization.</summary>
    /// <returns>Zero for the absent control.</returns>
    [Benchmark]
    public int Unregistered() => ControlType.LookupById(0)?.Id ?? 0;
}
