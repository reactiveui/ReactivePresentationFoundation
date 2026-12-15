// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Tracks the current input language and raises the events that announce its changes.</summary>
public sealed class InputLanguageManager : Threading.DispatcherObject
{
    /// <summary>Identifies the attached property that records the input language of an element.</summary>
    public static readonly DependencyProperty InputLanguageProperty = DependencyProperty.RegisterAttached(
        "InputLanguage",
        typeof(CultureInfo),
        typeof(InputLanguageManager),
        new(CultureInfo.InvariantCulture));

    /// <summary>Identifies the attached property that records whether an element restores its input language.</summary>
    public static readonly DependencyProperty RestoreInputLanguageProperty = DependencyProperty.RegisterAttached(
        "RestoreInputLanguage",
        typeof(bool),
        typeof(InputLanguageManager),
        new(false));

    /// <summary>Stores the input language manager for the current thread.</summary>
    [ThreadStatic]
    private static InputLanguageManager _current;

    /// <summary>Stores the registered input language source, or null when the manager tracks the language itself.</summary>
    private IInputLanguageSource _inputLanguageSource;

    /// <summary>Stores the input language used when no source is registered.</summary>
    private CultureInfo _currentInputLanguage;

    /// <summary>Stores the language that focus replaced, so that it can be restored when focus leaves an element that asks for it.</summary>
    private CultureInfo _previousLanguageId;

    /// <summary>Stores the handlers for the changing event.</summary>
    private InputLanguageEventHandler _inputLanguageChanging;

    /// <summary>Stores the handlers for the changed event.</summary>
    private InputLanguageEventHandler _inputLanguageChanged;

    /// <summary>Initializes a new instance of the <see cref="InputLanguageManager"/> class.</summary>
    private InputLanguageManager()
    {
        _currentInputLanguage = OperatingSystem.IsWindows() ? WindowsKeyboardLayouts.Current() : CultureInfo.CurrentCulture;
    }

