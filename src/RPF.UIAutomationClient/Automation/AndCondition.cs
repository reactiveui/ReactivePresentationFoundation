// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/AndCondition.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents a combination of conditions that is satisfied when all of them are.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class AndCondition : Condition
{
    /// <summary>The smallest number of conditions.</summary>
    private const int MinimumConditions = 2;

    /// <summary>The combined conditions.</summary>
    private readonly Condition[] _conditions;

    /// <summary>Initializes a new instance of the <see cref="AndCondition"/> class.</summary>
    /// <param name="conditions">At least two conditions.</param>
    public AndCondition(params Condition[] conditions)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        if (conditions.Length < MinimumConditions)
        {
            throw new ArgumentException("An AndCondition needs at least two conditions.", nameof(conditions));
        }

        for (var index = 0; index < conditions.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(conditions[index], nameof(conditions));
        }

        _conditions = (Condition[])conditions.Clone();
    }

    /// <summary>Gets a copy of the combined conditions.</summary>
    /// <returns>The conditions.</returns>
    public Condition[] GetConditions() => (Condition[])_conditions.Clone();

    /// <inheritdoc/>
    internal override bool Matches(AutomationElement element)
    {
        for (var index = 0; index < _conditions.Length; index++)
        {
            if (!_conditions[index].Matches(element))
            {
                return false;
            }
        }

        return true;
    }
}
