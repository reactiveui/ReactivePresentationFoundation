// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/NotCondition.cs.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents a condition that is satisfied when another condition is not.</summary>
public class NotCondition : Condition
{
    /// <summary>Initializes a new instance of the <see cref="NotCondition"/> class.</summary>
    /// <param name="condition">The condition to negate.</param>
    public NotCondition(Condition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        Condition = condition;
    }

    /// <summary>Gets the negated condition.</summary>
    public Condition Condition { get; }

    /// <inheritdoc/>
    internal override bool Matches(AutomationElement element) => !Condition.Matches(element);
}
