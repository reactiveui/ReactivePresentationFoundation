// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Automation.Peers;

namespace RPF.Accessibility;

/// <summary>
/// Describes one AT-SPI action: which pattern provides it, when it is offered and what running it does. Every part of the bridge that deals
/// in actions reads this one description, so adding an action is adding a row to <see cref="AccessibleActionTable"/>.
/// </summary>
[DebuggerDisplay("AccessibleActionDescriptor: {Name}")]
internal sealed class AccessibleActionDescriptor
{
    /// <summary>Initializes a new instance of the <see cref="AccessibleActionDescriptor"/> class.</summary>
    /// <param name="flag">The bit that stands for the action in a node's action set.</param>
    /// <param name="name">The name screen readers speak.</param>
    /// <param name="pattern">The pattern that provides the action.</param>
    /// <param name="select">Picks the provider out of a peer's patterns.</param>
    /// <param name="isOffered">Tells whether the provider offers the action right now.</param>
    /// <param name="run">Runs the action on the provider.</param>
    internal AccessibleActionDescriptor(AccessibleActions flag, string name, PatternInterface pattern, PatternSelector select, Func<object, bool> isOffered, Action<object> run)
    {
        Flag = flag;
        Name = name;
        Pattern = pattern;
        Select = select;
        IsOffered = isOffered;
        Run = run;
    }

    /// <summary>Gets the bit that stands for the action in a node's action set.</summary>
    internal AccessibleActions Flag { get; }

    /// <summary>Gets the name screen readers speak.</summary>
    internal string Name { get; }

    /// <summary>Gets the pattern that provides the action.</summary>
    internal PatternInterface Pattern { get; }

    /// <summary>Gets the function that picks the provider out of a peer's patterns.</summary>
    internal PatternSelector Select { get; }

    /// <summary>Gets the function that tells whether the provider offers the action right now.</summary>
    internal Func<object, bool> IsOffered { get; }

    /// <summary>Gets the function that runs the action on the provider.</summary>
    internal Action<object> Run { get; }
}
