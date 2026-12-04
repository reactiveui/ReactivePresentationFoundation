// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkCompatibilityPreferences.cs.
namespace System.Windows;

/// <summary>Provides the process-wide compatibility switches that change how some framework behaviour works.</summary>
/// <remarks>
/// The switches that the framework reads are sealed by their first read, so a later change throws.
/// Values are not read from application configuration files; RPF has no ConfigurationManager dependency.
/// </remarks>
public static class FrameworkCompatibilityPreferences
{
    /// <summary>Serializes changes to the sealable switches.</summary>
    private static readonly Lock _lockObject = new();

    /// <summary>Records that the framework has read a switch, so later changes are rejected.</summary>
    private static bool _isSealed;

    /// <summary>Backs <see cref="AreInactiveSelectionHighlightBrushKeysSupported"/>; the default is true.</summary>
    private static bool _areInactiveSelectionHighlightBrushKeysSupported = true;

    /// <summary>Backs <see cref="ShouldThrowOnCopyOrCutFailure"/>; the default is false.</summary>
    private static bool _shouldThrowOnCopyOrCutFailure;

    /// <summary>Backs <see cref="KeepTextBoxDisplaySynchronizedWithTextProperty"/>; the default is true.</summary>
    private static bool _keepTextBoxDisplaySynchronizedWithTextProperty = true;

    /// <summary>Gets or sets whether the inactive selection highlight brush keys are supported; when they are not, the keys are the control brush keys.</summary>
    /// <exception cref="InvalidOperationException">The switches have been sealed by a read.</exception>
    public static bool AreInactiveSelectionHighlightBrushKeysSupported
    {
        get => _areInactiveSelectionHighlightBrushKeysSupported;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(AreInactiveSelectionHighlightBrushKeysSupported));
                _areInactiveSelectionHighlightBrushKeysSupported = value;
            }
        }
    }

    /// <summary>Gets or sets whether a text box keeps its display synchronized with its text property; the default is true, as in WPF on .NET.</summary>
    /// <exception cref="InvalidOperationException">The switches have been sealed by a read.</exception>
    public static bool KeepTextBoxDisplaySynchronizedWithTextProperty
    {
        get => _keepTextBoxDisplaySynchronizedWithTextProperty;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(KeepTextBoxDisplaySynchronizedWithTextProperty));
                _keepTextBoxDisplaySynchronizedWithTextProperty = value;
            }
        }
    }

    /// <summary>Gets or sets whether a failed copy or cut operation throws an exception instead of leaving the text and the clipboard unchanged.</summary>
    /// <exception cref="InvalidOperationException">The switches have been sealed by a read.</exception>
    public static bool ShouldThrowOnCopyOrCutFailure
    {
        get => _shouldThrowOnCopyOrCutFailure;
        set
        {
            lock (_lockObject)
            {
                ThrowIfSealed(nameof(ShouldThrowOnCopyOrCutFailure));
                _shouldThrowOnCopyOrCutFailure = value;
            }
        }
    }

    /// <summary>Reads <see cref="AreInactiveSelectionHighlightBrushKeysSupported"/> and seals the switches.</summary>
    /// <returns>The current value.</returns>
    internal static bool GetAreInactiveSelectionHighlightBrushKeysSupported()
    {
        Seal();
        return AreInactiveSelectionHighlightBrushKeysSupported;
    }

    /// <summary>Reads <see cref="ShouldThrowOnCopyOrCutFailure"/> and seals the switches.</summary>
    /// <returns>The current value.</returns>
    internal static bool GetShouldThrowOnCopyOrCutFailure()
    {
        Seal();
        return ShouldThrowOnCopyOrCutFailure;
    }

    /// <summary>Reads <see cref="KeepTextBoxDisplaySynchronizedWithTextProperty"/> and seals the switches.</summary>
    /// <returns>The current value.</returns>
    internal static bool GetKeepTextBoxDisplaySynchronizedWithTextProperty()
    {
        Seal();
        return KeepTextBoxDisplaySynchronizedWithTextProperty;
    }

    /// <summary>Seals the switches so later changes are rejected.</summary>
    private static void Seal()
    {
        if (_isSealed)
        {
            return;
        }

        lock (_lockObject)
        {
            _isSealed = true;
        }
    }

    /// <summary>Rejects a change to a switch after the switches have been sealed.</summary>
    /// <param name="propertyName">The name of the switch being changed.</param>
    private static void ThrowIfSealed(string propertyName)
    {
        if (!_isSealed)
        {
            return;
        }

        throw new InvalidOperationException($"The property '{propertyName}' cannot be changed. The '{nameof(FrameworkCompatibilityPreferences)}' class has been sealed.");
    }
}