    /// <summary>Occurs before the input language changes, and lets a handler reject the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input language event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input language event delegate contract.")]
    public event InputLanguageEventHandler InputLanguageChanging
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);
            _inputLanguageChanging += value;
        }
        remove
        {
            ArgumentNullException.ThrowIfNull(value);
            _inputLanguageChanging -= value;
        }
    }

    /// <summary>Occurs after the input language changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input language event delegate contract.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input language event delegate contract.")]
    public event InputLanguageEventHandler InputLanguageChanged
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);
            _inputLanguageChanged += value;
        }
        remove
        {
            ArgumentNullException.ThrowIfNull(value);
            _inputLanguageChanged -= value;
        }
    }

    /// <summary>Gets the input language manager for the current thread.</summary>
    public static InputLanguageManager Current => _current ??= new();

    /// <summary>Gets the input languages that the registered source reports.</summary>
    public IEnumerable AvailableInputLanguages => _inputLanguageSource is null ? DefaultLanguages() : _inputLanguageSource.InputLanguageList;

    /// <summary>Gets or sets the current input language.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo CurrentInputLanguage
    {
        get => _inputLanguageSource is null ? _currentInputLanguage : _inputLanguageSource.CurrentInputLanguage;
        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);
            if (_inputLanguageSource is not null)
            {
                // The source changes its own language and reports the change back through the Report methods.
                _inputLanguageSource.CurrentInputLanguage = value;
                return;
            }

            var previous = _currentInputLanguage;
            if (previous.Equals(value) || !ReportInputLanguageChanging(value, previous))
            {
                return;
            }

            _currentInputLanguage = value;
            ReportInputLanguageChanged(value, previous);
        }
    }

    /// <summary>Gets the input language of an element.</summary>
    /// <param name="target">The element to read.</param>
    /// <returns>The input language of the element.</returns>
    public static CultureInfo GetInputLanguage(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (CultureInfo)target.GetValue(InputLanguageProperty);
    }

    /// <summary>Sets the input language of an element.</summary>
    /// <param name="target">The element to change.</param>
    /// <param name="inputLanguage">The input language to assign.</param>
    public static void SetInputLanguage(DependencyObject target, CultureInfo inputLanguage)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(InputLanguageProperty, inputLanguage);
    }

    /// <summary>Gets whether an element restores its input language.</summary>
    /// <param name="target">The element to read.</param>
    /// <returns>Whether the element restores its input language.</returns>
    public static bool GetRestoreInputLanguage(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (bool)target.GetValue(RestoreInputLanguageProperty);
    }

    /// <summary>Sets whether an element restores its input language.</summary>
    /// <param name="target">The element to change.</param>
    /// <param name="restore">Whether the element restores its input language.</param>
    public static void SetRestoreInputLanguage(DependencyObject target, bool restore)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(RestoreInputLanguageProperty, restore);
    }

    /// <summary>Registers the source that supplies and changes the input language.</summary>
    /// <param name="inputLanguageSource">The source to register.</param>
    public void RegisterInputLanguageSource(IInputLanguageSource inputLanguageSource)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(inputLanguageSource);
        if (ReferenceEquals(_inputLanguageSource, inputLanguageSource))
        {
            return;
        }

        _inputLanguageSource?.Uninitialize();
        _inputLanguageSource = inputLanguageSource;
        inputLanguageSource.Initialize();
    }

    /// <summary>Raises the changing event for a proposed input language.</summary>
    /// <param name="newLanguageId">The proposed input language.</param>
    /// <param name="previousLanguageId">The input language before the change.</param>
    /// <returns>Whether the change is accepted, which is false when a handler rejects it.</returns>
    public bool ReportInputLanguageChanging(CultureInfo newLanguageId, CultureInfo previousLanguageId)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(newLanguageId);
        ArgumentNullException.ThrowIfNull(previousLanguageId);
        var args = new InputLanguageChangingEventArgs(newLanguageId, previousLanguageId);
        _inputLanguageChanging?.Invoke(this, args);
        return !args.Rejected;
    }

    /// <summary>Raises the changed event after the input language changed.</summary>
    /// <param name="newLanguageId">The new input language.</param>
    /// <param name="previousLanguageId">The input language before the change.</param>
    public void ReportInputLanguageChanged(CultureInfo newLanguageId, CultureInfo previousLanguageId)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(newLanguageId);
        ArgumentNullException.ThrowIfNull(previousLanguageId);

        // A change that focus did not make forgets the language that focus would restore.
        if (!previousLanguageId.Equals(_previousLanguageId))
        {
            _previousLanguageId = null;
        }

        _inputLanguageChanged?.Invoke(this, new InputLanguageChangedEventArgs(newLanguageId, previousLanguageId));
    }

    /// <summary>Applies the input language an element asks for when it gets focus, and restores the previous language when an element that asks for it loses focus.</summary>
    /// <param name="focus">The element that gets focus, or null.</param>
    /// <param name="focused">The element that had focus, or null.</param>
    internal void Focus(DependencyObject focus, DependencyObject focused)
    {
        var culture = focus?.GetValue(InputLanguageProperty) as CultureInfo;
        if (culture?.Equals(CultureInfo.InvariantCulture) ?? true)
        {
            // The new element has no language of its own, so the old one may restore the language it replaced.
            if (focused is not null)
            {
                if (_previousLanguageId is not null && (bool)focused.GetValue(RestoreInputLanguageProperty))
                {
                    CurrentInputLanguage = _previousLanguageId;
                }

                _previousLanguageId = null;
            }

            return;
        }

        // Switching reports the change, which clears the remembered language, so remember the language before switching.
        var previousLanguage = CurrentInputLanguage;
        CurrentInputLanguage = culture;
        _previousLanguageId = previousLanguage;
    }

    /// <summary>Lists the languages of the system when no source is registered.</summary>
    /// <returns>The keyboard layout languages of Windows, or no languages on a system that has no layouts to read.</returns>
    private static CultureInfo[] DefaultLanguages() => OperatingSystem.IsWindows() ? WindowsKeyboardLayouts.Available() : [];
}

#nullable restore annotations
