// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The gesture recognizer that is written in C# and runs on every operating system, as the recognizer of the process where the Tablet PC recognizer is not installed.</summary>
internal sealed class ManagedGestureEngine : IGestureRecognizerEngine
{
    /// <summary>Initializes a new instance of the <see cref="ManagedGestureEngine"/> class.</summary>
    private ManagedGestureEngine()
    {
    }

    /// <summary>Gets the engine.</summary>
    internal static ManagedGestureEngine Instance { get; } = new();

    /// <inheritdoc />
    public IGestureRecognizerContext? CreateContext() => new ManagedGestureContext();
}
