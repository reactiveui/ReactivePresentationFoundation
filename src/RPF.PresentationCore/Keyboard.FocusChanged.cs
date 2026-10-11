// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>The focus change notification of <see cref="Keyboard"/>.</summary>
public static partial class Keyboard
{
    /// <summary>The observers of focus changes on each UI thread.</summary>
    [ThreadStatic]
    private static EventHandler? _focusChanged;

    /// <summary>
    /// Occurs on the current thread after keyboard focus moved to another element, as WPF's internal KeyboardNavigation.FocusChanged does;
    /// default buttons follow it to update IsDefaulted.
    /// </summary>
    internal static event EventHandler? FocusChanged
    {
        add => _focusChanged += value;
        remove => _focusChanged -= value;
    }

    /// <summary>Tells the focus observers of this thread that focus moved, keeping the first failure of the focus change.</summary>
    /// <param name="failure">The first failure of the focus change, which a callback failure does not replace.</param>
    private static void NotifyFocusChanged(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            _focusChanged?.Invoke(null, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
