// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the and condition.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class AndCondition : Condition
{
    /// <summary>Initializes a new instance of the <see cref="AndCondition"/> class.</summary>
    /// <param name="conditions">The conditions.</param>
    public AndCondition(params Condition[] conditions)
    {
    }

    /// <summary>Gets the conditions.</summary>
    /// <returns>The condition.</returns>
    public Condition[] GetConditions() => throw new NotSupportedException("AndCondition.GetConditions is not implemented by RPF yet.");
}
