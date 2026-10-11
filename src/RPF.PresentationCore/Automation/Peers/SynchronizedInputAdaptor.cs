// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/SynchronizedInputAdaptor.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Input;

namespace MS.Internal.Automation;

/// <summary>Lets an automation client find out where the next input of a type ends up, for an element, a content element or a 3-D element.</summary>
internal sealed class SynchronizedInputAdaptor : ISynchronizedInputProvider
{
    /// <summary>Stores the element the adaptor acts for.</summary>
    private readonly DependencyObject _owner;

    /// <summary>Initializes a new instance of the <see cref="SynchronizedInputAdaptor"/> class.</summary>
    /// <param name="owner">The UIElement, ContentElement or UIElement3D the adaptor belongs to.</param>
    internal SynchronizedInputAdaptor(DependencyObject owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        _owner = owner;
    }

    /// <summary>Starts waiting for the next input of a type.</summary>
    /// <param name="inputType">The input type to wait for.</param>
    /// <exception cref="ArgumentException">The input type is not valid.</exception>
    /// <exception cref="InvalidOperationException">Another element listens already.</exception>
    void ISynchronizedInputProvider.StartListening(SynchronizedInputType inputType)
    {
        if (inputType is not (SynchronizedInputType.KeyDown or SynchronizedInputType.KeyUp or SynchronizedInputType.MouseLeftButtonDown
            or SynchronizedInputType.MouseLeftButtonUp or SynchronizedInputType.MouseRightButtonDown or SynchronizedInputType.MouseRightButtonUp))
        {
            throw new ArgumentException($"'{inputType}' is not a valid System.Windows.Automation.SynchronizedInputType.");
        }

        var started = _owner switch
        {
            UIElement element => element.StartListeningSynchronizedInput(inputType),
            ContentElement content => content.StartListeningSynchronizedInput(inputType),
            _ => ((UIElement3D)_owner).StartListeningSynchronizedInput(inputType),
        };
        if (started)
        {
            return;
        }

        throw new InvalidOperationException("Recursive call to Automation Peer API is not valid.");
    }

    /// <summary>Stops waiting for input and returns input processing to normal mode.</summary>
    void ISynchronizedInputProvider.Cancel() => InputManager.CancelSynchronizedInput();
}
