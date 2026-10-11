// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Reports that the active position within a text control changed.</summary>
public sealed class ActiveTextPositionChangedEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ActiveTextPositionChangedEventArgs"/> class.</summary>
    /// <param name="textRange">The text range where the position change occurred.</param>
    public ActiveTextPositionChangedEventArgs(ITextRangeProvider textRange)
        : base(AutomationElementIdentifiers.ActiveTextPositionChangedEvent) => TextRange = textRange;

    /// <summary>Gets the text range where the position change occurred.</summary>
    public ITextRangeProvider TextRange { get; }
}
