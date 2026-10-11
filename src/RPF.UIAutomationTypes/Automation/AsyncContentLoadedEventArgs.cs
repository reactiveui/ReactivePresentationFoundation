// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Reports the progress of asynchronously loaded content to automation clients.</summary>
public sealed class AsyncContentLoadedEventArgs : AutomationEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AsyncContentLoadedEventArgs"/> class.</summary>
    /// <param name="asyncContentState">The loading state.</param>
    /// <param name="percentComplete">The percentage of the content that has loaded.</param>
    public AsyncContentLoadedEventArgs(AsyncContentLoadedState asyncContentState, double percentComplete)
        : base(AutomationElementIdentifiers.AsyncContentLoadedEvent)
    {
        AsyncContentLoadedState = asyncContentState;
        PercentComplete = percentComplete;
    }

    /// <summary>Gets the loading state of the content.</summary>
    public AsyncContentLoadedState AsyncContentLoadedState { get; }

    /// <summary>Gets the percentage of the content that has loaded.</summary>
    public double PercentComplete { get; }
}
