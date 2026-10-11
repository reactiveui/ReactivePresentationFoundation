// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Holds framework-only generations; predicates read no application getter or equality.</summary>
internal sealed class EnabledConstraintState
{
    /// <summary>Gets the request revision advanced before coercion.</summary>
    internal ulong RequestVersion { get; private set; }

    /// <summary>Gets the revision advanced only by actual storage acceptance.</summary>
    internal ulong AcceptanceVersion { get; private set; }

    /// <summary>Gets or sets the active enabled propagation transition.</summary>
    internal ulong TransitionVersion { get; set; }

    /// <summary>Gets or sets the lexically active forced coercion frame.</summary>
    internal EnabledConstraintFrame? Pending { get; set; }

    /// <summary>Runs from the existing callback-free request invalidation boundary.</summary>
    internal void Request() => RequestVersion = unchecked(RequestVersion + 1);

    /// <summary>Runs only from the actual callback-free Core storage acceptance hook.</summary>
    internal void Accept()
    {
        AcceptanceVersion = unchecked(AcceptanceVersion + 1);
        if (Pending is not { } frame || frame.ExpectedRequest != RequestVersion)
        {
            return;
        }

        frame.AcceptanceVersion = AcceptanceVersion;
    }
}
