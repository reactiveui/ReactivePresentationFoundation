// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the not condition.</summary>
public class NotCondition : Condition
{
    /// <summary>Initializes a new instance of the <see cref="NotCondition"/> class.</summary>
    /// <param name="condition">The condition.</param>
    public NotCondition(Condition condition)
    {
        Condition = condition;
    }

    /// <summary>Gets the condition.</summary>
    public Condition Condition { get; }
}
