// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the invoke pattern.</summary>
public class InvokePattern : BasePattern
{
    /// <summary>The invoked event value.</summary>
    public static readonly AutomationEvent InvokedEvent;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Performs the invoke operation.</summary>
    public void Invoke() => throw new NotSupportedException("InvokePattern.Invoke is not implemented by RPF yet.");
}
