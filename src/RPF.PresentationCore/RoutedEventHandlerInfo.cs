// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from WPF commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

// The MIT License (MIT)
// Copyright (c) .NET Foundation and Contributors
// All rights reserved.

// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:

// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.

// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
#nullable disable annotations

namespace System.Windows;

/// <summary>Contains a handler instance and its handled-event invocation preference.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "Pinned WPF metadata declares no IEquatable interface.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1014", Justification = "Pinned WPF metadata declares a non-readonly struct without IsReadOnlyAttribute.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Pinned WPF public members do not carry IsReadOnlyAttribute.")]
public struct RoutedEventHandlerInfo
{
    /// <summary>The associated handler delegate, retained without validation.</summary>
    private readonly Delegate _handler;

    /// <summary>Whether the handler receives events already marked handled.</summary>
    private readonly bool _handledEventsToo;

    /// <summary>Initializes a new instance of the <see cref="RoutedEventHandlerInfo"/> struct.</summary>
    /// <param name="handler">The handler delegate.</param>
    /// <param name="handledEventsToo">Whether to invoke the handler for handled events.</param>
    internal RoutedEventHandlerInfo(Delegate handler, bool handledEventsToo)
    {
        _handler = handler;
        _handledEventsToo = handledEventsToo;
    }

    /// <summary>Gets the associated handler.</summary>
    public Delegate Handler => _handler;

    /// <summary>Gets a value indicating whether the handler is invoked for handled events.</summary>
    public bool InvokeHandledEventsToo => _handledEventsToo;

    /// <summary>Compares two handler information values for equality.</summary>
    /// <param name="handlerInfo1">The first value.</param>
    /// <param name="handlerInfo2">The second value.</param>
    /// <returns>Whether the values are equal.</returns>
    public static bool operator ==(RoutedEventHandlerInfo handlerInfo1, RoutedEventHandlerInfo handlerInfo2)
    {
        return handlerInfo1.Equals(handlerInfo2);
    }

    /// <summary>Compares two handler information values for inequality.</summary>
    /// <param name="handlerInfo1">The first value.</param>
    /// <param name="handlerInfo2">The second value.</param>
    /// <returns>Whether the values differ.</returns>
    public static bool operator !=(RoutedEventHandlerInfo handlerInfo1, RoutedEventHandlerInfo handlerInfo2)
    {
        return !handlerInfo1.Equals(handlerInfo2);
    }

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is RoutedEventHandlerInfo handlerInfo && Equals(handlerInfo);

    /// <summary>Determines whether handler information is equal to this value.</summary>
    /// <param name="handlerInfo">The handler information to compare.</param>
    /// <returns>Whether the handler and invocation preference are equal.</returns>
    public bool Equals(RoutedEventHandlerInfo handlerInfo)
    {
        return _handler == handlerInfo._handler && _handledEventsToo == handlerInfo._handledEventsToo;
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1181", Justification = "Pinned WPF metadata declares this override and its genuine implementation returns base.GetHashCode().")]
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    /// <summary>Invokes the handler according to its invocation preference.</summary>
    /// <param name="target">The event sender.</param>
    /// <param name="routedEventArgs">The routed event data.</param>
    internal void InvokeHandler(object target, RoutedEventArgs routedEventArgs)
    {
        if (routedEventArgs.Handled && !_handledEventsToo)
        {
            return;
        }

        if (_handler is RoutedEventHandler routedHandler)
        {
            routedHandler(target, routedEventArgs);
        }
        else
        {
            routedEventArgs.InvokeHandler(_handler, target);
        }
    }
}
