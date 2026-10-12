// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines setters applied while a trigger is active.</summary>
public class TriggerBase
{
    /// <summary>Gets the setters applied when the conditions match.</summary>
    public Collection<Setter> Setters { get; } = new StyleMutationCollection<Setter>();
}
