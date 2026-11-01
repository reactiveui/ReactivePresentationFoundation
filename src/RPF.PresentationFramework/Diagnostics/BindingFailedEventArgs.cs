// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Describes a binding failure reported through binding diagnostics.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF BindingFailedEventArgs type name.")]
public class BindingFailedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="BindingFailedEventArgs"/> class with no failure details.</summary>
    public BindingFailedEventArgs()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BindingFailedEventArgs"/> class.</summary>
    /// <param name="eventType">The trace severity of the failure.</param>
    /// <param name="code">The failure code.</param>
    /// <param name="message">The failure message.</param>
    /// <param name="binding">The binding expression that failed.</param>
    /// <param name="parameters">The values that describe the failure.</param>
    internal BindingFailedEventArgs(TraceEventType eventType, int code, string message, Data.BindingExpressionBase binding, object[] parameters)
    {
        EventType = eventType;
        Code = code;
        Message = message;
        Binding = binding;
        Parameters = parameters;
    }

    /// <summary>Gets the trace severity of the failure.</summary>
    public TraceEventType EventType { get; }

    /// <summary>Gets the failure code.</summary>
    public int Code { get; }

    /// <summary>Gets the failure message.</summary>
    public string Message { get; }

    /// <summary>Gets the binding expression that failed.</summary>
    public Data.BindingExpressionBase Binding { get; }

    /// <summary>Gets the values that describe the failure.</summary>
    public object[] Parameters { get; }
}

#nullable restore annotations
