// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Input;

/// <summary>Identifies the input-method setting reported by a state-change notification.</summary>
internal enum InputMethodStateType
{
    /// <summary>No recognized setting.</summary>
    Invalid,

    /// <summary>The input method editor open or closed state.</summary>
    ImeState,

    /// <summary>The microphone state.</summary>
    MicrophoneState,

    /// <summary>The handwriting state.</summary>
    HandwritingState,

    /// <summary>The speech mode.</summary>
    SpeechMode,

    /// <summary>The input method editor conversion mode.</summary>
    ImeConversionModeValues,

    /// <summary>The input method editor sentence mode.</summary>
    ImeSentenceModeValues,
}
