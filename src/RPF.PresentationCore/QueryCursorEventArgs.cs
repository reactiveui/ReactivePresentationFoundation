// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a request for the cursor to show over an element.</summary>
public class QueryCursorEventArgs : MouseEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="QueryCursorEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that requested the cursor.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    public QueryCursorEventArgs(MouseDevice mouse, int timestamp)
        : base(mouse, timestamp)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="QueryCursorEventArgs"/> class.</summary>
    /// <param name="mouse">The mouse that requested the cursor.</param>
    /// <param name="timestamp">The platform input timestamp.</param>
    /// <param name="stylusDevice">The stylus that requested the cursor, when the request came from a stylus.</param>
    public QueryCursorEventArgs(MouseDevice mouse, int timestamp, StylusDevice stylusDevice)
        : base(mouse, timestamp, stylusDevice)
    {
    }

    /// <summary>Gets or sets the cursor to show, which applies when the event is handled.</summary>
    public Cursor Cursor { get; set; }

    /// <summary>Invokes a <see cref="QueryCursorEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="QueryCursorEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (QueryCursorEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a request for the cursor.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The cursor query event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF QueryCursorEventHandler delegate name.")]
public delegate void QueryCursorEventHandler(object sender, QueryCursorEventArgs e);

#nullable restore annotations
