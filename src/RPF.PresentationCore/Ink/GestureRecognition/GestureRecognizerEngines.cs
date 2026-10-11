// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Selects the gesture recognizer engine of the process once: the Tablet PC recognizer on a Windows system that has it, the managed recognizer everywhere else.</summary>
internal static class GestureRecognizerEngines
{
    /// <summary>The engine that is selected for the process.</summary>
    private static readonly IGestureRecognizerEngine ProcessEngine = SelectProcessEngine();

    /// <summary>Holds the engine that replaces the one of the process in the current flow of execution.</summary>
    private static readonly AsyncLocal<IGestureRecognizerEngine?> OverrideSlot = new();

    /// <summary>Gets an engine that has no recognizer, which makes <see cref="System.Windows.Ink.GestureRecognizer.IsRecognizerAvailable"/> false.</summary>
    internal static IGestureRecognizerEngine None { get; } = new NoGestureRecognizerEngine();

    /// <summary>Gets the engine of the process, or the replacement that is set in the current flow of execution.</summary>
    internal static IGestureRecognizerEngine Current => Override ?? ProcessEngine;

    /// <summary>Gets the managed recognizer.</summary>
    internal static IGestureRecognizerEngine Managed => ManagedGestureEngine.Instance;

    /// <summary>Gets or sets the engine that replaces the one of the process in the current flow of execution, which tests use; null restores the engine of the process.</summary>
    internal static IGestureRecognizerEngine? Override
    {
        get => OverrideSlot.Value;
        set => OverrideSlot.Value = value;
    }

    /// <summary>Chooses the engine of the process.</summary>
    /// <returns>The Tablet PC recognizer when Windows has it, otherwise the managed recognizer.</returns>
    private static IGestureRecognizerEngine SelectProcessEngine()
    {
        return OperatingSystem.IsWindows() && NativeGestureEngine.TryCreate(MshwgstApi.TryLoad()) is { } native ? native : ManagedGestureEngine.Instance;
    }

    /// <summary>An engine that cannot recognize gestures.</summary>
    private sealed class NoGestureRecognizerEngine : IGestureRecognizerEngine
    {
        /// <inheritdoc />
        public IGestureRecognizerContext? CreateContext() => null;
    }
}
