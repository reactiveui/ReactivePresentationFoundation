// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/Condition.cs.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents a set of criteria that an automation element is tested against.</summary>
public abstract class Condition
{
    /// <summary>The condition that no element satisfies.</summary>
    public static readonly Condition FalseCondition = new BoolCondition(false);

    /// <summary>The condition that every element satisfies.</summary>
    public static readonly Condition TrueCondition = new BoolCondition(true);

    /// <summary>Initializes a new instance of the <see cref="Condition"/> class; only the conditions of this assembly derive from it.</summary>
    internal Condition()
    {
    }

    /// <summary>Tests an element against the condition.</summary>
    /// <param name="element">The element, which is read from its live provider.</param>
    /// <returns>True when the element satisfies the condition.</returns>
    internal abstract bool Matches(AutomationElement element);

    /// <summary>A condition with a fixed answer.</summary>
    private sealed class BoolCondition : Condition
    {
        /// <summary>The answer.</summary>
        private readonly bool _value;

        /// <summary>Initializes a new instance of the <see cref="BoolCondition"/> class.</summary>
        /// <param name="value">The answer.</param>
        internal BoolCondition(bool value) => _value = value;

        /// <inheritdoc/>
        internal override bool Matches(AutomationElement element) => _value;
    }
}
