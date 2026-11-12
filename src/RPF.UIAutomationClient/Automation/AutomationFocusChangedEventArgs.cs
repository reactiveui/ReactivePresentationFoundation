// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the automation focus changed event args.</summary>
public class AutomationFocusChangedEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AutomationFocusChangedEventArgs"/> class.</summary>
    /// <param name="idObject">The id object.</param>
    /// <param name="idChild">The id child.</param>
    public AutomationFocusChangedEventArgs(int idObject, int idChild)
        : base(default!)
    {
    }

    /// <summary>Gets the child id.</summary>
    public int ChildId { get; }

    /// <summary>Gets the object id.</summary>
    public int ObjectId { get; }
}
