// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/AutomationFocusChangedEventArgs.cs.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Provides the data of a focus changed event.</summary>
public class AutomationFocusChangedEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AutomationFocusChangedEventArgs"/> class.</summary>
    /// <param name="idObject">The object identifier.</param>
    /// <param name="idChild">The child identifier.</param>
    public AutomationFocusChangedEventArgs(int idObject, int idChild)
        : base(AutomationElementIdentifiers.AutomationFocusChangedEvent)
    {
        ObjectId = idObject;
        ChildId = idChild;
    }

    /// <summary>Gets the child identifier.</summary>
    public int ChildId { get; }

    /// <summary>Gets the object identifier.</summary>
    public int ObjectId { get; }
}
