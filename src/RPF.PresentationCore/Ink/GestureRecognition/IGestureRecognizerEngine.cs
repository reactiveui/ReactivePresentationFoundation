// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Creates gesture recognition contexts. One engine serves the whole process: the Tablet PC recognizer of Windows when it is installed, otherwise the managed recognizer.</summary>
internal interface IGestureRecognizerEngine
{
    /// <summary>Creates a context that recognizes gestures, with every gesture enabled.</summary>
    /// <returns>The context, or <see langword="null"/> when the engine cannot recognize gestures.</returns>
    IGestureRecognizerContext? CreateContext();
}
