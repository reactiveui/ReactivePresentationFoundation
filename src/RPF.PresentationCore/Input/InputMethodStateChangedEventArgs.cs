// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes which input-method setting changed.</summary>
public class InputMethodStateChangedEventArgs : EventArgs
{
    /// <summary>Stores the changed setting.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserve the genuine WPF mutable private field metadata.")]
    private InputMethodStateType _statetype;

    /// <summary>Initializes a new instance of the <see cref="InputMethodStateChangedEventArgs"/> class.</summary>
    /// <param name="statetype">The changed setting.</param>
    internal InputMethodStateChangedEventArgs(InputMethodStateType statetype)
    {
        _statetype = statetype;
    }

    /// <summary>Gets a value indicating whether the input method editor state changed.</summary>
    public bool IsImeStateChanged => _statetype == InputMethodStateType.ImeState;

    /// <summary>Gets a value indicating whether the microphone state changed.</summary>
    public bool IsMicrophoneStateChanged => _statetype == InputMethodStateType.MicrophoneState;

    /// <summary>Gets a value indicating whether the handwriting state changed.</summary>
    public bool IsHandwritingStateChanged => _statetype == InputMethodStateType.HandwritingState;

    /// <summary>Gets a value indicating whether the speech mode changed.</summary>
    public bool IsSpeechModeChanged => _statetype == InputMethodStateType.SpeechMode;

    /// <summary>Gets a value indicating whether the input method editor conversion mode changed.</summary>
    public bool IsImeConversionModeChanged => _statetype == InputMethodStateType.ImeConversionModeValues;

    /// <summary>Gets a value indicating whether the input method editor sentence mode changed.</summary>
    public bool IsImeSentenceModeChanged => _statetype == InputMethodStateType.ImeSentenceModeValues;
}

#nullable restore annotations
